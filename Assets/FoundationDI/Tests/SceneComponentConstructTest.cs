using System;
using System.Text.RegularExpressions;
using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// DI 없는 프로젝트는 부트스트랩의 Awake·Start에서 InjectGameObject를 부르므로 씬 컴포넌트의
// OnEnable·Start가 이미 지난 뒤에 Construct가 온다. Reflex 주입 뒤 손 주입이 다시 올 수도 있다.
// EditMode는 생명주기를 돌리지 않으므로 컴포넌트가 여는 Handle* 훅으로 순서를 흉내 낸다.
public class SceneComponentConstructTest
{
    private GameObject _go;

    [SetUp]
    public void SetUp() => _go = new GameObject("component");

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    private static IServiceResolver ResolverWith<T>(T service) => new ServiceCollectionResolver().Add(service);

    [TestCase(typeof(UIButton))]
    [TestCase(typeof(MusicZone))]
    [TestCase(typeof(OutputVolumeSlider))]
    [TestCase(typeof(TutorialTarget))]
    [TestCase(typeof(TutorialSequenceBehaviour))]
    public void 씬_컴포넌트는_리졸버_receiver다(Type type)
    {
        Assert.IsTrue(typeof(IServiceResolverReceiver).IsAssignableFrom(type));
    }

    [Test]
    public void 음악_존은_Start_뒤에_Construct가_오면_그때_재생을_시작한다()
    {
        var zone = _go.AddComponent<MusicZone>();
        LogAssert.Expect(LogType.Warning, new Regex("ISoundService"));
        zone.HandleStart();
        Assert.IsFalse(zone.enabled, "서비스가 올 때까지 Update를 돌리지 않는다");

        // 트랙이 비어 있으면 시작 로직이 에러를 남긴다 — 시작 로직이 실행됐다는 관찰 지점이다.
        LogAssert.Expect(LogType.Error, new Regex("재생할 트랙이 지정되지 않았습니다"));
        zone.Construct(ResolverWith(Substitute.For<ISoundService>()));
    }

    [Test]
    public void 음악_존은_Construct가_두_번_와도_재생을_한_번만_시작한다()
    {
        var zone = _go.AddComponent<MusicZone>();
        var resolver = ResolverWith(Substitute.For<ISoundService>());
        zone.Construct(resolver);

        LogAssert.Expect(LogType.Error, new Regex("재생할 트랙이 지정되지 않았습니다"));
        zone.HandleStart();
        zone.Construct(resolver);

        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 볼륨_슬라이더는_Start_뒤에_Construct가_오면_저장된_볼륨을_적용한다()
    {
        var slider = _go.AddComponent<OutputVolumeSlider>();
        var sound = Substitute.For<ISoundService>();
        sound.GetSavedOutputVolume(Arg.Any<string>()).Returns(0.25f);
        slider.HandleAwake();
        LogAssert.Expect(LogType.Warning, new Regex("ISoundService"));
        slider.HandleStart();

        slider.Construct(ResolverWith(sound));

        sound.Received(1).GetSavedOutputVolume(Arg.Any<string>());
        Assert.AreEqual(0.25f, _go.GetComponent<Slider>().value, 0.0001f);
    }

    [Test]
    public void 볼륨_슬라이더는_Construct가_두_번_와도_저장된_볼륨을_한_번만_적용한다()
    {
        var slider = _go.AddComponent<OutputVolumeSlider>();
        var sound = Substitute.For<ISoundService>();
        var resolver = ResolverWith(sound);
        slider.HandleAwake();
        slider.Construct(resolver);
        slider.HandleStart();

        slider.Construct(resolver);

        sound.Received(1).GetSavedOutputVolume(Arg.Any<string>());
    }

    [Test]
    public void 튜토리얼_타깃은_활성화_뒤에_Construct가_오면_그때_등록한다()
    {
        var target = _go.AddComponent<TutorialTarget>();
        SetKey(target, "start-button");
        var registry = Substitute.For<ITutorialTargetRegistry>();
        target.HandleEnable();

        target.Construct(ResolverWith(registry));

        registry.Received(1).Register("start-button", _go.transform);
    }

    [Test]
    public void 튜토리얼_타깃은_Construct가_두_번_와도_한_번만_등록한다()
    {
        var target = _go.AddComponent<TutorialTarget>();
        SetKey(target, "start-button");
        var registry = Substitute.For<ITutorialTargetRegistry>();
        var resolver = ResolverWith(registry);
        target.Construct(resolver);
        target.HandleEnable();

        target.Construct(resolver);

        registry.Received(1).Register("start-button", _go.transform);
    }

    [Test]
    public void 튜토리얼_타깃은_활성화_전에_온_Construct로는_등록하지_않는다()
    {
        var target = _go.AddComponent<TutorialTarget>();
        SetKey(target, "start-button");
        var registry = Substitute.For<ITutorialTargetRegistry>();

        target.Construct(ResolverWith(registry));

        registry.DidNotReceive().Register(Arg.Any<string>(), Arg.Any<Transform>());
    }

    [Test]
    public void 튜토리얼_시퀀스는_Start_뒤에_Construct가_오면_그때_등록한다()
    {
        var sequence = _go.AddComponent<TutorialSequenceBehaviour>();
        var tutorial = Substitute.For<ITutorialManager>();
        sequence.HandleStart();

        sequence.Construct(ResolverWith(tutorial));

        tutorial.Received(1).Register(Arg.Any<TutorialSequence>());
    }

    [Test]
    public void 튜토리얼_시퀀스는_Construct가_두_번_와도_한_번만_등록한다()
    {
        var sequence = _go.AddComponent<TutorialSequenceBehaviour>();
        var tutorial = Substitute.For<ITutorialManager>();
        var resolver = ResolverWith(tutorial);
        sequence.Construct(resolver);
        sequence.HandleStart();

        sequence.Construct(resolver);

        tutorial.Received(1).Register(Arg.Any<TutorialSequence>());
    }

    [Test]
    public void 튜토리얼_시퀀스는_Start_전에_온_Construct로는_등록하지_않는다()
    {
        var sequence = _go.AddComponent<TutorialSequenceBehaviour>();
        var tutorial = Substitute.For<ITutorialManager>();

        sequence.Construct(ResolverWith(tutorial));

        tutorial.DidNotReceive().Register(Arg.Any<TutorialSequence>());
    }

    private static void SetKey(TutorialTarget target, string key)
    {
        var field = typeof(TutorialTarget).GetField("_key",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        field.SetValue(target, key);
    }
}
