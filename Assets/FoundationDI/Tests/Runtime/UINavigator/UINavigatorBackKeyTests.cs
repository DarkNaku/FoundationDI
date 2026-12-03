using System.Collections;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Reflex.Core;
using DarkNaku.FoundationDI;

public class UINavigatorBackKeyTests
{
    public class PopupV : UIView { }

    [UIPrefab("UI/KeyPopup")]
    public class KeyPopup : UIPopupPresenter<PopupV>
    {
        public bool Shown; public bool Hidden;
        protected internal override void OnAfterShow() => Shown = true;
        protected internal override void OnAfterHide() => Hidden = true;
    }

    private GameObject _popupPrefab;

    [SetUp] public void Setup()
    {
        _popupPrefab = new GameObject("popupPrefab", typeof(RectTransform));
        _popupPrefab.AddComponent<PopupV>();
    }

    [TearDown] public void Teardown() => Object.DestroyImmediate(_popupPrefab);

    private UINavigator NewNavigator(bool handleBackKey)
    {
        var resource = Substitute.For<IResourceService>();
        resource.Load<GameObject>("UI/KeyPopup").Returns(_popupPrefab);
        var settings = ScriptableObject.CreateInstance<UINavigatorSettings>();
        settings.HandleBackKey = handleBackKey;
        return new UINavigator(settings, new UIInstanceFactory(Substitute.For<IServiceResolver>()), resource);
    }

    private static IBackKeySource Key(bool pressed)
    {
        var key = Substitute.For<IBackKeySource>();
        key.WasPressedThisFrame().Returns(pressed);
        return key;
    }

    private static async Awaitable Settle()
    {
        for (int i = 0; i < 5; i++) await Awaitable.NextFrameAsync();
    }

    // 팝업을 띄우고 그 View가 붙은 캔버스 루트를 돌려준다.
    private static async Awaitable<UIRoot> ShowPopup(UINavigator nav, KeyPopup popup)
    {
        await AwaitableTest.WaitUntil(() => popup.Shown);
        await Settle();
        return popup.ViewBase.GetComponentInParent<UIRoot>();
    }

    [UnityTest]
    public IEnumerator 뒤로_키가_눌리면_UIRoot가_내비게이터의_뒤로가기를_부른다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator(handleBackKey: true);
        var popup = nav.Popup<KeyPopup>();
        var root = await ShowPopup(nav, popup);

        root.KeySource = Key(pressed: true);
        root.PollBackKey();

        await AwaitableTest.WaitUntil(() => popup.Hidden);
        Assert.IsTrue(popup.Hidden);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator HandleBackKey가_꺼져_있으면_키를_눌러도_아무것도_하지_않는다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator(handleBackKey: false);
        var popup = nav.Popup<KeyPopup>();
        var root = await ShowPopup(nav, popup);

        root.KeySource = Key(pressed: true);
        root.PollBackKey();
        await Settle();

        Assert.IsFalse(popup.Hidden);

        nav.Dispose();
    });

    [UnityTest]
    public IEnumerator 키가_눌리지_않으면_아무것도_하지_않는다() => AwaitableTest.Run(async () =>
    {
        var nav = NewNavigator(handleBackKey: true);
        var popup = nav.Popup<KeyPopup>();
        var root = await ShowPopup(nav, popup);

        root.KeySource = Key(pressed: false);
        root.PollBackKey();
        await Settle();

        Assert.IsFalse(popup.Hidden);

        nav.Dispose();
    });
}
