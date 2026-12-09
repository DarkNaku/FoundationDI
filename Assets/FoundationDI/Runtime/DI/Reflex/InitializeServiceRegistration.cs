using Reflex.Core;
using Reflex.Enums;

namespace DarkNaku.FoundationDI
{
    public static class InitializeServiceRegistration
    {
        /// <summary>
        /// InitializeService를 컨테이너에 싱글턴으로 등록한다.
        /// IServiceResolver는 ServiceResolverBootstrap이 자동 등록한다.
        /// </summary>
        public static ContainerBuilder RegisterInitializeService(
            this ContainerBuilder builder)
        {
            return builder.RegisterType(
                typeof(InitializeService), new[] { typeof(IInitializeService) },
                Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
