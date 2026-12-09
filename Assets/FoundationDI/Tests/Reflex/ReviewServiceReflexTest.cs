using DarkNaku.FoundationDI;
using NUnit.Framework;
using UnityEngine;
using Reflex.Core;

public class ReviewServiceReflexTest
{
    [Test]
    public void 등록하면_IReviewService가_해석된다()
    {
        var settings = ScriptableObject.CreateInstance<ReviewServiceSettings>();
        var builder = new ContainerBuilder();
        builder.RegisterReviewService(settings);

        using var container = builder.Build();

        Assert.IsInstanceOf<ReviewService>(container.Resolve<IReviewService>());

        UnityEngine.Object.DestroyImmediate(settings);
    }
}
