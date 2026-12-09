using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public sealed partial class AnalyticsService
    {
        /// <summary>
        /// 설정의 provider들을 만들어 SDK 초기화기를 돌려준다. ConsentService의 선행 작업으로도 넘긴다
        /// (Google이 UMP 전에 Firebase 초기화를 요구한다).
        /// </summary>
        public static AnalyticsProviderInitializer CreateProviderInitializer(AnalyticsServiceSettings settings)
        {
            if (settings == null)
            {
                Debug.LogError("[AnalyticsService] AnalyticsServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            var types = settings.ResolveProviders(Application.isEditor);
            var providers = new AnalyticsProviderFactory().CreateAll(types, settings.ToOptions(), settings.ProviderSettings);

            return new AnalyticsProviderInitializer(providers);
        }

        /// <summary>
        /// DI 없이 분석 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="settings">분석 설정. null이면 에러를 남기고 null을 돌려준다.</param>
        /// <param name="initializer">null이면 <see cref="CreateProviderInitializer"/>로 만든다. 동의 서비스에
        /// 선행 작업으로 넘긴 것과 같은 인스턴스를 넘겨야 SDK가 한 번만 초기화된다.</param>
        /// <param name="consent">Wait For Consent가 켜져 있을 때 수집을 게이트할 동의 서비스.</param>
        public static IAnalyticsService Create(AnalyticsServiceSettings settings,
                                               AnalyticsProviderInitializer initializer = null,
                                               IConsentService consent = null)
        {
            if (settings == null)
            {
                Debug.LogError("[AnalyticsService] AnalyticsServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            initializer ??= CreateProviderInitializer(settings);
            var testLab = settings.ExcludeFirebaseTestLab ? new FirebaseTestLabDetector() : null;

            return new AnalyticsService(initializer, settings.ToOptions(), ResolveConsent(settings, consent), testLab);
        }

        private static IConsentService ResolveConsent(AnalyticsServiceSettings settings, IConsentService consent)
        {
            if (!settings.WaitForConsent) return null;
            if (consent != null) return consent;

            Debug.LogWarning("[AnalyticsService] Wait For Consent가 켜져 있지만 IConsentService가 등록되지 않았다. " +
                             "동의를 기다리지 않고 수집한다.");
            return null;
        }
    }
}
