using Reflex.Core;
using Reflex.Enums;

namespace DarkNaku.FoundationDI
{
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

            // RegisterType을 쓸 수 없다 - Reflex의 TypeConstructionInfoCache는
            // type.GetConstructors()로 public 생성자만 보는데 UINavigator의 생성자는 internal이다.
            // public이 하나도 없으면 폴백 활성자(Expression.Default)가 null을 돌려주고,
            // 그 null이 AttributeInjector로 넘어가 NullReferenceException이 난다.
            // 생성자를 열지 않고 DI 없는 경로와 같은 UINavigator.Create를 부른다.
            return builder.RegisterFactory<IUINavigator>(
                c => UINavigator.Create(settings, c.Resolve<IResourceService>(), c.Resolve<IServiceResolver>()),
                Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
