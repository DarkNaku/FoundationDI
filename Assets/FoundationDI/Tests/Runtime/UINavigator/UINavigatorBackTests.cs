using System.Collections;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Reflex.Core;
using DarkNaku.FoundationDI;

public class UINavigatorBackTests
{
    public class PageV : UIView { }
    public class PopupV : UIView { }

    // 기본 OnBack(팝업 = 닫기)을 그대로 쓰는 팝업
    [UIPrefab("UI/BackPopup")]
    public class BackPopup : UIPopupPresenter<PopupV>
    {
        public bool Shown; public bool Hidden;
        protected internal override void OnAfterShow() => Shown = true;
        protected internal override void OnAfterHide() => Hidden = true;
    }

    // 닫히지 않고 뒤로 가기를 삼키는 팝업(강제 선택 등)
    [UIPrefab("UI/StubbornPopup")]
    public class StubbornPopup : UIPopupPresenter<PopupV>
    {
        public bool Shown; public bool Hidden; public int BackCalls;
        protected internal override void OnAfterShow() => Shown = true;
        protected internal override void OnAfterHide() => Hidden = true;
        protected internal override bool OnBack() { BackCalls++; return true; }
    }

    // 뒤로 가기를 처리하지 않는 팝업
    [UIPrefab("UI/PassPopup")]
    public class PassPopup : UIPopupPresenter<PopupV>
    {
        public bool Shown;
        protected internal override void OnAfterShow() => Shown = true;
        protected internal override bool OnBack() => false;
    }

    // OnBack 결과를 테스트가 정하는 페이지
    [UIPrefab("UI/BackPage")]
    public class BackPage : UIPagePresenter<PageV>
    {
        public bool Shown; public int BackCalls; public bool Result;
        protected internal override void OnAfterShow() => Shown = true;
        protected internal override bool OnBack() { BackCalls++; return Result; }
    }

    // 기본 OnBack을 쓰는 페이지
    [UIPrefab("UI/DefaultPage")]
    public class DefaultPage : UIPagePresenter<PageV>
    {
        public bool Shown;
        protected internal override void OnAfterShow() => Shown = true;
    }

    // 닫기에 몇 프레임이 걸리는 전환. 전환이 없으면 닫기가 Back() 호출 안에서 동기로 끝나
    // "전환 중"이라는 구간 자체가 생기지 않는다.
    private sealed class SlowTransition : IUITransition
    {
        public async Awaitable ShowAsync(RectTransform target, System.Threading.CancellationToken ct) { await Awaitable.NextFrameAsync(ct); }
        public async Awaitable HideAsync(RectTransform target, System.Threading.CancellationToken ct)
        {
            for (int i = 0; i < 3; i++) await Awaitable.NextFrameAsync(ct);
        }
    }

    private GameObject _pagePrefab;
    private GameObject _popupPrefab;

    [SetUp] public void Setup()
    {
        _pagePrefab = new GameObject("pagePrefab", typeof(RectTransform));
        _pagePrefab.AddComponent<PageV>();
        _popupPrefab = new GameObject("popupPrefab", typeof(RectTransform));
        _popupPrefab.AddComponent<PopupV>();
    }

    [TearDown] public void Teardown()
    {
        Object.DestroyImmediate(_pagePrefab);
        Object.DestroyImmediate(_popupPrefab);
    }

    private UINavigator NewNavigator()
    {
        var resource = Substitute.For<IResourceService>();
        resource.Load<GameObject>("UI/BackPopup").Returns(_popupPrefab);
        resource.Load<GameObject>("UI/StubbornPopup").Returns(_popupPrefab);
        resource.Load<GameObject>("UI/PassPopup").Returns(_popupPrefab);
        resource.Load<GameObject>("UI/BackPage").Returns(_pagePrefab);
        resource.Load<GameObject>("UI/DefaultPage").Returns(_pagePrefab);
        var resolver = Substitute.For<IServiceResolver>();
        var settings = ScriptableObject.CreateInstance<UINavigatorSettings>();
        return new UINavigator(settings, new UIInstanceFactory(resolver), resource);
    }

    // 큐가 비고 입력 차단이 풀리기까지 몇 프레임 더 흘려보낸다.
    private static async Awaitable Settle()
    {
        for (int i = 0; i < 5; i++) await Awaitable.NextFrameAsync();
    }

    [UnityTest]
    public IEnumerator 팝업이_열려_있으면_뒤로가기가_맨_위_팝업만_닫는다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        var lower = nav.Popup<BackPopup>();
        var upper = nav.Popup<BackPopup>();
        await AwaitableTest.WaitUntil(() => lower.Shown && upper.Shown);
        await Settle();

        Assert.IsTrue(nav.Back());

        await AwaitableTest.WaitUntil(() => upper.Hidden);
        await Settle();
        Assert.IsFalse(lower.Hidden, "아래 팝업은 남아 있어야 한다");
        Assert.IsTrue(nav.IsPopupVisible);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 닫히지_않는_팝업이_true를_돌려주면_아무것도_닫히지_않고_이벤트도_없다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var popup = nav.Popup<StubbornPopup>();
        await AwaitableTest.WaitUntil(() => popup.Shown);
        await Settle();

        Assert.IsTrue(nav.Back());
        await Settle();

        Assert.AreEqual(1, popup.BackCalls);
        Assert.IsFalse(popup.Hidden);
        Assert.AreEqual(0, unhandled);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 맨_위_팝업이_false를_돌려주면_페이지에_묻지_않고_BackUnhandled가_난다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var page = nav.Page<BackPage>();
        page.Result = true;
        var popup = nav.Popup<PassPopup>();
        await AwaitableTest.WaitUntil(() => page.Shown && popup.Shown);
        await Settle();

        Assert.IsFalse(nav.Back());

        Assert.AreEqual(0, page.BackCalls, "모달 아래 페이지에는 묻지 않는다");
        Assert.AreEqual(1, unhandled);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 팝업이_없으면_현재_페이지의_OnBack을_부른다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var page = nav.Page<BackPage>();
        page.Result = true;
        await AwaitableTest.WaitUntil(() => page.Shown);
        await Settle();

        Assert.IsTrue(nav.Back());

        Assert.AreEqual(1, page.BackCalls);
        Assert.AreEqual(0, unhandled);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 페이지_기본값은_처리하지_않아_BackUnhandled가_난다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var page = nav.Page<DefaultPage>();
        await AwaitableTest.WaitUntil(() => page.Shown);
        await Settle();

        Assert.IsFalse(nav.Back());
        Assert.AreEqual(1, unhandled);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 아무_화면도_없으면_BackUnhandled가_난다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;

        Assert.IsFalse(nav.Back());
        Assert.AreEqual(1, unhandled);

        nav.Dispose();
        await Awaitable.NextFrameAsync();
    });

    [UnityTest]
    public IEnumerator 전환_중_뒤로가기는_삼키고_이벤트를_내지_않는다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var lower = nav.Popup<BackPopup>();
        var upper = nav.Popup<BackPopup>().WithTransition(new SlowTransition());
        await AwaitableTest.WaitUntil(() => lower.Shown && upper.Shown);
        await Settle();

        Assert.IsTrue(nav.Back());
        await Awaitable.NextFrameAsync();
        Assert.IsTrue(nav.Back(), "전환 중 입력은 소비된 것으로 본다");

        await AwaitableTest.WaitUntil(() => upper.Hidden);
        await Settle();
        Assert.IsFalse(lower.Hidden, "연타로 두 팝업이 닫히면 안 된다");
        Assert.AreEqual(0, unhandled);

        nav.Dispose();
    });

    // 팝업은 요청 다음 프레임에야 스택에 들어간다. 그 사이의 뒤로 가기가 아래 페이지로 떨어져
    // 종료 확인(BackUnhandled)을 띄우면 안 된다.
    [UnityTest]
    public IEnumerator 팝업이_열리는_중의_뒤로가기는_아래로_떨어지지_않는다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        var page = nav.Page<DefaultPage>();
        await AwaitableTest.WaitUntil(() => page.Shown);
        await Settle();

        var popup = nav.Popup<BackPopup>();
        Assert.IsTrue(nav.Back());
        Assert.AreEqual(0, unhandled);

        await AwaitableTest.WaitUntil(() => popup.Shown);
        await Settle();
        Assert.IsFalse(popup.Hidden);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 폐기된_내비게이터의_뒤로가기는_false를_돌려준다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator();
        int unhandled = 0;
        nav.BackUnhandled += () => unhandled++;
        nav.Dispose();

        Assert.IsFalse(nav.Back());
        Assert.AreEqual(0, unhandled);
        await Awaitable.NextFrameAsync();
    });
}
