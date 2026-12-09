using DarkNaku.FoundationDI;
using NUnit.Framework;
using Reflex.Core;
using UnityEngine;

public class SoundServiceRegistrationTest
{
    private SoundServiceSettings _settings;

    [SetUp]
    public void SetUp() => _settings = ScriptableObject.CreateInstance<SoundServiceSettings>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_settings);

    [Test]
    public void ISoundService는_싱글턴으로_해석된다()
    {
        var builder = new ContainerBuilder();
        builder.RegisterSoundService(_settings);

        using var container = builder.Build();

        Assert.AreSame(container.Resolve<ISoundService>(), container.Resolve<ISoundService>());
    }

    [Test]
    public void 설정_에셋이_그대로_해석된다()
    {
        var builder = new ContainerBuilder();
        builder.RegisterSoundService(_settings);

        using var container = builder.Build();

        Assert.AreSame(_settings, container.Resolve<SoundServiceSettings>());
    }

    [Test]
    public void 볼륨_저장소는_PlayerPrefs_기본_구현으로_등록된다()
    {
        var builder = new ContainerBuilder();
        builder.RegisterSoundService(_settings);

        using var container = builder.Build();

        Assert.IsInstanceOf<PlayerPrefsVolumeStorage>(container.Resolve<ISoundVolumeStorage>());
    }
}
