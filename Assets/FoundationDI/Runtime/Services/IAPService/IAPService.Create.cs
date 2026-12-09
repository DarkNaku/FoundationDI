using System;

namespace DarkNaku.FoundationDI
{
    public sealed partial class IAPService
    {
        // 테스트 seam. 에디트 모드에서는 Unity IAP가 스토어 팩토리를 등록하지 않아(런타임 초기화에서
        // 등록한다) StoreController를 만들 수 없다. 테스트는 이걸 바꿔 배선만 검증한다.
        internal static Func<IAPServiceDependencies, IIAPService> Factory = dependencies => new IAPService(dependencies);

        /// <summary>
        /// DI 없이 구매 서비스를 만든다. Reflex 등록도 이 메서드를 거친다. 상품은 Unity IAP Catalog에서 읽는다.
        /// </summary>
        /// <param name="options">null이면 기본 옵션.</param>
        /// <param name="fulfillment">null이면 지급 없이 확정한다(AutoConfirmFulfillment).</param>
        /// <param name="validator">null이면 Google Play 로컬 검증(CrossPlatformReceiptValidator).</param>
        /// <param name="asyncValidator">서버 검증. null이면 건너뛴다.</param>
        /// <param name="entitlements">null이면 PlayerPrefs에 소유를 캐시한다.</param>
        /// <param name="dispatcher">처음 시간 제한을 걸 때 불린다. null이면 <see cref="SharedMainThreadDispatcher"/>.</param>
        public static IIAPService Create(IAPServiceOptions options = null,
                                         IIAPFulfillment fulfillment = null,
                                         IReceiptValidator validator = null,
                                         IAsyncReceiptValidator asyncValidator = null,
                                         IEntitlementStorage entitlements = null,
                                         Func<IMainThreadDispatcher> dispatcher = null)
        {
            return Factory(new IAPServiceDependencies
            {
                Fulfillment = fulfillment ?? new AutoConfirmFulfillment(),
                Validator = validator ?? new CrossPlatformReceiptValidator(),
                AsyncValidator = asyncValidator,
                Entitlements = entitlements ?? new PlayerPrefsEntitlementStorage(),
                Options = options ?? new IAPServiceOptions(),
                Dispatcher = dispatcher ?? (() => SharedMainThreadDispatcher.Instance),
            });
        }
    }
}
