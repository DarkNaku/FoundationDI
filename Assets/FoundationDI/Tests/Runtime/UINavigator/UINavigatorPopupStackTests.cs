using System.Collections;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Reflex.Core;
using DarkNaku.FoundationDI;

// 팝업 재사용(Popup<T>(reuse: true)), 열린 팝업 스택(Popups), 스택 변경 알림(PopupsChanged).
public class UINavigatorPopupStackTests
{
    public class AV : UIView { }
    [UIPrefab("UI/StackA")]
    public class AP : UIPopupPresenter<AV> { public bool Shown; public int ShowCount; protected internal override void OnAfterShow() { Shown = true; ShowCount++; } }

    public class BV : UIView { }
    [UIPrefab("UI/StackB")]
    public class BP : UIPopupPresenter<BV> { public bool Shown; protected internal override void OnAfterShow() => Shown = true; }

    public class CV : UIView { public static int Awakes; private void Awake() => Awakes++; }
    [UIPrefab("UI/StackC")]
    public class CP : UIPopupPresenter<CV> { public bool Shown; protected internal override void OnAfterShow() => Shown = true; }

    // 숨김이 몇 프레임 걸리는 전환. 취소되면 UITransitionBehaviour처럼 예외 없이 끝난다.
    private sealed class SlowHide : IUITransition
    {
        public Awaitable ShowAsync(RectTransform target, System.Threading.CancellationToken ct) => UIAwaitable.Completed();
        public async Awaitable HideAsync(RectTransform target, System.Threading.CancellationToken ct)
        {
            for (int i = 0; i < 5; i++)
            {
                if (ct.IsCancellationRequested) return;
                await Awaitable.NextFrameAsync();
            }
        }
    }

    private GameObject _aPrefab;
    private GameObject _cPrefab;
    private GameObject _bPrefab;
    private UINavigator _manager;

    [SetUp] public void Setup()
    {
        _aPrefab = new GameObject("aPrefab", typeof(RectTransform));
        _aPrefab.AddComponent<AV>();
        _bPrefab = new GameObject("bPrefab", typeof(RectTransform));
        _bPrefab.AddComponent<BV>();
        _cPrefab = new GameObject("cPrefab", typeof(RectTransform));
        _cPrefab.AddComponent<CV>();
        CV.Awakes = 0;

        var resource = Substitute.For<IResourceService>();
        resource.Load<GameObject>("UI/StackA").Returns(_aPrefab);
        resource.Load<GameObject>("UI/StackB").Returns(_bPrefab);
        resource.Load<GameObject>("UI/StackC").Returns(_cPrefab);
        var resolver = Substitute.For<IServiceResolver>();
        var settings = ScriptableObject.CreateInstance<UINavigatorSettings>();
        _manager = new UINavigator(settings, new UIInstanceFactory(resolver), resource);
    }

    [TearDown] public void Teardown()
    {
        _manager.Dispose();
        Object.DestroyImmediate(_aPrefab);
        Object.DestroyImmediate(_bPrefab);
        Object.DestroyImmediate(_cPrefab);
    }

    [UnityTest]
    public IEnumerator 재사용으로_열면_이미_열린_같은_타입_팝업을_돌려준다() => AwaitableTest.Run(async () =>
    {
        var first = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => first.Shown);

        var second = _manager.Popup<AP>(reuse: true);

        Assert.AreSame(first, second, "열린 팝업을 그대로 돌려준다");
        Assert.AreEqual(1, _manager.Popups.Count, "새 팝업을 만들지 않는다");
    });

    [UnityTest]
    public IEnumerator 재사용으로_열면_표시_대기중인_같은_타입_팝업을_돌려준다() => AwaitableTest.Run(async () =>
    {
        var first = _manager.Popup<AP>();
        var second = _manager.Popup<AP>(reuse: true); // 같은 프레임 — 아직 큐 안에서 표시 전

        Assert.AreSame(first, second, "대기중인 팝업을 돌려준다");
        await AwaitableTest.WaitUntil(() => first.Shown);
        for (int i = 0; i < 3; i++) await AwaitableTest.NextFrame();
        Assert.AreEqual(1, _manager.Popups.Count, "두 번째 팝업이 생기지 않는다");
    });

    [UnityTest]
    public IEnumerator 재사용으로_열면_아래에_있던_팝업이_맨_위로_오고_입력도_옮겨간다() => AwaitableTest.Run(async () =>
    {
        var a = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => a.Shown);
        var b = _manager.Popup<BP>();
        await AwaitableTest.WaitUntil(() => b.Shown);

        var again = _manager.Popup<AP>(reuse: true);
        await AwaitableTest.WaitUntil(() => _manager.Popups[^1] == a);

        Assert.AreSame(a, again);
        Assert.AreSame(b, _manager.Popups[0]);
        Assert.IsTrue(a.ViewBase.InputEnabled, "맨 위가 된 팝업 입력 활성");
        Assert.IsFalse(b.ViewBase.InputEnabled, "아래로 내려간 팝업 입력 차단");
        Assert.AreEqual(a.ViewBase.transform.parent.childCount - 1, a.ViewBase.transform.GetSiblingIndex(), "그려지는 순서도 맨 위");
        Assert.AreEqual(1, a.ShowCount, "다시 표시하지 않는다");
    });

    [UnityTest]
    public IEnumerator 재사용이어도_열린_팝업이_없으면_새로_연다() => AwaitableTest.Run(async () =>
    {
        var a = _manager.Popup<AP>(reuse: true);
        await AwaitableTest.WaitUntil(() => a.Shown);

        Assert.AreEqual(1, _manager.Popups.Count);
        Assert.AreSame(a, _manager.Popups[0]);
    });

    [UnityTest]
    public IEnumerator 닫기를_요청한_팝업은_재사용하지_않고_새로_연다() => AwaitableTest.Run(async () =>
    {
        var first = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => first.Shown);

        first.Hide();
        var second = _manager.Popup<AP>(reuse: true);
        await AwaitableTest.WaitUntil(() => second.Shown);

        Assert.AreNotSame(first, second);
        Assert.AreEqual(1, _manager.Popups.Count);
        Assert.AreSame(second, _manager.Popups[0]);
    });

    [UnityTest]
    public IEnumerator 기본_Popup은_지금처럼_같은_타입도_새로_연다() => AwaitableTest.Run(async () =>
    {
        var first = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => first.Shown);
        var second = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => second.Shown);

        Assert.AreNotSame(first, second);
        Assert.AreEqual(2, _manager.Popups.Count);
    });

    [UnityTest]
    public IEnumerator Popups는_아래부터_위_순서다() => AwaitableTest.Run(async () =>
    {
        Assert.AreEqual(0, _manager.Popups.Count);

        var a = _manager.Popup<AP>();
        var b = _manager.Popup<BP>();
        await AwaitableTest.WaitUntil(() => a.Shown && b.Shown);

        Assert.AreEqual(2, _manager.Popups.Count);
        Assert.AreSame(a, _manager.Popups[0]);
        Assert.AreSame(b, _manager.Popups[1]);
    });

    [UnityTest]
    public IEnumerator 팝업이_쌓이고_빠지고_순서가_바뀔_때마다_PopupsChanged가_온다() => AwaitableTest.Run(async () =>
    {
        int changes = 0;
        _manager.PopupsChanged += () => changes++;

        var a = _manager.Popup<AP>();
        await AwaitableTest.WaitUntil(() => changes == 1);
        Assert.AreSame(a, _manager.Popups[^1], "알림 시점에 스택이 이미 반영돼 있다");

        var b = _manager.Popup<BP>();
        await AwaitableTest.WaitUntil(() => changes == 2);

        _manager.Popup<AP>(reuse: true);
        await AwaitableTest.WaitUntil(() => changes == 3);
        Assert.AreSame(a, _manager.Popups[^1]);

        _manager.Popup<AP>(reuse: true); // 이미 맨 위 — 순서가 그대로면 알리지 않는다
        for (int i = 0; i < 3; i++) await AwaitableTest.NextFrame();
        Assert.AreEqual(3, changes);

        a.Hide();
        await AwaitableTest.WaitUntil(() => changes == 4);
        Assert.AreEqual(1, _manager.Popups.Count);
        Assert.AreSame(b, _manager.Popups[0]);
    });

    [UnityTest]
    public IEnumerator 닫히는_중인_팝업은_재사용하지_않고_새로_연다() => AwaitableTest.Run(async () =>
    {
        bool hiding = false;
        var first = _manager.Popup<AP>().WithTransition(new SlowHide()).OnBeforeHide(_ => hiding = true);
        await AwaitableTest.WaitUntil(() => first.Shown);

        first.Hide();
        await AwaitableTest.WaitUntil(() => hiding); // 닫기 애니메이션이 도는 중
        var second = _manager.Popup<AP>(reuse: true);

        Assert.AreNotSame(first, second, "닫히는 팝업을 돌려주지 않는다");
        await AwaitableTest.WaitUntil(() => second.Shown);
        Assert.AreEqual(1, _manager.Popups.Count);
        Assert.AreSame(second, _manager.Popups[0]);
    });

    [UnityTest]
    public IEnumerator 닫히는_중에_해제돼도_예외가_나지_않는다() => AwaitableTest.Run(async () =>
    {
        bool hiding = false;
        var popup = _manager.Popup<AP>().WithTransition(new SlowHide()).OnBeforeHide(_ => hiding = true);
        await AwaitableTest.WaitUntil(() => popup.Shown);

        popup.Hide();
        await AwaitableTest.WaitUntil(() => hiding);
        _manager.Dispose();
        // 처리되지 않은 예외 로그가 남으면 테스트 프레임워크가 실패로 본다.
        for (int i = 0; i < 8; i++) await AwaitableTest.NextFrame();
    });

    [UnityTest]
    public IEnumerator 미리_만들어_둔_팝업은_처음_열_때_인스턴스를_새로_만들지_않는다() => AwaitableTest.Run(async () =>
    {
        _manager.Prewarm<CP>();
        Assert.AreEqual(1, CV.Awakes, "미리 만들 때 인스턴스 하나가 생긴다");

        var popup = _manager.Popup<CP>();
        await AwaitableTest.WaitUntil(() => popup.Shown);

        Assert.AreEqual(1, CV.Awakes, "열 때 새로 만들지 않는다");
    });

    [UnityTest]
    public IEnumerator 미리_만들어_둔_뷰는_보이지_않는다() => AwaitableTest.Run(async () =>
    {
        _manager.Prewarm<CP>(2);
        await AwaitableTest.NextFrame();

        Assert.AreEqual(2, CV.Awakes);
        Assert.AreEqual(0, _manager.Popups.Count);
        foreach (var v in Object.FindObjectsByType<CV>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (v.gameObject != _cPrefab) Assert.IsFalse(v.gameObject.activeSelf, "풀에서 비활성으로 대기한다");
        }
    });
}
