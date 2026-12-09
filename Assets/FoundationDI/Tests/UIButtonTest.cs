using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonTest
{
    private GameObject _go;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("button");
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    [Test]
    public void 서비스가_하나도_등록되지_않아도_클릭이_예외를_내지_않는다()
    {
        var button = _go.AddComponent<UIButton>();

        Assert.DoesNotThrow(() => button.onClick.Invoke());
    }

    [Test]
    public void 햅틱서비스가_등록되지_않아도_주입이_예외를_내지_않는다()
    {
        var resolver = new ServiceCollectionResolver().Add(Substitute.For<ISoundService>());
        var button = _go.AddComponent<UIButton>();

        Assert.DoesNotThrow(() => button.Construct(resolver));
    }

    [Test]
    public void 사운드서비스가_등록되면_클릭시_지정한_SFX로_사운드를_만든다()
    {
        var sound = Substitute.For<ISoundService>();
        var sfx = SFX.FromTag("Click");
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(sfx, default, useHaptic: false, HapticImpact.Light);
        button.SetServicesForTest(sound, null);

        button.onClick.Invoke();

        sound.Received(1).CreateSound(sfx);
    }

    [Test]
    public void SFX를_지정하지_않으면_사운드를_만들지_않는다()
    {
        var sound = Substitute.For<ISoundService>();
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(SFX.Null, default, useHaptic: false, HapticImpact.Light);
        button.SetServicesForTest(sound, null);

        button.onClick.Invoke();

        sound.DidNotReceiveWithAnyArgs().CreateSound(default(SFX));
    }

    [Test]
    public void 햅틱을_켜면_클릭시_지정한_강도로_Impact를_부른다()
    {
        var haptic = Substitute.For<IHapticService>();
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(SFX.Null, default, useHaptic: true, HapticImpact.Heavy);
        button.SetServicesForTest(null, haptic);

        button.onClick.Invoke();

        haptic.Received(1).Impact(HapticImpact.Heavy, Arg.Any<float>());
    }

    [Test]
    public void 햅틱을_끄면_클릭해도_Impact를_부르지_않는다()
    {
        var haptic = Substitute.For<IHapticService>();
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(SFX.Null, default, useHaptic: false, HapticImpact.Heavy);
        button.SetServicesForTest(null, haptic);

        button.onClick.Invoke();

        haptic.DidNotReceiveWithAnyArgs().Impact(default, default);
    }

    // LogAssert는 경고 로그를 실패로 잡지 않으므로 "한 번만"을 검증하지 못한다.
    // 직접 세어야 한다.
    [Test]
    public void SFX가_지정됐는데_사운드서비스가_없으면_한_번만_경고한다()
    {
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(SFX.FromTag("Click"), default, useHaptic: false, HapticImpact.Light);
        button.SetServicesForTest(null, null);

        int warnings = 0;
        Application.LogCallback handler = (condition, stack, type) =>
        {
            if (type == LogType.Warning && condition.Contains("ISoundService")) warnings++;
        };

        Application.logMessageReceived += handler;
        try
        {
            button.onClick.Invoke();
            button.onClick.Invoke();
        }
        finally
        {
            Application.logMessageReceived -= handler;
        }

        Assert.AreEqual(1, warnings, "두 번 클릭해도 경고는 한 번이어야 한다");
    }

    // ---- 누르고 있기 반복 ----

    private const float Delay = 0.45f;
    private const float IntervalStart = 0.16f;
    private const float IntervalEnd = 0.05f;
    private const int AccelerationCount = 20;

    private int _clicks;

    private UIButton NewRepeatButton(bool repeat = true)
    {
        var button = _go.AddComponent<UIButton>();
        button.ConfigureRepeatForTest(repeat, Delay, IntervalStart, IntervalEnd, AccelerationCount);
        _clicks = 0;
        button.onClick.AddListener(() => _clicks++);
        return button;
    }

    // EventSystem 없이 Selectable의 포인터 경로를 그대로 탄다(UIScaleButtonTest와 같은 방식).
    private static PointerEventData NewPointer() => new PointerEventData(EventSystem.current);

    // 실제 EventSystem 순서: Up 다음 Click.
    private static void Release(UIButton button)
    {
        button.OnPointerUp(NewPointer());
        button.OnPointerClick(NewPointer());
    }

    [Test]
    public void 반복이_꺼져_있으면_누르고_있어도_클릭은_떼는_순간_한_번이다()
    {
        var button = NewRepeatButton(repeat: false);

        button.OnPointerDown(NewPointer());
        button.TickRepeat(2f);
        Assert.AreEqual(0, _clicks);

        Release(button);
        Assert.AreEqual(1, _clicks);
    }

    [Test]
    public void 지연_시간_전에_떼면_일반_클릭_한_번이다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.TickRepeat(0.4f);
        Release(button);

        Assert.AreEqual(1, _clicks);
    }

    [Test]
    public void 지연_시간이_지나면_클릭이_반복된다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.TickRepeat(Delay);
        Assert.AreEqual(1, _clicks, "지연 시간이 지나면 첫 반복");

        button.TickRepeat(IntervalStart - 0.01f);
        Assert.AreEqual(1, _clicks, "간격이 지나기 전에는 그대로");

        button.TickRepeat(0.02f);
        Assert.AreEqual(2, _clicks, "간격이 지나면 두 번째 반복");
    }

    [Test]
    public void 반복_간격은_횟수에_따라_시작값에서_끝값으로_줄어든다()
    {
        const float step = 0.0005f;
        var button = NewRepeatButton();
        button.OnPointerDown(NewPointer());

        float elapsed = 0f;
        float lastClickAt = 0f;
        float lastInterval = 0f;
        while (_clicks <= AccelerationCount + 1 && elapsed < 10f)
        {
            int before = _clicks;
            button.TickRepeat(step);
            elapsed += step;
            if (_clicks > before)
            {
                if (before > 0) lastInterval = elapsed - lastClickAt;
                lastClickAt = elapsed;
            }
        }

        Assert.AreEqual(IntervalEnd, lastInterval, 0.002f, "가속이 끝나면 끝값 간격으로 반복");
    }

    [Test]
    public void 반복이_한_번이라도_났으면_뗄_때_클릭이_더_나가지_않는다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.TickRepeat(Delay);
        Assert.AreEqual(1, _clicks, "누르고 있는 동안 반복이 한 번 났다");
        Release(button);
        Assert.AreEqual(1, _clicks, "뗄 때 한 번 더 구매되면 안 된다");

        button.OnPointerDown(NewPointer());
        Release(button);
        Assert.AreEqual(2, _clicks, "다음 짧은 탭은 정상 클릭");
    }

    [Test]
    public void 포인터가_버튼_밖으로_나가면_반복이_멈춘다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.TickRepeat(Delay);
        button.OnPointerExit(NewPointer());
        button.TickRepeat(1f);

        Assert.AreEqual(1, _clicks);
    }

    [Test]
    public void 누르는_중_interactable이_꺼지면_반복이_멈추고_다시_켜져도_재개하지_않는다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.TickRepeat(Delay);
        button.interactable = false;
        button.TickRepeat(1f);
        button.interactable = true;
        button.TickRepeat(1f);

        Assert.AreEqual(1, _clicks);
    }

    [Test]
    public void 비활성화되면_누름_상태가_초기화된다()
    {
        var button = NewRepeatButton();

        button.OnPointerDown(NewPointer());
        button.enabled = false;
        button.enabled = true;
        button.TickRepeat(2f);

        Assert.AreEqual(0, _clicks);
    }

    // Reflex 주입 뒤 서비스가 덜 담긴 리졸버로 다시 주입해도 이미 받은 서비스를 잃지 않는다.
    [Test]
    public void 나중_리졸버에_없는_서비스는_이전에_받은_것을_유지한다()
    {
        var sound = Substitute.For<ISoundService>();
        var sfx = SFX.FromTag("Click");
        var button = _go.AddComponent<UIButton>();
        button.ConfigureForTest(sfx, default, useHaptic: false, HapticImpact.Light);

        button.Construct(new ServiceCollectionResolver().Add(sound));
        button.Construct(new ServiceCollectionResolver());
        button.onClick.Invoke();

        sound.Received(1).CreateSound(sfx);
    }
}
