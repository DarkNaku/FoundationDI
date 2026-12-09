using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DarkNaku.FoundationDI;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// DI 없이 서비스를 손으로 조립하는 공개 생성 메서드(Create)를 검증한다.
// 디스패처를 넘기지 않으면 공유 디스패처가 러너를 만들어 EditMode에서 던지므로 늘 대역을 넘긴다.
public class ServiceFactoryTest
{
    private readonly List<Object> _assets = new();

    [SetUp]
    public void SetUp()
    {
        LocalNotifierRegistry.Reset();
        AnalyticsProviderRegistry.Reset();
        AnalyticsProviderRegistry.Register(AnalyticsProviderType.Debug, _ => new FakeAnalyticsProvider("Debug"));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var asset in _assets) Object.DestroyImmediate(asset);
        _assets.Clear();
        LocalNotifierRegistry.Reset();
        AnalyticsProviderRegistry.Reset();
        TrackingAuthorizationRegistry.Reset();
    }

    private T Settings<T>() where T : ScriptableObject
    {
        var settings = ScriptableObject.CreateInstance<T>();
        _assets.Add(settings);
        return settings;
    }

    private static void ExpectError(string text) => LogAssert.Expect(LogType.Error, new Regex(text));

    private static void ExpectWarning(string text) => LogAssert.Expect(LogType.Warning, new Regex(text));

    [Test]
    public void 광고_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("AdServiceSettings");

        Assert.IsNull(AdService.Create(null, dispatcher: new FakeAdDispatcher()));
    }

    [Test]
    public void 분석_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("AnalyticsServiceSettings");

        Assert.IsNull(AnalyticsService.Create(null));
    }

    [Test]
    public void 동의_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("ConsentServiceSettings");

        Assert.IsNull(ConsentService.Create(null, dispatcher: new FakeAdDispatcher()));
    }

    [Test]
    public void 알림_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("LocalNotificationServiceSettings");

        Assert.IsNull(LocalNotificationService.Create(null));
    }

    [Test]
    public void 리뷰_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("ReviewServiceSettings");

        Assert.IsNull(ReviewService.Create(null));
    }

    [Test]
    public void 업데이트_설정이_null이면_에러를_남기고_null을_돌려준다()
    {
        ExpectError("AppUpdateServiceSettings");

        Assert.IsNull(AppUpdateService.Create(null));
    }

    [Test]
    public void 동의_서비스를_넘기지_않으면_경고하고_ATT만_묻는_동의로_만든다()
    {
        ExpectWarning("IConsentService가 등록되지 않았다");

        Assert.IsNotNull(AdService.Create(Settings<AdServiceSettings>(), dispatcher: new FakeAdDispatcher()));
    }

    [Test]
    public void 상태_보고를_켰는데_분석_서비스가_없으면_경고한다()
    {
        var settings = Settings<AdServiceSettings>();
        settings.ReportStateToAnalytics = true;
        ExpectWarning("IAnalyticsService가 등록되지 않았다");

        AdService.Create(settings, Substitute.For<IConsentService>(), dispatcher: new FakeAdDispatcher());
    }

    [Test]
    public void 상태_보고를_켜고_분석_서비스를_넘기면_ad_state를_남긴다()
    {
        var settings = Settings<AdServiceSettings>();
        settings.ReportStateToAnalytics = true;
        var analytics = Substitute.For<IAnalyticsService>();

        AdService.Create(settings, Substitute.For<IConsentService>(), analytics, new FakeAdDispatcher());

        analytics.Received(1).SetUserProperty("ad_state", "pending");
    }

    [Test]
    public void 분석_서비스는_동의를_기다리는데_동의_서비스가_없으면_경고한다()
    {
        ExpectWarning("IConsentService가 등록되지 않았다");

        Assert.IsNotNull(AnalyticsService.Create(Settings<AnalyticsServiceSettings>()));
    }

    [Test]
    public void 분석_서비스가_동의를_기다리지_않으면_경고하지_않는다()
    {
        var settings = Settings<AnalyticsServiceSettings>();
        var serialized = new SerializedObject(settings);
        serialized.FindProperty("_waitForConsent").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Assert.IsNotNull(AnalyticsService.Create(settings));
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 분석_provider_초기화기를_따로_만들_수_있다()
    {
        Assert.IsNotNull(AnalyticsService.CreateProviderInitializer(Settings<AnalyticsServiceSettings>()));
    }

    [UnityTest]
    [Timeout(5000)]
    public IEnumerator 동의_서비스는_넘긴_약관_창과_선행_작업을_쓴다() => AwaitableTest.Run(async () =>
    {
        var log = new List<string>();
        var prompt = new FakePolicyPrompt(log);
        var prerequisite = new FakeConsentPrerequisite(log);
        var consent = ConsentService.Create(Settings<ConsentServiceSettings>(), new[] { prerequisite }, prompt,
                                            new FakeAdDispatcher(), new FakePolicyStorage { Version = 0 });

        var requesting = consent.RequestAsync();
        prompt.Accept();
        await requesting;

        CollectionAssert.AreEqual(new[] { "policy", "prereq" }, log);
    });

    [Test]
    public void 알림_서비스는_넘긴_planner로_예약한다()
    {
        var scheduled = new List<LocalNotification>();
        LocalNotifierRegistry.Register(_ => new RecordingNotifier(scheduled));
        var service = LocalNotificationService.Create(Settings<LocalNotificationServiceSettings>(),
                                                      new ILocalNotificationPlanner[] { new Planner() },
                                                      new EnabledStorage());

        service.Reschedule();

        Assert.AreEqual(1, scheduled.Count);
        Assert.AreEqual("planned", scheduled[0].Title);
    }

    [Test]
    public void 리뷰_서비스는_만들_때_디스패처를_해석하지_않는다()
    {
        var resolved = 0;

        Assert.IsNotNull(ReviewService.Create(Settings<ReviewServiceSettings>(), () =>
        {
            resolved++;
            return new FakeAdDispatcher();
        }));
        Assert.AreEqual(0, resolved);
    }

    [Test]
    public void 업데이트_서비스는_만들_때_디스패처를_해석하지_않는다()
    {
        var resolved = 0;

        Assert.IsNotNull(AppUpdateService.Create(Settings<AppUpdateServiceSettings>(), () =>
        {
            resolved++;
            return new FakeAdDispatcher();
        }));
        Assert.AreEqual(0, resolved);
    }

    [TestCase(ResourceBackend.Resources)]
    [TestCase(ResourceBackend.Addressables)]
    public void 리소스_서비스를_백엔드별로_만든다(ResourceBackend backend)
    {
        Assert.IsNotNull(ResourceService.Create(backend));
    }

    private class Planner : ILocalNotificationPlanner
    {
        public IEnumerable<LocalNotification> Plan(DateTime now)
        {
            yield return new LocalNotification(now.AddDays(1), "planned", "body");
        }
    }

    private class EnabledStorage : ILocalNotificationStorage
    {
        public bool IsEnabled { get; set; } = true;
        public bool HasAskedPermission { get; set; }
        public bool TryMarkOpened(string data) => true;
    }

    private class RecordingNotifier : ILocalNotifier
    {
        private readonly List<LocalNotification> _scheduled;

        public RecordingNotifier(List<LocalNotification> scheduled) => _scheduled = scheduled;

        public bool HasPermission => true;

        public Awaitable<bool> RequestPermissionAsync()
        {
            var source = new AwaitableCompletionSource<bool>();
            source.SetResult(true);
            return source.Awaitable;
        }

        public void CancelAll() => _scheduled.Clear();

        public void Schedule(LocalNotification notification) => _scheduled.Add(notification);

        public Awaitable<string> GetLastOpenedDataAsync()
        {
            var source = new AwaitableCompletionSource<string>();
            source.SetResult(null);
            return source.Awaitable;
        }
    }
}
