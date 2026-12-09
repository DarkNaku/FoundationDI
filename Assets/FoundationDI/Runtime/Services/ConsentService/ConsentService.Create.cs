using System.Collections.Generic;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public sealed partial class ConsentService
    {
        /// <summary>
        /// DI 없이 동의 서비스를 만든다. Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="settings">동의 설정. null이면 에러를 남기고 null을 돌려준다.</param>
        /// <param name="prerequisites">UMP 전에 기다릴 선행 작업. 분석 서비스를 쓰면
        /// <see cref="AnalyticsService.CreateProviderInitializer"/>의 결과를 넣는다.</param>
        /// <param name="prompt">null이면 설정의 기본 약관 창(프리팹 또는 네이티브)을 쓴다.</param>
        /// <param name="dispatcher">null이면 <see cref="SharedMainThreadDispatcher"/>를 쓴다.</param>
        /// <param name="storage">null이면 PlayerPrefs에 약관 수락 버전을 저장한다.</param>
        public static IConsentService Create(ConsentServiceSettings settings,
                                             IReadOnlyList<IConsentPrerequisite> prerequisites = null,
                                             IPolicyAgreementPrompt prompt = null,
                                             IMainThreadDispatcher dispatcher = null,
                                             IPolicyAgreementStorage storage = null)
        {
            if (settings == null)
            {
                Debug.LogError("[ConsentService] ConsentServiceSettings가 null이다. 서비스를 등록하지 않는다.");
                return null;
            }

            dispatcher ??= SharedMainThreadDispatcher.Instance;
            storage ??= new PlayerPrefsPolicyAgreementStorage();

            var ump = settings.UseUmp ? UmpConsentFactory.Create(dispatcher) : new UnsupportedUmpConsent();
            var tracking = TrackingAuthorizationRegistry.Create(dispatcher);
            var resolvedPrompt = prompt ?? CreatePrompt(settings, dispatcher);

            return new ConsentService(settings.ToOptions(Debug.isDebugBuild), resolvedPrompt, storage, ump,
                                      tracking, dispatcher,
                                      new List<IConsentPrerequisite>(prerequisites ?? new IConsentPrerequisite[0]));
        }

        private static IPolicyAgreementPrompt CreatePrompt(ConsentServiceSettings settings, IMainThreadDispatcher dispatcher)
        {
            var prefabPrompt = new DefaultPolicyAgreementPrompt(settings.PromptPrefab, new UnityUrlOpener());

            if (!settings.UseNativePrompt) return prefabPrompt;

            return new NativePolicyAgreementPrompt(NativePolicyDialogFactory.Create(dispatcher), prefabPrompt);
        }
    }
}
