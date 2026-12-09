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

    // 도메인 리로드를 끈 프로젝트(Enter Play Mode Options)에서는 정적 필드가 Play 사이에 남는다.
    // 러너는 Play 종료와 함께 파괴되므로 다음 세션 시작에 인스턴스를 비워야 새 러너를 만든다.
    [Test]
    public void 플레이_세션_시작_훅이_인스턴스를_비운다()
    {
        var hook = typeof(SharedMainThreadDispatcher).GetMethod("ResetForPlaySession",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(hook, "플레이 세션 시작 훅이 없다");

        var attribute = (UnityEngine.RuntimeInitializeOnLoadMethodAttribute)System.Attribute.GetCustomAttribute(
            hook, typeof(UnityEngine.RuntimeInitializeOnLoadMethodAttribute));
        Assert.IsNotNull(attribute);
        Assert.AreEqual(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration, attribute.loadType);

        var first = SharedMainThreadDispatcher.Instance;
        hook.Invoke(null, null);

        Assert.AreNotSame(first, SharedMainThreadDispatcher.Instance);
        Assert.AreEqual(2, _created);
    }
}
