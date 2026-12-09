using System.Collections.Generic;
using DarkNaku.FoundationDI;
using NUnit.Framework;
using UnityEngine;
using Reflex.Core;

public class AnalyticsProviderSettingsReflexTest
{
    private readonly List<Object> _created = new();

    [SetUp]
    public void SetUp() => AnalyticsProviderRegistry.Reset();

    [TearDown]
    public void TearDown()
    {
        AnalyticsProviderRegistry.Reset();

        foreach (var asset in _created) Object.DestroyImmediate(asset);

        _created.Clear();
    }

    private T Create<T>() where T : ScriptableObject
    {
        var asset = ScriptableObject.CreateInstance<T>();
        _created.Add(asset);
        return asset;
    }

    [Test]
    public void 설정에_담긴_provider_설정_목록이_등록_경로를_타고_creator까지_간다()
    {
        var mine = Create<FakeAnalyticsProviderSettings>();
        var settings = Create<AnalyticsServiceSettings>();

        // _providerSettings는 [SerializeField] private이라 인스펙터가 채우는 자리다.
        var serialized = new UnityEditor.SerializedObject(settings);
        var list = serialized.FindProperty("_providerSettings");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = mine;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        FakeAnalyticsProviderSettings seen = null;

        AnalyticsProviderRegistry.Register(AnalyticsProviderType.Debug, ctx =>
        {
            seen = ctx.GetSettings<FakeAnalyticsProviderSettings>();
            return new FakeAnalyticsProvider("Debug");
        });

        var builder = new ContainerBuilder();
        builder.RegisterAnalyticsService(settings);

        using (var container = builder.Build())
        {
            container.Resolve<IAnalyticsService>();
        }

        Assert.AreSame(mine, seen, "설정 목록이 등록 경로에서 끊겼다");
    }
}
