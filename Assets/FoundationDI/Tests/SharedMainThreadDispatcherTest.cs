using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;

public class SharedMainThreadDispatcherTest
{
    private int _created;

    [SetUp]
    public void SetUp()
    {
        _created = 0;
        SharedMainThreadDispatcher.ResetForTests();
        SharedMainThreadDispatcher.Factory = () =>
        {
            _created++;
            return Substitute.For<IAdDispatcher>();
        };
    }

    [TearDown]
    public void TearDown()
    {
        SharedMainThreadDispatcher.ResetForTests();
    }

    [Test]
    public void 반복_접근해도_같은_인스턴스를_돌려준다()
    {
        Assert.AreSame(SharedMainThreadDispatcher.Instance, SharedMainThreadDispatcher.Instance);
    }

    [Test]
    public void 처음_접근할_때_한_번만_만든다()
    {
        Assert.AreEqual(0, _created);

        _ = SharedMainThreadDispatcher.Instance;
        _ = SharedMainThreadDispatcher.Instance;

        Assert.AreEqual(1, _created);
    }
}
