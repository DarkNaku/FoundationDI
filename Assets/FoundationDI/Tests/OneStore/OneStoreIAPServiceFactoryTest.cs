using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine.Purchasing;

// DI 없이 OneStoreIAPService.Create로 만드는 경로의 배선을 검증한다.
public class OneStoreIAPServiceFactoryTest
{
    private System.Func<string, IAPServiceDependencies, IIAPService> _original;
    private string _licenseKey;
    private IAPServiceDependencies _dependencies;

    [SetUp]
    public void SetUp()
    {
        _original = OneStoreIAPService.Factory;
        OneStoreIAPService.Factory = (licenseKey, dependencies) =>
        {
            _licenseKey = licenseKey;
            _dependencies = dependencies;
            return new OneStoreIAPService(new FakeOneStoreClient(), new ProductDefinition[0], dependencies);
        };
    }

    [TearDown]
    public void TearDown() => OneStoreIAPService.Factory = _original;

    [Test]
    public void 라이선스_키와_넘긴_의존을_싣고_검증기는_원스토어_기본값으로_채운다()
    {
        var fulfillment = Substitute.For<IIAPFulfillment>();

        var service = OneStoreIAPService.Create("license-key", fulfillment: fulfillment);

        Assert.IsInstanceOf<OneStoreIAPService>(service);
        Assert.AreEqual("license-key", _licenseKey);
        Assert.AreSame(fulfillment, _dependencies.Fulfillment);
        Assert.IsInstanceOf<OneStoreReceiptValidator>(_dependencies.Validator);
    }
}
