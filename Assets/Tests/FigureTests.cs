using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public class FigureTests
    {
        readonly List<GameObject> made = new();

        [TearDown]
        public void Clear()
        {
            foreach (var one in made) UnityEngine.Object.Destroy(one);
            made.Clear();
        }

        Figure Stand(Appearance look, params Style[] worn)
        {
            made.Add(new GameObject("Person"));
            return Figure.Create(made[^1].transform, look, worn.Select(style => new Garment(style, 1)).ToList());
        }

        static Mesh MeshOf(Renderer part) => part is SkinnedMeshRenderer skinned ? skinned.sharedMesh : part.GetComponent<MeshFilter>().sharedMesh;

        static int Corners(LOD level) => level.renderers.Where(part => part.enabled).Sum(part => MeshOf(part).vertexCount);

        // Every style and cut draws, plainer from far off, and people who look alike share their meshes.
        [Test]
        public void AFigureIsDrawnWhateverItWearsAndSharesItsMeshes()
        {
            var styles = (Style[])Enum.GetValues(typeof(Style));
            for (var i = 0; i < Mathf.Max(styles.Length, Looks.Cuts.Length); i++)
            {
                var look = new Appearance { Cut = i % Looks.Cuts.Length };
                var style = styles[i % styles.Length];
                var figure = Stand(look, style);
                var levels = figure.Root.GetComponent<LODGroup>().GetLODs();
                foreach (var part in levels.SelectMany(level => level.renderers).Where(part => part.enabled))
                    Assert.That(part.sharedMaterials.Count(material => material != null), Is.EqualTo(MeshOf(part).subMeshCount), $"{style} {Looks.Cuts[look.Cut]} {part.name}");
                Assert.That(Corners(levels[1]), Is.LessThan(Corners(levels[0]) / 2), $"{style} far");
                Assert.That(Corners(levels[0]), Is.LessThan(5000), $"{style} near");
                var twin = Stand(look, style).Root.GetComponent<LODGroup>().GetLODs();
                // All of them, worn or not: a blink hides the eyes of one twin and not the other.
                Assert.That(twin[0].renderers.Select(MeshOf), Is.EqualTo(levels[0].renderers.Select(MeshOf)));
            }
        }

        [UnityTest]
        public IEnumerator WalkingSwingsEachArmAgainstItsLegAndSittingFoldsTheLegs()
        {
            var figure = Stand(new Appearance(), Looks.Starter(0).Select(garment => garment.Style).ToArray());
            float Bend(string joint) => Mathf.DeltaAngle(0, figure.Root.Find(joint).localEulerAngles.x);
            var (widest, opposed, steps) = (0f, true, figure.Steps);
            var until = Time.time + 1.5f;
            while (Time.time < until)
            {
                yield return null;
                figure.Animate(Pose.Walk, 2);
                var (left, right) = (Bend("Hips/LeftHip"), Bend("Hips/RightHip"));
                widest = Mathf.Max(widest, Mathf.Abs(left - right));
                var arm = Bend("Hips/Torso/LeftShoulder");
                if (Mathf.Abs(arm) > 10) opposed &= arm * (left - right) < 0;
            }
            Assert.That((widest > 30, opposed, figure.Steps > steps + 2), Is.EqualTo((true, true, true)));
            figure.Animate(Pose.Sit, 0);
            Assert.That((Mathf.Round(Bend("Hips/LeftHip")), Mathf.Round(Bend("Hips/LeftHip/LeftKnee"))), Is.EqualTo((-88f, 88f)));
        }
    }
}
