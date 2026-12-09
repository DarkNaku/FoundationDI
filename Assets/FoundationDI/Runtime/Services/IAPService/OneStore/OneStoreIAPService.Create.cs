using System;
using UnityEngine;

namespace DarkNaku.FoundationDI
{
    public sealed partial class OneStoreIAPService
    {
        // 테스트 seam. 에디트 모드에는 원스토어 SDK가 없다 — 테스트는 이걸 바꿔 배선만 검증한다.
        internal static Func<string, IAPServiceDependencies, IIAPService> Factory = CreateDefault;

        /// <summary>
        /// DI 없이 원스토어 구매 서비스를 만든다(원스토어 빌드에서만). Reflex 등록도 이 메서드를 거친다.
        /// </summary>
        /// <param name="licenseKey">원스토어 개발자센터 > 앱 > 인앱 > 라이선스 관리의 공개 키. SDK가 구매 서명 검증에 쓴다.</param>
        /// <remarks>상품은 IAP Catalog에서 읽고 스토어 ID 키는 "OneStore"다(비면 공용 ID).
        /// 나머지 인자는 <see cref="IAPService.Create"/>와 같다. 검증기 기본값만 원스토어용이다.</remarks>
        public static IIAPService Create(string licenseKey,
                                         IAPServiceOptions options = null,
                                         IIAPFulfillment fulfillment = null,
                                         IReceiptValidator validator = null,
                                         IAsyncReceiptValidator asyncValidator = null,
                                         IEntitlementStorage entitlements = null,
                                         Func<IMainThreadDispatcher> dispatcher = null)
        {
            if (string.IsNullOrEmpty(licenseKey))
            {
                Debug.LogError("[OneStoreIAPService] 라이선스 키가 비어 있다. 구매 서명을 검증할 수 없어 결제가 실패한다.");
            }

            return Factory(licenseKey, new IAPServiceDependencies
            {
                Fulfillment = fulfillment ?? new AutoConfirmFulfillment(),
                // 구글 Tangle 검증기(CrossPlatformReceiptValidator)는 원스토어 영수증을 검증할 수 없다.
                Validator = validator ?? new OneStoreReceiptValidator(),
                AsyncValidator = asyncValidator,
                Entitlements = entitlements ?? new PlayerPrefsEntitlementStorage(),
                Options = options ?? new IAPServiceOptions(),
                Dispatcher = dispatcher ?? (() => SharedMainThreadDispatcher.Instance),
            });
        }

        private static IIAPService CreateDefault(string licenseKey, IAPServiceDependencies dependencies) =>
            new OneStoreIAPService(CreateClient(licenseKey, dependencies.Dispatcher),
                                   UnityIAPCatalog.Resolve(dependencies.Options, StoreName),
                                   dependencies);

        private static IOneStoreClient CreateClient(string licenseKey, Func<IMainThreadDispatcher> dispatcher)
        {
#if UNITY_ANDROID
            if (Application.platform == RuntimePlatform.Android) return new OneStorePurchaseClient(licenseKey, dispatcher);
#endif
            return new UnsupportedOneStoreClient();
        }
    }
}
