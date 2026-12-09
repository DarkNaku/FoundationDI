using System;
using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class ServiceCollectionResolverTest
{
    private sealed class ReceiverBehaviour : MonoBehaviour, IServiceResolverReceiver
    {
        public IServiceResolver Received;

        public void Construct(IServiceResolver resolver) => Received = resolver;
    }

    private GameObject _go;

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    [Test]
    public void 넣은_인스턴스를_해석한다()
    {
        var message = Substitute.For<IMessageService>();
        var resolver = new ServiceCollectionResolver().Add(message);

        Assert.AreSame(message, resolver.Resolve<IMessageService>());
    }

    [Test]
    public void 없는_계약을_해석하면_타입이름을_담은_예외를_던진다()
    {
        var resolver = new ServiceCollectionResolver();

        var exception = Assert.Throws<InvalidOperationException>(() => resolver.Resolve<IMessageService>());

        StringAssert.Contains("IMessageService", exception.Message);
    }

    [Test]
    public void 없는_계약은_TryResolve가_false를_돌려준다()
    {
        var resolver = new ServiceCollectionResolver();

        Assert.IsFalse(resolver.TryResolve(out IMessageService resolved));
        Assert.IsNull(resolved);
    }

    [Test]
    public void 넣은_계약은_TryResolve가_true와_인스턴스를_돌려준다()
    {
        var message = Substitute.For<IMessageService>();
        var resolver = new ServiceCollectionResolver().Add(message);

        Assert.IsTrue(resolver.TryResolve(out IMessageService resolved));
        Assert.AreSame(message, resolved);
    }

    [Test]
    public void 같은_계약을_다시_넣으면_마지막_값으로_교체한다()
    {
        var first = Substitute.For<IMessageService>();
        var second = Substitute.For<IMessageService>();
        var resolver = new ServiceCollectionResolver().Add(first).Add(second);

        Assert.AreSame(second, resolver.Resolve<IMessageService>());
    }

    [Test]
    public void null을_넣으면_예외를_던진다()
    {
        var resolver = new ServiceCollectionResolver();

        Assert.Throws<ArgumentNullException>(() => resolver.Add<IMessageService>(null));
    }

    [Test]
    public void Inject는_receiver에_자신을_넘긴다()
    {
        var resolver = new ServiceCollectionResolver();
        var receiver = Substitute.For<IServiceResolverReceiver>();

        resolver.Inject(receiver);

        receiver.Received(1).Construct(resolver);
    }

    [Test]
    public void Inject는_receiver가_아닌_대상을_무시한다()
    {
        var resolver = new ServiceCollectionResolver();

        Assert.DoesNotThrow(() => resolver.Inject(new object()));
        Assert.DoesNotThrow(() => resolver.Inject(null));
    }

    [Test]
    public void InjectGameObject는_비활성_자식의_receiver에도_자신을_넘긴다()
    {
        _go = new GameObject("root");
        var child = new GameObject("child");
        child.transform.SetParent(_go.transform);
        child.SetActive(false);
        var rootReceiver = _go.AddComponent<ReceiverBehaviour>();
        var childReceiver = child.AddComponent<ReceiverBehaviour>();
        var resolver = new ServiceCollectionResolver();

        resolver.InjectGameObject(_go);

        Assert.AreSame(resolver, rootReceiver.Received);
        Assert.AreSame(resolver, childReceiver.Received);
    }

    [Test]
    public void InjectGameObject는_null을_무시한다()
    {
        var resolver = new ServiceCollectionResolver();

        Assert.DoesNotThrow(() => resolver.InjectGameObject(null));
    }

    [Test]
    public void 구체_타입으로_넣어도_패키지_계약으로_해석된다()
    {
        var message = new MessageService();
        var resolver = new ServiceCollectionResolver().Add(message);

        Assert.AreSame(message, resolver.Resolve<IMessageService>());
        Assert.AreSame(message, resolver.Resolve<MessageService>());
    }

    [Test]
    public void 계약으로_명시해_넣은_값이_구체_타입에서_따라온_값보다_우선한다()
    {
        var explicitMessage = Substitute.For<IMessageService>();
        var resolver = new ServiceCollectionResolver()
            .Add(explicitMessage)
            .Add(new MessageService());

        Assert.AreSame(explicitMessage, resolver.Resolve<IMessageService>());
    }
}
