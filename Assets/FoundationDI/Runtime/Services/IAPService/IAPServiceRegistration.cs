#if FOUNDATIONDI_REFLEX
using Reflex.Core;
using Reflex.Enums;
using Resolution = Reflex.Enums.Resolution;

namespace DarkNaku.FoundationDI
{
    public static class IAPServiceRegistration
    {
        // 루트 IInstaller의 InstallBindings에서 호출한다. 상품은 Unity IAP Catalog에서 읽는다.
        //   builder.RegisterIAPService();
        //
        // 지급 핸들러를 쓰려면 같은 InstallBindings 어디서든(순서 무관) 함께 등록한다.
        //   builder.RegisterType(typeof(MyFulfillment), new[] { typeof(IIAPFulfillment) },
        //                        Lifetime.Singleton, Resolution.Lazy);
        public static ContainerBuilder RegisterIAPService(this ContainerBuilder builder, bool verboseLogging = false) =>
            builder.RegisterIAPService(new IAPServiceOptions { VerboseLogging = verboseLogging });

        public static ContainerBuilder RegisterIAPService(this ContainerBuilder builder, IAPServiceOptions options)
        {
            options ??= new IAPServiceOptions();

            builder.RegisterMainThreadDispatcher();

            // 지급 처리기·검증기·소유 저장소는 선택 등록이다. 없으면 IAPService.Create가 기본 구현으로 채운다.
            return builder.RegisterFactory<IIAPService>(container => IAPService.Create(
                options,
                TryResolve<IIAPFulfillment>(container),
                TryResolve<IReceiptValidator>(container),
                TryResolve<IAsyncReceiptValidator>(container),
                TryResolve<IEntitlementStorage>(container),
                container.Resolve<IMainThreadDispatcher>), Lifetime.Singleton, Resolution.Lazy);
        }

        // Reflex에는 TryResolve가 없어 HasBinding으로 먼저 묻는다 -
        // 미등록 계약에 Resolve를 부르면 UnknownContractException이 난다.
        internal static T TryResolve<T>(Container container) where T : class =>
            container.HasBinding<T>() ? container.Resolve<T>() : null;
    }
}
#endif
