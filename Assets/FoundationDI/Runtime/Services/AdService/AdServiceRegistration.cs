using Reflex.Core;
using Reflex.Enums;
using UnityEngine;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public static class AdServiceRegistration
    {
        // 루트 IInstaller의 InstallBindings에서 호출한다.
        //   builder.RegisterAdService(_adServiceSettings);
        // 조립은 AdService.Create가 한다 — DI 없이 만드는 경로와 한 벌이다.
        public static ContainerBuilder RegisterAdService(this ContainerBuilder builder,
                                                         AdServiceSettings settings)
        {
            if (settings == null)
            {
                Debug.LogError("[AdService] AdServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return builder;
            }

            builder.RegisterValue(settings);
            builder.RegisterType(typeof(PlayerPrefsAdRemovalStorage), new[] { typeof(IAdRemovalStorage) },
                                 Lifetime.Singleton, Resolution.Lazy);
            builder.RegisterMainThreadDispatcher();

            return builder.RegisterFactory<IAdService>(container => AdService.Create(
                settings,
                container.HasBinding<IConsentService>() ? container.Resolve<IConsentService>() : null,
                settings.ReportStateToAnalytics && container.HasBinding<IAnalyticsService>()
                    ? container.Resolve<IAnalyticsService>()
                    : null,
                container.Resolve<IAdDispatcher>(),
                container.Resolve<IAdRemovalStorage>()), Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
