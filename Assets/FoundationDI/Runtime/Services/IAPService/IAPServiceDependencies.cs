using System;

namespace DarkNaku.FoundationDI
{
    // IAPService.Create가 모은 의존들. 테스트 seam(IAPService.Factory)에 한 덩어리로 넘긴다.
    internal sealed class IAPServiceDependencies
    {
        public IIAPFulfillment Fulfillment;
        public IReceiptValidator Validator;
        public IAsyncReceiptValidator AsyncValidator;
        public IEntitlementStorage Entitlements;
        public IAPServiceOptions Options;

        // 시간 제한을 처음 걸 때 해석한다. 에디트 모드에서 해석하면 러너의 DontDestroyOnLoad가 던진다.
        public Func<IMainThreadDispatcher> Dispatcher;
    }
}
