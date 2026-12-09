using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine.Purchasing;

// DI 없이 IAPService.Create로 만드는 경로의 배선을 검증한다.
// 에디트 모드에서는 StoreController를 만들 수 없어 Factory seam을 바꿔 끼운다.
public class IAPServiceFactoryTest
{
    private System.Func<IAPServiceDependencies, IIAPService> _original;
    private IAPServiceDependencies _dependencies;

    [SetUp]
    public void SetUp()
    {
        _original = IAPService.Factory;
        IAPService.Factory = dependencies =>
        {
            _dependencies = dependencies;
            var store = new UnityIAPStoreHarness();
            return new IAPService(store.Store, store.Products, store.Purchases, new ProductDefinition[0], dependencies);
        };
    }

    [TearDown]
    public void TearDown() => IAPService.Factory = _original;

    [Test]
    public void 넘긴_의존을_그대로_싣는다()
    {
        var fulfillment = Substitute.For<IIAPFulfillment>();
        var validator = Substitute.For<IAsyncReceiptValidator>();
        var options = new IAPServiceOptions { VerboseLogging = true };

        var service = IAPService.Create(options, fulfillment, asyncValidator: validator);

        Assert.IsInstanceOf<IAPService>(service);
        Assert.AreSame(fulfillment, _dependencies.Fulfillment);
        Assert.AreSame(validator, _dependencies.AsyncValidator);
        Assert.AreSame(options, _dependencies.Options);
    }

    [Test]
    public void 넘기지_않은_의존은_기본_구현으로_채운다()
    {
        IAPService.Create();

        Assert.IsInstanceOf<AutoConfirmFulfillment>(_dependencies.Fulfillment);
        Assert.IsInstanceOf<CrossPlatformReceiptValidator>(_dependencies.Validator);
        Assert.IsInstanceOf<PlayerPrefsEntitlementStorage>(_dependencies.Entitlements);
        Assert.IsNotNull(_dependencies.Options);
        Assert.IsNotNull(_dependencies.Dispatcher);
    }
}
