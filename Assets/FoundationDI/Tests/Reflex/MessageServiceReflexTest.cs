using DarkNaku.FoundationDI;
using NUnit.Framework;
using Reflex.Core;

public class MessageServiceReflexTest
{
    [Test]
    public void RegisterMessageService로_등록하면_IMessageService를_싱글턴으로_해석할_수_있다()
    {
        var builder = new ContainerBuilder();
        builder.RegisterMessageService();

        var container = builder.Build();

        var service = container.Resolve<IMessageService>();

        Assert.IsNotNull(service);
        Assert.IsInstanceOf<MessageService>(service);
        Assert.AreSame(service, container.Resolve<IMessageService>());

        Assert.DoesNotThrow(() => container.Dispose());
    }
}
