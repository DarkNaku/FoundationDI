using System.Collections;
using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// DI 컨테이너 없이 UINavigator.Create로 만든 내비게이터가 동작하는지 본다.
public class UINavigatorFactoryTests
{
    public class V : UIView { }

    [UIPrefab("UI/FactorySample")]
    public class P : UIPagePresenter<V>
    {
        public bool Shown;
        protected internal override void OnAfterShow() => Shown = true;
    }

    [UIPrefab("UI/FactorySample")]
    public class ReceiverP : UIPagePresenter<V>, IServiceResolverReceiver
    {
        public IServiceResolver Resolver;
        public bool Shown;
        public void Construct(IServiceResolver resolver) => Resolver = resolver;
        protected internal override void OnAfterShow() => Shown = true;
    }

    private GameObject _prefab;
    private UINavigatorSettings _settings;

    [SetUp]
    public void SetUp()
    {
        _prefab = new GameObject("factoryPrefab", typeof(RectTransform));
        _prefab.AddComponent<V>();
        _settings = ScriptableObject.CreateInstance<UINavigatorSettings>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_prefab);
        Object.DestroyImmediate(_settings);
    }

    private IResourceService Resource()
    {
        var resource = Substitute.For<IResourceService>();
        resource.Load<GameObject>("UI/FactorySample").Returns(_prefab);
        return resource;
    }

    [UnityTest]
    public IEnumerator 리졸버_없이_만든_내비게이터로_페이지를_띄운다() => AwaitableTest.Run(async () =>
    {
        var navigator = UINavigator.Create(_settings, Resource());
        var page = navigator.Page<P>();

        await AwaitableTest.WaitUntil(() => page.Shown);
        Assert.IsTrue(page.Shown);

        navigator.Dispose();
    });

    [UnityTest]
    public IEnumerator 넘긴_리졸버를_receiver_프레젠터에_넘긴다() => AwaitableTest.Run(async () =>
    {
        var resolver = new ServiceCollectionResolver();
        var navigator = UINavigator.Create(_settings, Resource(), resolver);
        var page = navigator.Page<ReceiverP>();

        await AwaitableTest.WaitUntil(() => page.Shown);
        Assert.AreSame(resolver, page.Resolver);

        navigator.Dispose();
    });

    [Test]
    public void 리소스_서비스가_없으면_예외를_던진다()
    {
        Assert.Throws<System.ArgumentNullException>(() => UINavigator.Create(_settings, null));
    }
}
