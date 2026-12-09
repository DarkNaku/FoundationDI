using Reflex.Core;
using Reflex.Enums;
using UnityEngine;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public static class AnalyticsServiceRegistration
    {
        // 루트 IInstaller의 InstallBindings에서 호출한다.
        //   builder.RegisterAnalyticsService(_analyticsServiceSettings);
        // 조립은 AnalyticsService.Create가 한다 — DI 없이 만드는 경로와 한 벌이다.
        public static ContainerBuilder RegisterAnalyticsService(this ContainerBuilder builder,
                                                                AnalyticsServiceSettings settings)
        {
            if (settings == null)
            {
                Debug.LogError("[AnalyticsService] AnalyticsServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return builder;
            }

            builder.RegisterValue(settings);

            // 초기화기는 ConsentService의 선행 작업으로도 노출한다 — 같은 인스턴스여야 SDK가 한 번만 초기화된다.
            builder.RegisterFactory<AnalyticsProviderInitializer>(
                _ => AnalyticsService.CreateProviderInitializer(settings),
                new[] { typeof(AnalyticsProviderInitializer), typeof(IConsentPrerequisite) },
                Lifetime.Singleton, Resolution.Lazy);

            return builder.RegisterFactory<IAnalyticsService>(container => AnalyticsService.Create(
                settings,
                container.Resolve<AnalyticsProviderInitializer>(),
                settings.WaitForConsent && container.HasBinding<IConsentService>()
                    ? container.Resolve<IConsentService>()
                    : null), Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
