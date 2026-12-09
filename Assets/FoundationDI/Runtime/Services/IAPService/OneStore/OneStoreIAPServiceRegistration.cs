#if FOUNDATIONDI_REFLEX
using Reflex.Core;
using Reflex.Enums;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public static class OneStoreIAPServiceRegistration
    {
        // 루트 IInstaller의 InstallBindings에서 RegisterIAPService 대신 호출한다(원스토어 빌드에서만).
        //   builder.RegisterOneStoreIAPService(licenseKey);
        //
        // licenseKey는 원스토어 개발자센터 > 앱 > 인앱 > 라이선스 관리의 공개 키다. SDK가 구매 서명 검증에 쓴다.
        // 상품은 IAP Catalog에서 읽고 스토어 ID 키는 "OneStore"다(비면 공용 ID).
        // 지급 처리기·검증기·소유 저장소는 RegisterIAPService와 같은 방식으로 선택 등록한다.
        public static ContainerBuilder RegisterOneStoreIAPService(this ContainerBuilder builder, string licenseKey,
                                                                  IAPServiceOptions options = null)
        {
            builder.RegisterMainThreadDispatcher();

            return builder.RegisterFactory<IIAPService>(container => OneStoreIAPService.Create(
                licenseKey,
                options,
                IAPServiceRegistration.TryResolve<IIAPFulfillment>(container),
                IAPServiceRegistration.TryResolve<IReceiptValidator>(container),
                IAPServiceRegistration.TryResolve<IAsyncReceiptValidator>(container),
                IAPServiceRegistration.TryResolve<IEntitlementStorage>(container),
                container.Resolve<IMainThreadDispatcher>), Lifetime.Singleton, Resolution.Lazy);
        }
    }
}
#endif
