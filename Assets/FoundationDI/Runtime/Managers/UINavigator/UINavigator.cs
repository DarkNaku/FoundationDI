using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Reflex.Core;
using Reflex.Enums;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public sealed class UINavigator : IUINavigator, IUIElementHost, IDisposable
    {
        private readonly UINavigatorSettings _settings;
        private readonly UIInstanceFactory _factory;
        private readonly IResourceService _resource;
        private readonly OperationQueue _queue = new();
        private readonly PageController _pages = new();
        private readonly PopupController _popups = new();
        private readonly OverlayController _overlays = new();
        private readonly HashSet<UIPresenter> _active = new();
        // Popup<T>()로 요청됐지만 아직 큐에서 표시가 시작되지 않은 팝업(요청 순). 재사용 조회 대상이다.
        private readonly List<UIPresenter> _pendingPopups = new();
        // Hide()가 요청됐지만 아직 숨김이 끝나지 않은 프레젠터. 재사용 조회에서 뺀다.
        private readonly HashSet<UIPresenter> _hideRequested = new();
        // persistent WithOverlay로 현재 화면에 상주 중인 오버레이(타입키 단일 인스턴스). 페이지 전환 이전 대상.
        private readonly Dictionary<Type, UIPresenter> _persistentOverlays = new();
        private UIRoot _root;
        private PoolManager _pool;
        private bool _disposed;
        private bool _inputBlocked;

        internal UINavigator(UINavigatorSettings settings, UIInstanceFactory factory, IResourceService resource)
        {
            _settings = settings;
            _factory = factory;
            _resource = resource;
            _queue.BusyChanged = OnQueueBusyChanged;
        }

        // 전환이 진행되는 동안 루트 캔버스의 입력을 통째로 막는다. RefreshInputBlocking이 다루는
        // "팝업 모달 계층"과는 다른 축이다 — 그쪽은 무엇이 위에 있느냐, 이쪽은 지금 전환 중이냐.
        private void OnQueueBusyChanged(bool busy)
        {
            // Dispose는 CancelAndClear로 큐를 끊지만 ProcessLoop의 finally는 그 뒤에 풀리므로
            // 해제 통지가 dispose 이후에 도착한다. 아래 _root null 검사만으로도 예외는 나지 않지만,
            // 폐기된 내비게이터의 상태를 되쓰지 않도록 여기서 끊는다.
            if (_disposed) return;

            _inputBlocked = busy;

            // 캔버스가 아직(또는 이미) 없으면 여기서 만들지 않는다 — 없는 캔버스에는 막을 입력도
            // 없고, 지연 생성 시점을 앞당기면 씬 귀속 타이밍이 바뀐다. 상태는 CreateRoot가 반영한다.
            if (_root != null) _root.InputBlocked = busy;
        }

        private UIRoot Root
        {
            get
            {
                // dispose 이후에는 절대 재구성하지 않는다. 여기서 만들면 파괴되는 씬이 아니라
                // "다음 씬"에 캔버스가 생겨 고아로 남는다. 진입점(Page/Popup/Overlay)의
                // _disposed 검사만으로는 큐에 남은 내부 경로(Pool → Root)를 막지 못한다.
                if (_disposed) throw new ObjectDisposedException(nameof(UINavigator));

                // 캔버스는 씬 수명이다. 씬 언로드와 Dispose의 순서는 보장되지 않으므로
                // 파괴된 뒤(fake-null) 접근이 올 수 있다 — 그 경우를 위한 안전망으로
                // 참조를 버리고 재구성하는 분기를 남겨 두지만, 현재는 실질적으로 도달하지
                // 않는다: 한 번이라도 표시가 있었다면 아래 Pool getter가 이미 _pool을
                // 채워 놓았고 그 이후로는 이 getter가 Pool 쪽에서 평가되지 않기 때문이다
                // (자세한 내용은 Pool getter 주석과 README "알려진 한계" 참고).
                // UIRoot는 MonoBehaviour다 → ??= 는 fake-null을 못 걸러내므로 쓰지 않는다.
                if (_root == null) DiscardRoot();
                if (_root == null) _root = CreateRoot();
                return _root;
            }
        }

        // 루트는 부모 없이 인스턴스화되므로 활성 씬에 붙는다 = 씬과 함께 파괴된다.
        // 상주화(DontDestroyOnLoad)는 하지 않는다 — 이 내비게이터의 수명이 씬 수명이기 때문이다.
        private UIRoot CreateRoot()
        {
            var prefab = _settings != null ? _settings.RootPrefab : null;
            UIRoot root;

            if (prefab != null)
            {
                root = UnityEngine.Object.Instantiate(prefab);

                // 런타임 생성물은 씬 주입(ContainerScope) 대상이 아니다. 소비자가 루트
                // 프리팹에 붙인 컴포넌트도 주입받으려면 여기서 명시적으로 해야 한다.
                // (InjectorService 시절에는 InjectableBehaviour가 스스로 요청했다.)
                _factory?.Resolver?.InjectGameObject(root.GO);
            }
            else
            {
                // RootPrefab 미지정은 0.3.0→0.4.0 마이그레이션에서 놓치기 쉬운 지점이다:
                // 제거된 ReferenceResolution이 조용히 사라져도 컴파일 에러가 나지 않고,
                // 첫 신호가 화면 배율이 뒤바뀌는 시각적 회귀로만 나타난다.
                Debug.LogWarning(
                    "[UINavigator] UINavigatorSettings.RootPrefab이 지정되지 않아 코드 기본값" +
                    "(ScreenSpaceOverlay / 1920x1080)으로 폴백합니다. 세로 화면 등 다른 기준 해상도가 필요하면 " +
                    "Tools/FoundationDI/UI/Create UI Root Prefab으로 루트 프리팹을 만들고 " +
                    "UINavigatorSettings.RootPrefab에 연결하세요.");
                root = UIRoot.CreateDefault();
            }

            // 레이어 미연결은 예외 없이 조용히 UI가 사라지는 원인이 된다(SetParent(null,false)는 합법).
            // 던지지 않고 로그만 남긴다 — 게임 런타임을 크래시시키는 것보다 저하된 채로라도 동작하는 편이 낫다.
            var missingLayers = root.GetMissingLayerNames();

            if (missingLayers != null)
            {
                Debug.LogError(
                    $"[UINavigator] 루트 '{root.GO.name}'의 레이어가 비어 있습니다: {string.Join(", ", missingLayers)}. " +
                    "해당 레이어로 향하는 UI는 부모 없이 씬 루트에 붙어 화면에 보이지 않습니다. " +
                    "UIRoot 컴포넌트 인스펙터에서 해당 필드를 프리팹 하위 RectTransform에 연결하세요.");
            }

            // 큐가 이미 busy인 상태에서 캔버스가 생겨날 수 있다(첫 표시가 곧 첫 전환이다).
            root.InputBlocked = _inputBlocked;

            if (_settings == null || _settings.HandleBackKey) root.BackKeyPressed = () => Back();

            return root;
        }

        // 전용 풀: 캔버스(씬 수명) 아래에 위치한다. Dispose 시 정리되고 다음 표시에서 재구성된다.
        // resolver를 넘겨 View 프리팹 계층의 MonoBehaviour도 인스턴스 생성 시 1회 주입되게 한다.
        // ??= 는 _pool이 한 번 채워지면 다시는 이 식(따라서 Root 평가)을 거치지 않는다는 뜻이다.
        // 캔버스가 Dispose보다 먼저 파괴돼도 이미 채워진 _pool은 그대로 남으므로, 위 Root
        // getter의 fake-null 복구 분기는 이 경로로는 재실행되지 않는다 — 캔버스 파괴 이후 첫
        // 표시 호출은 죽은 풀 아이템을 건드리다 실패한다(README "알려진 한계" 참고).
        private PoolManager Pool => _pool ??= new PoolManager(_resource, _factory.Resolver, Root.GO.transform);

        public bool IsPopupVisible => _popups.All.Count > 0;

        public event Action BackUnhandled;

        public bool Back()
        {
            if (_disposed) return false;

            // 전환 중 입력은 소비한 것으로 본다. 연타가 큐에 쌓여 팝업 여러 개가 연달아 닫히는 것을 막는다.
            // _inputBlocked는 Enqueue와 같은 프레임에 동기로 켜지므로 같은 프레임의 두 번째 입력도 걸린다.
            if (_inputBlocked) return true;

            // 팝업이 있으면 맨 위 팝업만 묻는다 — 모달 아래 페이지가 반응하면 안 된다.
            var target = _popups.Current ?? _pages.Current;
            if (target != null && target.OnBack()) return true;

            BackUnhandled?.Invoke();
            return false;
        }

        public T Page<T>() where T : UIPresenter
        {
            if (_disposed) throw new ObjectDisposedException(nameof(UINavigator));
            var presenter = (T)_factory.CreatePresenter(typeof(T), this);
            _queue.Enqueue(ct => ShowPageAsync(presenter, ct));
            return presenter;
        }

        public IReadOnlyList<UIPresenter> Popups => _popups.All;

        public event Action PopupsChanged;

        public T Popup<T>(bool reuse = false) where T : UIPresenter
        {
            if (_disposed) throw new ObjectDisposedException(nameof(UINavigator));

            if (reuse)
            {
                var existing = FindReusablePopup(typeof(T));

                if (existing != null)
                {
                    // 앞서 큐에 들어간 전환이 끝난 뒤에 올린다 — 표시 대기 중이던 팝업도 그 표시가 끝난 뒤 맨 위가 된다.
                    _queue.Enqueue(_ => BringPopupToTop(existing));
                    return (T)existing;
                }
            }

            var presenter = (T)_factory.CreatePresenter(typeof(T), this);
            _pendingPopups.Add(presenter);
            _queue.Enqueue(ct => ShowPopupAsync(presenter, ct));
            return presenter;
        }

        // 맨 위에 가까운 것부터 찾는다: 표시 대기 중(가장 늦게 요청된 것) → 열린 스택(위 → 아래).
        private UIPresenter FindReusablePopup(Type type)
        {
            for (int i = _pendingPopups.Count - 1; i >= 0; i--)
            {
                var p = _pendingPopups[i];
                if (p.GetType() == type && !_hideRequested.Contains(p)) return p;
            }

            var open = _popups.All;

            for (int i = open.Count - 1; i >= 0; i--)
            {
                var p = open[i];
                if (p.GetType() == type && !_hideRequested.Contains(p)) return p;
            }

            return null;
        }

        private Awaitable BringPopupToTop(UIPresenter presenter)
        {
            // 큐를 기다리는 사이 닫혔으면(스택에 없으면) 할 일이 없다. 이미 맨 위면 순서가 그대로라 알리지 않는다.
            if (_popups.Contains(presenter) && _popups.Current != presenter)
            {
                _popups.Remove(presenter);
                _popups.Add(presenter);
                presenter.ViewBase.RectTransform.SetAsLastSibling();
                RefreshInputBlocking();
                PopupsChanged?.Invoke();
            }

            return UIAwaitable.Completed();
        }

        public T Overlay<T>() where T : UIPresenter
        {
            if (_disposed) throw new ObjectDisposedException(nameof(UINavigator));
            var presenter = (T)_factory.CreatePresenter(typeof(T), this);
            _queue.Enqueue(ct => ShowOverlayAsync(presenter, ct));
            return presenter;
        }

        // 풀에 비활성으로 대기시켜 두면 AcquireView의 Pool.Get이 Instantiate 없이 꺼내 쓴다.
        public void Prewarm<T>(int count = 1) where T : UIPresenter
        {
            if (_disposed) throw new ObjectDisposedException(nameof(UINavigator));
            Pool.Prewarm(UIPrefabKeyResolver.Resolve(typeof(T)), count);
        }

        // View 획득을 큐 안에서 수행 → 이전 Page Hide 완료(View 반환) 후 Pool.Get 보장
        private void AcquireView(UIPresenter presenter)
        {
            var key = UIPrefabKeyResolver.Resolve(presenter.GetType());
            var view = Pool.Get<UIView>(key);
            if (view == null)
            {
                throw new InvalidOperationException(
                    $"[UINavigator] '{key}' View 로드 실패(프리팹 없음 또는 UIView 부재). ({presenter.GetType().Name})");
            }

            presenter.BindView(view);
            presenter.OnInitialize();
            _active.Add(presenter);
        }

        private async Awaitable ShowPageAsync(UIPresenter presenter, CancellationToken ct)
        {
            await Awaitable.NextFrameAsync(ct);   // 빌더 체인 등록 보장

            if (_pages.Current != null && _pages.Current != presenter)
            {
                // 새 페이지가 persistent로 재요청하는 오버레이 타입은 teardown하지 않고 이전한다.
                await HideHostAsync(_pages.Current, CarryOverTypes(presenter), ct);
                _pages.Clear();
            }

            AcquireView(presenter);
            _pages.SetCurrent(presenter);
            AttachTo(presenter, Root.PageLayer);

            await ShowHostWithOverlaysAsync(presenter, ct);
        }

        // 들어오는 호스트가 persistent로 요청하며 현재 상주 중인 오버레이 타입 집합(전환 시 유지 대상).
        private HashSet<Type> CarryOverTypes(UIPresenter incoming)
        {
            HashSet<Type> set = null;
            var reqs = incoming.OverlayRequests;

            if (reqs != null)
            {
                for (int i = 0; i < reqs.Count; i++)
                {
                    if (reqs[i].persistent && _persistentOverlays.ContainsKey(reqs[i].type))
                    {
                        (set ??= new()).Add(reqs[i].type);
                    }
                }
            }

            return set;
        }

        private async Awaitable ShowOverlayAsync(UIPresenter presenter, CancellationToken ct)
        {
            await Awaitable.NextFrameAsync(ct);

            AcquireView(presenter);
            var above = (presenter as IOverlayPlacement)?.Above ?? true;
            _overlays.Register(presenter, above);
            AttachTo(presenter, above ? Root.AboveOverlayLayer : Root.BelowOverlayLayer);
            RefreshInputBlocking();
            await ShowAsync(presenter, ct);
        }

        private async Awaitable ShowPopupAsync(UIPresenter presenter, CancellationToken ct)
        {
            await Awaitable.NextFrameAsync(ct);

            _pendingPopups.Remove(presenter);
            AcquireView(presenter);
            _popups.Add(presenter);
            AttachTo(presenter, Root.PopupLayer);
            PopupsChanged?.Invoke();
            await ShowHostWithOverlaysAsync(presenter, ct);
        }

        // 호스트(Page/Popup)와 WithOverlay로 링크된 오버레이들을 동시에(concurrent) 표시한다.
        private async Awaitable ShowHostWithOverlaysAsync(UIPresenter host, CancellationToken ct)
        {
            var shows = new List<Awaitable>();
            shows.Add(ShowAsync(host, ct)); // 호스트 표시 시작(첫 await까지 동기 실행 → 이후 프레임루프에서 진행)

            var reqs = host.OverlayRequests;
            if (reqs != null)
            {
                for (int i = 0; i < reqs.Count; i++)
                {
                    var (type, persistent, configure) = reqs[i];

                    // persistent 이전: 이미 상주 중인 동일 타입 인스턴스를 재사용(재표시/재초기화 없음).
                    if (persistent && _persistentOverlays.TryGetValue(type, out var existing))
                    {
                        host.LinkOverlay(existing); // 소유권만 이전
                        continue;
                    }

                    var overlay = _factory.CreatePresenter(type, this);
                    configure?.Invoke(overlay); // params만(View 바인딩/OnInitialize 전)
                    AcquireView(overlay);
                    var above = (overlay as IOverlayPlacement)?.Above ?? true;
                    _overlays.Register(overlay, above);
                    AttachTo(overlay, above ? Root.AboveOverlayLayer : Root.BelowOverlayLayer);
                    overlay.SetTransitionOverride(host.TransitionOverride); // 호스트와 동일 트랜지션(오버라이드 시)
                    host.LinkOverlay(overlay);
                    if (persistent) _persistentOverlays[type] = overlay;
                    shows.Add(ShowAsync(overlay, ct)); // 오버레이 표시 시작
                }
            }

            RefreshInputBlocking();
            for (int i = 0; i < shows.Count; i++) await shows[i]; // 모두 동시 진행 후 완료 대기
        }

        // 호스트를 숨기고, 링크된 오버레이도 함께(concurrent) 숨긴다.
        // carryTypes에 속한 타입의 오버레이는 teardown하지 않고 상주시킨다(다음 페이지로 이전).
        private async Awaitable HideHostAsync(UIPresenter host, HashSet<Type> carryTypes, CancellationToken ct)
        {
            var linked = host.LinkedOverlays;

            var hides = new List<Awaitable>();
            hides.Add(HideAsync(host, ct));
            if (linked != null)
            {
                for (int i = 0; i < linked.Count; i++)
                {
                    var ov = linked[i];
                    if (carryTypes != null && carryTypes.Contains(ov.GetType())) continue; // 이전 대상 → 유지
                    hides.Add(HideAsync(ov, ct));
                }
            }

            for (int i = 0; i < hides.Count; i++) await hides[i];

            if (linked != null)
            {
                for (int i = 0; i < linked.Count; i++)
                {
                    var ov = linked[i];
                    if (carryTypes != null && carryTypes.Contains(ov.GetType())) continue; // 유지된 인스턴스는 정리 안 함
                    _overlays.Unregister(ov);
                    _persistentOverlays.Remove(ov.GetType()); // persistent였다면 상주 목록에서 제거(no-op if 없음)
                }
                host.ClearLinkedOverlays();
            }
        }

        private void AttachTo(UIPresenter presenter, Transform layer) => presenter.ViewBase.RectTransform.SetParent(layer, false);

        private async Awaitable ShowAsync(UIPresenter presenter, CancellationToken ct)
        {
            presenter.ViewBase.gameObject.SetActive(true); // 풀에서 나온 비활성 View 활성화
            presenter.ViewBase.Transition = presenter.TransitionOverride;
            presenter.OnBeforeShow();
            presenter.Fire(UIPresenter.LifecycleEvent.BeforeShow);
            await presenter.ViewBase.ShowAsync(ct);
            // 취소돼도 예외 없이 끝나는 전환(UITransitionBehaviour)이 있다. 해제 뒤에 이어 가면
            // 이미 정리된 프레젠터에 OnAfterShow를 다시 부르게 되므로 여기서 끊는다.
            ct.ThrowIfCancellationRequested();
            presenter.OnAfterShow();
            presenter.Fire(UIPresenter.LifecycleEvent.AfterShow);
        }

        private async Awaitable HideAsync(UIPresenter presenter, CancellationToken ct)
        {
            presenter.OnBeforeHide(); presenter.Fire(UIPresenter.LifecycleEvent.BeforeHide);
            await presenter.ViewBase.HideAsync(ct);
            // 위와 같다. 해제 뒤에 이어 가면 비워진 풀을 다시 만들려다 ObjectDisposedException이 난다.
            ct.ThrowIfCancellationRequested();
            presenter.OnAfterHide(); presenter.Fire(UIPresenter.LifecycleEvent.AfterHide); // teardown 지점

            _active.Remove(presenter);
            Pool.Release(presenter.ViewBase.gameObject);   // OnReleaseItem: SetActive(false)
        }

        private void RefreshInputBlocking()
        {
            bool hasModal = _popups.All.Count > 0;

            if (_pages.Current != null)
            {
                _pages.Current.ViewBase.InputEnabled = !hasModal;
            }

            var below = _overlays.Below;
            for (int i = 0; i < below.Count; i++)
            {
                below[i].ViewBase.InputEnabled = !hasModal;
            }

            var above = _overlays.Above;
            for (int i = 0; i < above.Count; i++)
            {
                above[i].ViewBase.InputEnabled = true;
            }

            var popups = _popups.All;
            for (int i = 0; i < popups.Count; i++)
            {
                popups[i].ViewBase.InputEnabled = (i == popups.Count - 1);
            }
        }

        void IUIElementHost.RequestHide(UIPresenter presenter)
        {
            _hideRequested.Add(presenter);
            _queue.Enqueue(ct => HandleHideAsync(presenter, ct));
        }

        private async Awaitable HandleHideAsync(UIPresenter presenter, CancellationToken ct)
        {
            // 요청 표시는 숨김이 끝난 뒤에 내린다. 닫기 애니메이션 동안에도 팝업은 스택에 남아 있으므로,
            // 먼저 내리면 그 사이의 Popup<T>(reuse: true)가 닫히는 팝업을 돌려주고 아무것도 열리지 않는다.
            try
            {
                // 이미 숨겨졌거나 교체된 경우 중복 Hide 무시.
                if (!_active.Contains(presenter)) return;
                // 명시적 hide(교체 아님) → 이전 대상 없음. persistent 오버레이도 함께 숨긴다.
                await HideHostAsync(presenter, null, ct);
                if (_pages.Current == presenter) _pages.Clear();
                bool wasPopup = _popups.Remove(presenter);
                _overlays.Unregister(presenter);
                RefreshInputBlocking();
                if (wasPopup) PopupsChanged?.Invoke();
            }
            finally
            {
                _hideRequested.Remove(presenter);
            }
        }

        // 활성 UI를 전부 teardown하고 풀을 dispose한다. 캔버스 파괴는 호출자(Dispose)가 한다.
        private void ClearContent()
        {
            _queue.CancelAndClear();

            foreach (var p in _active)
            {
                p.OnBeforeHide(); p.Fire(UIPresenter.LifecycleEvent.BeforeHide);
                p.OnAfterHide(); p.Fire(UIPresenter.LifecycleEvent.AfterHide);
            }

            // 이 Clear는 겉보기보다 하는 일이 많다: HandleHideAsync는 `_active.Contains(presenter)`가
            // false면 곧장 return한다. Dispose 이후 큐에 남아 있던(또는 뒤늦게 들어오는) Hide
            // 요청이 이 return으로 걸러지지 않으면, HandleHideAsync 본문이 이어서 Root getter에
            // 닿아 ObjectDisposedException을 던지게 된다 — 그 예외는 OperationQueue가 로그로
            // 삼키므로 겉으로는 "그냥 씹힌 Hide 요청"처럼 보인다. 이 Clear를 지우는 리팩터링은
            // 이 가드를 조용히 무력화하니 주의.
            _active.Clear();
            _pendingPopups.Clear();
            _hideRequested.Clear();
            _pages.Clear();
            _popups.Clear();
            _overlays.Clear();
            _persistentOverlays.Clear();

            _pool?.Dispose(); // 풀은 캔버스 아래에서 재구성되므로 비운다(다음 표시에서 재생성).
            _pool = null;
        }

        // GO가 외부에서 파괴된 경우(fake-null): 이미 없는 GO를 Destroy하지 않고 참조만 버린다.
        private void DiscardRoot()
        {
            _pool?.Dispose();
            _pool = null;
            _root = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // 정리 경로는 이것 하나다. 씬 수명이므로 씬 이벤트를 따로 듣지 않는다.
            ClearContent();
            if (_root != null && _root.GO != null) UnityEngine.Object.Destroy(_root.GO);
            _root = null;
        }
    }

    internal interface IOverlayPlacement { bool Above { get; } }

    public static class UINavigatorRegistration
    {
        /// <summary>
        /// UINavigator를 컨테이너에 등록한다.
        /// 전제: 호출 전에 <see cref="IResourceService"/>가 이미 등록되어 있어야 한다
        /// (UINavigator 전용 풀과 UIInstanceFactory가 이를 사용).
        /// </summary>
        public static ContainerBuilder RegisterUINavigator(this ContainerBuilder builder,
                                                           UINavigatorSettings settings)
        {
            builder.RegisterValue(settings);
            builder.RegisterType(typeof(UIInstanceFactory), Lifetime.Singleton, Resolution.Lazy);

            // RegisterType을 쓸 수 없다 - Reflex의 TypeConstructionInfoCache는
            // type.GetConstructors()로 public 생성자만 보는데 UINavigator의 생성자는 internal이다.
            // public이 하나도 없으면 폴백 활성자(Expression.Default)가 null을 돌려주고,
            // 그 null이 AttributeInjector로 넘어가 NullReferenceException이 난다.
            // 생성자를 열지 않고(패키지만 만들도록) 팩토리로 직접 호출한다.
            return builder.RegisterFactory<IUINavigator>(
                c => new UINavigator(settings, c.Resolve<UIInstanceFactory>(), c.Resolve<IResourceService>()),
                Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
