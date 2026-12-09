using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    // AdServiceSettings(ScriptableObject)가 아니라 이 구조체를 받는다.
    // 서비스가 에셋 형식에 묶이지 않고, EditMode 테스트가 SO를 만들 필요도 없다.
    public readonly struct AdServiceOptions
    {
        public AdUnitId Banner { get; }
        public AdUnitId Interstitial { get; }
        public AdUnitId Rewarded { get; }
        public BannerOptions BannerOptions { get; }
        public AdProviderContext ProviderContext { get; }
        public AdRetryPolicy RetryPolicy { get; }
        public int RewardGraceFrames { get; }
        public float InterstitialCooldownSeconds { get; }
        public bool AutoLoadOnInitialize { get; }

        // 광고 동의를 판정하지 못했을 때(ConsentResult.IsAdConsentUndetermined) 개인 맞춤을 끈 채
        // provider를 초기화한다. 끄면 Google 지침대로 판정이 날 때까지 광고를 요청하지 않는다.
        public bool InitializeWhenConsentUndetermined { get; }

        // 형식별 사용 여부. 끄면 그 형식은 어댑터 호출·로드·표시를 하지 않고, 표시 요청은 실패로 돌려준다.
        public bool UseBanner { get; }
        public bool UseInterstitial { get; }
        public bool UseRewarded { get; }

        public AdServiceOptions(AdUnitId banner, AdUnitId interstitial, AdUnitId rewarded,
                                BannerOptions bannerOptions, AdProviderContext providerContext,
                                AdRetryPolicy retryPolicy, int rewardGraceFrames,
                                float interstitialCooldownSeconds, bool autoLoadOnInitialize,
                                bool initializeWhenConsentUndetermined = false,
                                bool useBanner = true, bool useInterstitial = true, bool useRewarded = true)
        {
            UseBanner = useBanner;
            UseInterstitial = useInterstitial;
            UseRewarded = useRewarded;
            InitializeWhenConsentUndetermined = initializeWhenConsentUndetermined;
            Banner = banner;
            Interstitial = interstitial;
            Rewarded = rewarded;
            BannerOptions = bannerOptions;
            ProviderContext = providerContext;
            RetryPolicy = retryPolicy;
            RewardGraceFrames = rewardGraceFrames;
            InterstitialCooldownSeconds = interstitialCooldownSeconds;
            AutoLoadOnInitialize = autoLoadOnInitialize;
        }
    }

    public partial class AdService : IAdService
    {
        private readonly IAdProvider _provider;
        private readonly IAdDispatcher _dispatcher;
        private readonly AdServiceOptions _options;
        private readonly IAdRemovalStorage _removalStorage;
        private readonly IConsentService _consent;

        private FullScreenAdUnit _interstitial;
        private FullScreenAdUnit _rewarded;
        private BannerAdUnit _banner;

        private bool _adsRemoved;
        private bool _isDisposed;

        // 동의가 아직 광고를 허용하지 않아 초기화를 미뤘다. ConsentChanged로 허용되면 스스로 다시 초기화한다.
        private bool _waitingForConsent;

        // 재진입 가드: InitializeAsync는 완료 전(IsInitialized가 아직 참이 되기 전)에
        // 두 번째로 불릴 수 있다(부트스트랩 시퀀스 + UI 화면이 같은 프레임에 각각 기다리는 등).
        // 진행 중 호출은 새 초기화를 시작하지 않고 이 리스트에 편승해 같은 결과를 받는다.
        // Awaitable은 단일 await만 허용하므로 대기자마다 별도 completion source가 필요하다
        // (ResourceService의 LoadAsync 대기자 패턴과 동일).
        private bool _initializing;
        private readonly List<AwaitableCompletionSource<bool>> _initWaiters = new();

        public event Action<AdFormat> Loaded;
        public event Action<AdFormat> Displayed;
        public event Action<AdFormat> Closed;
        public event Action<AdImpression> Paid;
        public event Action<bool> AdsRemovedChanged;
        public event Action<AdInitState> InitStateChanged;

        // consent는 선택 인자다. 넘기지 않으면 약관·UMP 없이 ATT만 묻는(실기 iOS가 아니면 아무것도
        // 하지 않는) 기본 동의로 동작한다 — 0.11까지의 호출부와 테스트를 깨지 않기 위해서다.
        public AdService(IAdProvider provider, IAdDispatcher dispatcher,
                         AdServiceOptions options, IAdRemovalStorage removalStorage,
                         IConsentService consent = null)
        {
            _provider = provider;
            _dispatcher = dispatcher;
            _options = options;
            _removalStorage = removalStorage;
            _consent = consent ?? ConsentService.CreateTrackingOnly(dispatcher, new UnsupportedTrackingAuthorization());
            _adsRemoved = removalStorage?.Load() ?? false;
        }

        public bool IsInitialized { get; private set; }

        public AdInitState InitState { get; private set; }

        // 바뀔 때만 알린다. 동의를 기다리는 동안 게임이 InitializeAsync를 다시 불러도 같은 값이 쌓이지 않는다.
        private void SetInitState(AdInitState state)
        {
            if (InitState == state) return;

            InitState = state;
            InitStateChanged?.Invoke(state);
        }

        // InitializeAsync가 성공하기 전에는 null이다. provider가 초기화되기 전에는
        // 어댑터를 만들 수 없기 때문이다. 게임 코드는 초기화를 먼저 await 해야 한다.
        public IInterstitialAd Interstitial => _interstitial;
        public IRewardedAd Rewarded => _rewarded;
        public IBannerAd Banner => _banner;

        public async Awaitable<bool> InitializeAsync()
        {
            if (_isDisposed) return false;
            if (IsInitialized) return true;

            // 이미 진행 중인 초기화가 있으면 새로 시작하지 않고 그 결과에 편승한다.
            // 그러지 않으면 BuildAdUnits()가 두 번 실행돼 provider.ImpressionPaid 구독이
            // 중복되고(수익 이벤트 이중 집계), 먼저 만든 광고 유닛이 Dispose 없이 버려진다.
            if (_initializing)
            {
                var waiter = new AwaitableCompletionSource<bool>();
                _initWaiters.Add(waiter);
                return await waiter.Awaitable;
            }

            _initializing = true;
            var ok = false;

            try
            {
                // provider보다 먼저 동의를 받는다. 광고 SDK는 초기화 시점의 TCF·ATT 상태로
                // 개인화 여부를 정하므로, 뒤에 받으면 그 세션의 첫 요청들이 잘못된 상태로 나간다.
                var consent = await _consent.RequestAsync();

                // 다이얼로그가 떠 있는 동안 씬이 언로드돼 서비스가 정리됐을 수 있다.
                if (_isDisposed) return false;

                // 결과의 추적 상태는 "요청을 건너뛴 경로"(게임이 직접 묻는 모드, 이미 답한 상태,
                // 물을 수 없는 플랫폼)에서도 현재 상태를 담는다 — ConsentService가 매번 다시 읽는다.
                var context = _options.ProviderContext.WithTrackingStatus(consent.TrackingStatus);

                if (_options.InitializeWhenConsentUndetermined && consent.IsAdConsentUndetermined)
                {
                    // 첫 실행에서 UMP 갱신이 실패·시간 초과하면 그 세션 내내 광고가 없다. 판정하지 못한
                    // 경우만(답변 필요·GDPR 지역 제외) 개인 맞춤을 끈 채 연다.
                    Debug.LogWarning($"[AdService] 광고 동의를 판정하지 못했다({consent}). 개인 맞춤을 끄고 초기화한다.");
                    context = context.WithPersonalizationRestricted();
                }
                else if (!consent.PolicyAccepted || !consent.CanRequestAds)
                {
                    // Google 지침: canRequestAds가 false면 광고를 요청하지 않는다. 게임이 다시
                    // InitializeAsync를 부르면 동의 재판정부터 다시 시도한다.
                    Debug.LogWarning($"[AdService] 광고를 요청할 수 없다({consent}). provider를 초기화하지 않는다.");
                    SetInitState(AdInitState.WaitingConsent);
                    WaitForConsent();
                    return false;
                }

                ok = await _provider.InitializeAsync(context);

                if (!ok)
                {
                    Debug.LogError($"[AdService] {_provider.Name} 초기화에 실패했다. 광고를 요청하지 않는다.");
                    SetInitState(AdInitState.Failed);
                    return false;
                }

                BuildAdUnits();
                IsInitialized = true;
                SetInitState(context.IsPersonalizationRestricted ? AdInitState.ReadyRestricted : AdInitState.Ready);

                if (_options.AutoLoadOnInitialize)
                {
                    _interstitial.Load();
                    _rewarded.Load();
                }

                return true;
            }
            finally
            {
                // 실패 경로에서도 진행 플래그를 반드시 내려야 다음 재시도가 다시 시도될 수 있다.
                _initializing = false;
                CompleteWaiters(ok);
            }
        }

        // 오프라인 첫 실행 뒤 ConsentService가 재판정해 광고가 허용되면, 게임이 다시 부르지 않아도 초기화한다.
        private void WaitForConsent()
        {
            if (_waitingForConsent) return;

            _waitingForConsent = true;
            _consent.ConsentChanged += OnConsentChanged;
        }

        private void OnConsentChanged()
        {
            if (_isDisposed || IsInitialized) return;

            var consent = _consent.Current;

            if (!consent.PolicyAccepted || !consent.CanRequestAds) return;

            _waitingForConsent = false;
            _consent.ConsentChanged -= OnConsentChanged;

            // 결과는 IsInitialized와 Loaded 이벤트로 드러난다. 여기서 기다릴 호출자가 없다.
            _ = InitializeAsync();
        }

        private void CompleteWaiters(bool result)
        {
            if (_initWaiters.Count == 0) return;

            var waiters = new List<AwaitableCompletionSource<bool>>(_initWaiters);
            _initWaiters.Clear();

            foreach (var waiter in waiters)
            {
                waiter.TrySetResult(result);
            }
        }

        private void BuildAdUnits()
        {
            if (_options.UseInterstitial) ValidateUnitId(_options.Interstitial, AdFormat.Interstitial);
            if (_options.UseRewarded) ValidateUnitId(_options.Rewarded, AdFormat.Rewarded);
            if (_options.UseBanner) ValidateUnitId(_options.Banner, AdFormat.Banner);

            _interstitial = new FullScreenAdUnit(
                _provider.CreateInterstitial(_options.Interstitial.Current), _dispatcher,
                AdFormat.Interstitial, _options.RetryPolicy, _options.RewardGraceFrames,
                _options.InterstitialCooldownSeconds, () => _adsRemoved, _options.UseInterstitial);

            // 보상형은 유저가 자발적으로 보는 것이라 쿨다운 대상이 아니다 — 0을 넘겨 게이트를 무력화한다.
            _rewarded = new FullScreenAdUnit(
                _provider.CreateRewarded(_options.Rewarded.Current), _dispatcher,
                AdFormat.Rewarded, _options.RetryPolicy, _options.RewardGraceFrames,
                0f, () => _adsRemoved, _options.UseRewarded);

            _banner = new BannerAdUnit(
                () => _provider.CreateBanner(_options.Banner.Current, _options.BannerOptions),
                () => _adsRemoved, _options.UseBanner);

            Wire(_interstitial, AdFormat.Interstitial);
            Wire(_rewarded, AdFormat.Rewarded);

            _banner.Paid += OnPaid;

            // 어댑터별 Paid와 provider 전역 ImpressionPaid를 하나의 공개 이벤트로 합류시킨다.
            _provider.ImpressionPaid += OnPaid;
        }

        // AdUnitId.IsValid는 Current(빌드 타깃에 따라 Android/iOS 중 하나)를 본다 — 에디터의
        // 활성 빌드 타깃이 모바일이 아니면(예: 이 리포지토리의 기본 Standalone 타깃) 항상
        // 빈 값을 돌려주므로, 여기서는 그 값을 쓰지 않는다. 대신 Android/iOS 둘 다 비어
        // 있는지만 본다 — "둘 중 하나도 설정한 적이 없다"는 명백한 설정 누락만 잡고,
        // "현재 타깃엔 없지만 다른 플랫폼엔 있다"는 정상 상태를 오탐하지 않기 위함이다.
        private void ValidateUnitId(AdUnitId unitId, AdFormat format)
        {
            // Dummy provider는 광고단위 ID가 없어도 정상 동작하도록 설계됐다(README/스펙
            // 참고). 여기서 걸러내지 않으면 실기 스모크 테스트마다 매번 에러 로그가 찍힌다.
            if (_provider.Name == "Dummy") return;

            if (!string.IsNullOrEmpty(unitId.Android) || !string.IsNullOrEmpty(unitId.iOS)) return;

            Debug.LogError($"[AdService] {format} 광고단위 ID가 설정되지 않았다. " +
                           $"{_provider.Name} provider에 빈 ID로 광고를 요청하면 로드가 실패한다.");
        }

        private void Wire(FullScreenAdUnit unit, AdFormat format)
        {
            unit.Loaded += () => Loaded?.Invoke(format);
            unit.Displayed += () => Displayed?.Invoke(format);
            unit.Closed += () => Closed?.Invoke(format);
            unit.Paid += OnPaid;
        }

        private void OnPaid(AdImpression impression) => Paid?.Invoke(impression);

        public bool AdsRemoved
        {
            get => _adsRemoved;
            set
            {
                if (_isDisposed) return;
                if (_adsRemoved == value) return;

                _adsRemoved = value;
                _removalStorage?.Save(value);
                _banner?.OnAdsRemovedChanged(value);
                AdsRemovedChanged?.Invoke(value);
            }
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            if (_provider != null) _provider.ImpressionPaid -= OnPaid;
            if (_waitingForConsent) _consent.ConsentChanged -= OnConsentChanged;

            _interstitial?.Dispose();
            _rewarded?.Dispose();
            _banner?.Dispose();
            _provider?.Dispose();

            // 해제된 유닛을 계속 돌려주지 않도록 널로 만든다. InitializeAsync는 위의
            // _isDisposed 가드로 다시 불리지 않으므로 이 상태로 고정된다.
            _interstitial = null;
            _rewarded = null;
            _banner = null;

            IsInitialized = false;
        }
    }
}
