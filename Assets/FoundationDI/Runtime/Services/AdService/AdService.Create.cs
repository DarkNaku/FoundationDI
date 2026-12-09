using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public partial class AdService
    {
        /// <summary>
        /// DI 없이 광고 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="settings">광고 설정. null이면 에러를 남기고 null을 돌려준다.</param>
        /// <param name="consent">동의 서비스. null이면 약관·UMP 없이 ATT만 묻는다(경고).</param>
        /// <param name="analytics">Report State To Analytics가 켜져 있을 때 ad_state를 남길 분석 서비스.</param>
        /// <param name="dispatcher">null이면 <see cref="SharedMainThreadDispatcher"/>를 쓴다.</param>
        /// <param name="removalStorage">null이면 PlayerPrefs에 광고 제거 여부를 저장한다.</param>
        public static IAdService Create(AdServiceSettings settings,
                                        IConsentService consent = null,
                                        IAnalyticsService analytics = null,
                                        IAdDispatcher dispatcher = null,
                                        IAdRemovalStorage removalStorage = null)
        {
            if (settings == null)
            {
                Debug.LogError("[AdService] AdServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            dispatcher ??= SharedMainThreadDispatcher.Instance;
            removalStorage ??= new PlayerPrefsAdRemovalStorage();

            var forceDummy = settings.ForceDummyInEditor && Application.isEditor;
            var provider = new AdProviderFactory(dispatcher).Create(settings.Provider, settings.DummyOptions, forceDummy);

            var service = new AdService(provider, dispatcher, settings.ToOptions(), removalStorage,
                                        consent ?? CreateTrackingOnlyConsent(dispatcher));

            if (settings.ReportStateToAnalytics) AttachStateReporter(service, analytics);

            return service;
        }

        // AdService를 만드는 시점에 붙인다 — 그때 ad_state를 현재 상태로 덮어 지난 세션 값이 남지 않는다.
        // 분석 서비스는 초기화 전 이벤트를 버퍼하고 사용자 속성을 이벤트보다 먼저 내보내므로, 그 전에 남긴
        // 이벤트에도 이번 값이 붙는다. 리포터는 서비스 이벤트에 붙어 서비스와 수명을 같이 한다.
        private static void AttachStateReporter(IAdService service, IAnalyticsService analytics)
        {
            if (analytics == null)
            {
                Debug.LogWarning("[AdService] Report State To Analytics가 켜져 있지만 IAnalyticsService가 등록되지 않았다. " +
                                 "ad_state를 남기지 않는다.");
                return;
            }

            _ = new AdStateReporter(service, analytics);
        }

        // ConsentService를 쓰지 않는 프로젝트도 0.11처럼 ATT는 묻게 한다. 다만 약관·UMP 없이
        // EEA에 Google 수요를 내보내면 제한 광고만 나가므로 경고를 남긴다.
        private static IConsentService CreateTrackingOnlyConsent(IAdDispatcher dispatcher)
        {
            Debug.LogWarning("[AdService] IConsentService가 등록되지 않았다. 약관·UMP 없이 ATT만 묻는다. " +
                             "EEA·영국에서 광고를 내보내려면 RegisterConsentService로 UMP를 켠다.");

            return ConsentService.CreateTrackingOnly(dispatcher, TrackingAuthorizationRegistry.Create(dispatcher));
        }
    }
}
