using System.Collections.Generic;
using DarkNaku.FoundationDI.Editor;
using NUnit.Framework;

public class SdkDefineSynchronizerTest
{
    private const string Firebase = "FOUNDATIONDI_FIREBASE";
    private const string UnityIAP = "FOUNDATIONDI_UNITYIAP";
    private const string AppLovin = "FOUNDATIONDI_APPLOVIN";
    private const string LevelPlay = "FOUNDATIONDI_LEVELPLAY";
    private const string Adjust = "FOUNDATIONDI_ADJUST";
    private const string IosSupport = "FOUNDATIONDI_IOSSUPPORT";
    private const string MobileNotifications = "FOUNDATIONDI_MOBILENOTIFICATIONS";
    private const string OneStore = "FOUNDATIONDI_ONESTORE";
    private const string Reflex = "FOUNDATIONDI_REFLEX";

    private static Dictionary<string, bool> Present(bool firebase = false, bool unityIAP = false,
                                                    bool appLovin = false) =>
        new() { { Firebase, firebase }, { UnityIAP, unityIAP }, { AppLovin, appLovin } };

    [Test]
    public void SDK가_있으면_없던_심볼을_추가한다()
    {
        var result = SdkDefineSynchronizer.Resolve("", Present(firebase: true));

        Assert.AreEqual(Firebase, result);
    }

    [Test]
    public void SDK가_없으면_있던_심볼을_제거한다()
    {
        var result = SdkDefineSynchronizer.Resolve($"{Firebase};{UnityIAP}", Present(unityIAP: true));

        Assert.AreEqual(UnityIAP, result);
    }

    [Test]
    public void 관리_대상이_아닌_심볼은_건드리지_않는다()
    {
        var current = $"LEVELPLAY_DEPENDENCIES_INSTALLED;{Firebase};MY_GAME_CHEATS";

        var result = SdkDefineSynchronizer.Resolve(current, Present(firebase: true));

        Assert.AreEqual(current, result);
    }

    [Test]
    public void 관리_대상이_아닌_심볼은_제거_후에도_순서를_유지한다()
    {
        var current = $"LEVELPLAY_DEPENDENCIES_INSTALLED;{Firebase};MY_GAME_CHEATS";

        var result = SdkDefineSynchronizer.Resolve(current, Present());

        Assert.AreEqual("LEVELPLAY_DEPENDENCIES_INSTALLED;MY_GAME_CHEATS", result);
    }

    [Test]
    public void 변화가_없으면_입력과_같은_문자열을_돌려준다()
    {
        var current = $"{Firebase};{UnityIAP}";

        var result = SdkDefineSynchronizer.Resolve(current, Present(firebase: true, unityIAP: true));

        Assert.AreEqual(current, result, "변화가 없는데 문자열이 바뀌면 매번 재컴파일이 걸린다");
    }

    [Test]
    public void 추가되는_심볼은_뒤에_붙고_기존_순서는_유지된다()
    {
        var result = SdkDefineSynchronizer.Resolve($"MY_GAME_CHEATS;{Firebase}",
                                                   Present(firebase: true, unityIAP: true));

        Assert.AreEqual($"MY_GAME_CHEATS;{Firebase};{UnityIAP}", result);
    }

    [Test]
    public void 여러_SDK가_동시에_추가되면_표_순서대로_붙는다()
    {
        var result = SdkDefineSynchronizer.Resolve("", Present(firebase: true, unityIAP: true, appLovin: true));

        Assert.AreEqual($"{Firebase};{UnityIAP};{AppLovin}", result);
    }

    [Test]
    public void 공백과_빈_항목과_중복을_정리한다()
    {
        var result = SdkDefineSynchronizer.Resolve($"  MY_GAME_CHEATS ;; {Firebase} ;MY_GAME_CHEATS;",
                                                   Present(firebase: true));

        Assert.AreEqual($"MY_GAME_CHEATS;{Firebase}", result);
    }

    [Test]
    public void null_입력은_빈_심볼로_취급한다()
    {
        Assert.AreEqual(Firebase, SdkDefineSynchronizer.Resolve(null, Present(firebase: true)));
        Assert.AreEqual(string.Empty, SdkDefineSynchronizer.Resolve(null, Present()));
    }

    [Test]
    public void 관리_대상이_비면_아무것도_바꾸지_않는다()
    {
        var current = $"{Firebase};MY_GAME_CHEATS";

        var result = SdkDefineSynchronizer.Resolve(current, new Dictionary<string, bool>());

        Assert.AreEqual(current, result);
    }

    [Test]
    public void 관리_대상_표에_AdMob은_없다()
    {
        // 어댑터 어셈블리가 없는 심볼을 켜면 AdProviderFactory가 "creator 없음" 에러를 낸다.
        // LevelPlay는 FoundationDI.LevelPlay 어셈블리가 생겼으므로 표에 들어와 있다.
        foreach (var entry in SdkDefineTable.Entries)
        {
            Assert.AreNotEqual("FOUNDATIONDI_ADMOB", entry.Symbol);
        }
    }

    [Test]
    public void 관리_대상_표가_게이트되는_모든_어셈블리를_덮는다()
    {
        var symbols = new List<string>();
        foreach (var entry in SdkDefineTable.Entries)
        {
            Assert.IsNotEmpty(entry.AssemblyName, $"{entry.Symbol}에 마커 어셈블리가 없다");
            Assert.IsNotEmpty(entry.DisplayName, $"{entry.Symbol}에 표시 이름이 없다");
            symbols.Add(entry.Symbol);
        }

        CollectionAssert.AreEquivalent(new[] { Reflex, Firebase, UnityIAP, AppLovin, LevelPlay, Adjust, IosSupport, MobileNotifications, OneStore },
                                        symbols);
    }

    [Test]
    public void LevelPlay_심볼은_Unity_LevelPlay_어셈블리로_판정한다()
    {
        // 어댑터 asmdef가 참조하는 어셈블리 이름과 같아야 한다
        // (com.unity.services.levelplay의 Runtime/Unity.LevelPlay.asmdef).
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "Unity.LevelPlay" });

        Assert.IsTrue(present[LevelPlay]);
        Assert.IsFalse(present[AppLovin]);
    }

    [Test]
    public void Adjust_심볼은_AdjustSdk_Scripts_어셈블리로_판정한다()
    {
        // 어댑터 asmdef가 참조하는 어셈블리 이름과 같아야 한다
        // (com.adjust.sdk의 Scripts/AdjustSdk.Scripts.asmdef).
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "AdjustSdk.Scripts" });

        Assert.IsTrue(present[Adjust]);
        Assert.IsFalse(present[Firebase]);
    }

    [Test]
    public void iOS_Support_심볼은_Unity_Advertisement_IosSupport_어셈블리로_판정한다()
    {
        // 어댑터 asmdef가 참조하는 어셈블리 이름과 같아야 한다
        // (com.unity.ads.ios-support의 Runtime/Unity.Advertisement.IosSupport.asmdef).
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "Unity.Advertisement.IosSupport" });

        Assert.IsTrue(present[IosSupport]);
        Assert.IsFalse(present[AppLovin]);
    }

    [Test]
    public void OneStore_심볼은_게임이_만든_OneStoreCorpPlugins_어셈블리로_판정한다()
    {
        // 원스토어 플러그인에는 asmdef가 없다 — Create OneStore Assembly Definition 메뉴가 만드는 이름이다.
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "OneStoreCorpPlugins" });

        Assert.IsTrue(present[OneStore]);
        Assert.IsFalse(present[UnityIAP]);
    }

    [Test]
    public void 어셈블리가_있으면_present이고_없으면_아니다()
    {
        var available = new[] { "Unity.Purchasing", "UnityEngine.UI" };

        var present = SdkDefineSynchronizer.DetectPresent(available);

        Assert.IsTrue(present[UnityIAP]);
        Assert.IsFalse(present[Firebase]);
        Assert.IsFalse(present[AppLovin]);
        Assert.IsFalse(present[LevelPlay]);
        Assert.IsFalse(present[Adjust]);
    }

    [Test]
    public void 확장자와_대소문자를_무시하고_맞춘다()
    {
        // GetPrecompiledAssemblyNames는 "Firebase.Analytics.dll"처럼 확장자를 달고 온다.
        var available = new[] { "firebase.analytics.DLL", "MAXSDK.SCRIPTS" };

        var present = SdkDefineSynchronizer.DetectPresent(available);

        Assert.IsTrue(present[Firebase]);
        Assert.IsTrue(present[AppLovin]);
        Assert.IsFalse(present[UnityIAP]);
    }

    [Test]
    public void 목록이_비면_모두_없음으로_본다()
    {
        var present = SdkDefineSynchronizer.DetectPresent(new string[0]);

        foreach (var entry in SdkDefineTable.Entries)
        {
            if (!entry.ManagesSymbol) continue;

            Assert.IsFalse(present[entry.Symbol], entry.Symbol);
        }
    }

    [Test]
    public void 감지_결과는_관리하는_모든_심볼을_키로_갖는다()
    {
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "Unity.Purchasing" });

        foreach (var entry in SdkDefineTable.Entries)
        {
            Assert.AreEqual(entry.ManagesSymbol, present.ContainsKey(entry.Symbol), entry.Symbol);
        }
    }

    [Test]
    public void 삭제된_SDK가_Resolve까지_이어져_심볼을_떨어뜨린다()
    {
        // 회귀 방지: Firebase DLL을 지웠는데 심볼이 남아 컴파일이 깨지던 상황.
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "Unity.Purchasing" });

        var result = SdkDefineSynchronizer.Resolve($"{Firebase};{UnityIAP}", present);

        Assert.AreEqual(UnityIAP, result);
    }

    // Reflex는 패키지 코어(씬 컴포넌트의 [Inject])까지 심볼에 걸린다. 전역 심볼을 자동으로 켜 두면
    // Reflex를 지울 때 코어와 이 동기화기까지 컴파일이 깨져 심볼을 영영 못 지운다. 그래서 versionDefines에만 맡긴다.
    [Test]
    public void Reflex는_어셈블리가_있어도_전역_심볼로_관리하지_않는다()
    {
        var present = SdkDefineSynchronizer.DetectPresent(new[] { "Reflex" });

        Assert.IsFalse(present.ContainsKey(Reflex));
    }

    [Test]
    public void 관리하지_않는_심볼은_사용자가_넣은_그대로_둔다()
    {
        var present = SdkDefineSynchronizer.DetectPresent(new string[0]);

        Assert.AreEqual(Reflex, SdkDefineSynchronizer.Resolve(Reflex, present));
    }
}
