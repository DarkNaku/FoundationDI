using DarkNaku.FoundationDI;
using NUnit.Framework;
using Reflex.Core;

public class HapticServiceReflexTest
{
    [Test]
    public void RegisterHapticService로_등록하면_IHapticService가_해석된다()
    {
        var builder = new ContainerBuilder();
        builder.RegisterHapticService();
        var container = builder.Build();

        var haptic = container.Resolve<IHapticService>();

        Assert.IsNotNull(haptic);
        Assert.IsInstanceOf<HapticService>(haptic);
    }
}
