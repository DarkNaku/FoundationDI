using UnityEngine;
#if FOUNDATIONDI_REFLEX
using Reflex.Attributes;
#endif

namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// 런타임에 생성되는 UI 요소를 튜토리얼이 키로 가리킬 수 있게 한다.
    /// UI 프리팹의 버튼 등에 붙여두면 UINavigator가 그 View를 띄울 때마다 자동으로 등록된다.
    /// UINavigator는 이 컴포넌트의 존재를 모르고, 튜토리얼도 UINavigator에 의존하지 않는다.
    /// </summary>
    public sealed class TutorialTarget : MonoBehaviour, IServiceResolverReceiver
    {
        [SerializeField] private string _key;

        private ITutorialTargetRegistry _registry;
#if FOUNDATIONDI_REFLEX
        [Inject]
#endif
        public void Construct(IServiceResolver resolver)
        {
            if (resolver == null) return;

            // 이미 등록했으면 레지스트리를 바꾸지 않는다 — 바꾸면 OnDisable의 해제가 엉뚱한 레지스트리로 간다.
            if (_registered) return;

            // 해석에 성공했을 때만 바꾼다 — 서비스가 덜 담긴 리졸버로 다시 와도(Reflex 주입 뒤 손 주입) 받은 것을 잃지 않는다.
            if (resolver.TryResolve(out ITutorialTargetRegistry registry)) _registry = registry;

            // 활성화가 이미 지났으면(DI 없는 프로젝트의 늦은 주입) 바로 등록한다. 활성화 전이면
            // OnEnable이 등록한다 — Reflex 씬 주입은 Awake보다 먼저 오므로 그 순서를 바꾸지 않는다.
            if (_hasEnabled) TryRegister();
        }


        private bool _registered;
        private bool _hasEnabled;

        public string Key => _key;

        private void OnEnable() => HandleEnable();

        private void OnDisable()
        {
            if (!_registered) return;

            _registered = false;
            _registry?.Unregister(_key, transform);
        }

        // 주입 시점은 컨테이너 준비에 달려 있어 OnEnable보다 늦을 수 있다.
        // 등록이 끝날 때까지만 폴링한다(끝나면 아래 첫 줄에서 바로 반환).
        // enabled를 끄지 않는 이유: OnDisable이 불려 방금 한 등록을 스스로 취소하기 때문이다.
        private void Update()
        {
            if (_registered) return;

            TryRegister();
        }

        internal void HandleEnable()
        {
            _hasEnabled = true;
            TryRegister();
        }

        private void TryRegister()
        {
            if (_registered) return;
            if (_registry == null) return;
            if (string.IsNullOrWhiteSpace(_key)) return;
            if (!isActiveAndEnabled) return;

            _registered = true;
            _registry.Register(_key, transform);
        }
    }
}
