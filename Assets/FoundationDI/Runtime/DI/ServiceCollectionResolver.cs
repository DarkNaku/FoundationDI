using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    /// <summary>
    /// DI 프레임워크 없이 쓰는 리졸버. 직접 만든 서비스 인스턴스를 담아 두고 씬 컴포넌트·프레젠터에 넘긴다.
    /// </summary>
    /// <example>
    /// var resolver = new ServiceCollectionResolver()
    ///     .Add&lt;ISoundService&gt;(new SoundService(soundSettings))
    ///     .Add&lt;IHapticService&gt;(new HapticService());
    /// resolver.InjectGameObject(sceneRoot);
    /// </example>
    public sealed class ServiceCollectionResolver : IServiceResolver
    {
        private const string PACKAGE_NAMESPACE = "DarkNaku.FoundationDI";

        private readonly Dictionary<Type, object> _services = new();

        // 구체 타입으로 넣은 인스턴스가 구현한 패키지 계약. 명시한 계약(_services)보다 뒤에 본다.
        private readonly Dictionary<Type, object> _implied = new();

        /// <summary>
        /// 계약 <typeparamref name="T"/>로 인스턴스를 담는다. 같은 계약을 다시 넣으면 교체한다.
        /// </summary>
        /// <remarks>
        /// 타입 인자를 생략해 구체 타입으로 넣어도(<c>Add(new SoundService(s))</c>) 인스턴스가 구현한
        /// 패키지 계약(<c>DarkNaku.FoundationDI</c> 네임스페이스의 인터페이스)으로도 해석된다 — 생략하면
        /// <c>TryResolve&lt;ISoundService&gt;</c>가 조용히 실패해 씬 컴포넌트의 소리·햅틱이 꺼지던 함정을 막는다.
        /// 계약으로 명시해 넣은 값이 이렇게 따라온 값보다 항상 우선한다.
        /// </remarks>
        public ServiceCollectionResolver Add<T>(T instance)
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));

            _services[typeof(T)] = instance;

            foreach (var contract in instance.GetType().GetInterfaces())
            {
                if (contract.Namespace != PACKAGE_NAMESPACE) continue;

                _implied[contract] = instance;
            }

            return this;
        }

        public T Resolve<T>()
        {
            if (TryResolve(out T resolved)) return resolved;

            throw new InvalidOperationException(
                $"[ServiceCollectionResolver] {typeof(T).Name}이(가) 담겨 있지 않다. Add로 먼저 넣는다.");
        }

        public bool TryResolve<T>(out T resolved)
        {
            if (_services.TryGetValue(typeof(T), out var instance) || _implied.TryGetValue(typeof(T), out instance))
            {
                resolved = (T)instance;
                return true;
            }

            resolved = default;
            return false;
        }

        // [Inject] 멤버는 Reflex 개념이라 다루지 않는다. receiver만 리졸버를 받는다.
        public void Inject(object target)
        {
            if (target is IServiceResolverReceiver receiver) receiver.Construct(this);
        }

        public void InjectGameObject(GameObject target)
        {
            if (target == null) return;

            foreach (var receiver in target.GetComponentsInChildren<IServiceResolverReceiver>(true))
            {
                receiver.Construct(this);
            }
        }
    }
}
