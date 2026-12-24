using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The shared shapes and surfaces of the 04A kit are made again after Unity has thrown the old ones away.</summary>
    [Category("NeedsEngine")]
    public sealed class SharedShapeTests
    {
        [TearDown]
        public void Clean() { VisualRebirth04AAssets.ResetStatics(); }

        [Test]
        public void ALostShapeIsMadeAgain()
        {
            Object.DestroyImmediate(VisualRebirth04AAssets.Mesh("arcade", false));
            Mesh again = VisualRebirth04AAssets.Mesh("arcade", false);
            Assert.That(again != null, Is.True);
            Assert.That(VisualRebirth04AAssets.Mesh("arcade", false), Is.SameAs(again));
        }

        [Test]
        public void ALostSurfaceIsMadeAgain()
        {
            Object.DestroyImmediate(VisualRebirth04AAssets.Material(0, "stone"));
            Material again = VisualRebirth04AAssets.Material(0, "stone");
            Assert.That(again != null, Is.True);
            Assert.That(VisualRebirth04AAssets.Material(0, "stone"), Is.SameAs(again));
        }
    }
}
