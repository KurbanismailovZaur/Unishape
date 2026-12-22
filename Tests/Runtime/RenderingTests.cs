using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Unishape.PlayTests
{
    /// <summary>Тестовая сцена создаётся в памяти. Для URP установите renderer feature перед запуском.</summary>
    public sealed class RenderingTests
    {
        private GameObject _root;
        private Camera _camera;
        private RenderTexture _target;
        private Texture2D _image;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Unishape test camera");
            _camera = _root.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.transform.position = new Vector3(3, 0, -10);
            _camera.orthographic = true;
            _camera.orthographicSize = 2;
            _camera.allowMSAA = false;
            _camera.cullingMask = 1 << 29;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _target = RenderTexture.GetTemporary(512, 256, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = _target;
            _image = new Texture2D(512, 256, TextureFormat.RGB24, false);
        }

        [TearDown]
        public void TearDown()
        {
            _camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(_target);
            Object.Destroy(_image);
            Object.Destroy(_root);
        }

        private void Capture()
        {
            RenderTexture previous = RenderTexture.active;
            try
            {
                _camera.Render();
                RenderTexture.active = _target;
                _image.ReadPixels(new Rect(0, 0, 512, 256), 0, 0);
                _image.Apply();
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private Color Read(float x, float y) =>
            _image.GetPixel(Mathf.RoundToInt((x + 1) * 64), Mathf.RoundToInt((y + 2) * 64));

        private T Shape<T>(Vector3 position) where T : Component
        {
            var obj = new GameObject(typeof(T).Name) { layer = 29 };
            obj.transform.SetParent(_root.transform, false);
            obj.transform.position = position;
            return obj.AddComponent<T>();
        }

        [UnityTest]
        public IEnumerator SolidScaleAndColorSurviveInstancingAndRotation()
        {
            var sphere = Shape<SolidShape>(new Vector3(0, 0));
            sphere.Kind = Solid.Sphere;
            sphere.Size = new Vector3(1, 2, 1);
            sphere.Color = Color.red;
            sphere.Lighting = 0;
            yield return null;
            using (Draw.Command(_camera))
            {
                var size = new Vector3(2, 0.6f, 1);
                Draw.Shape3D(Solid.Sphere, new Vector3(3, 0), Quaternion.identity, size, Color.green, 24, 0);
                Draw.Shape3D(Solid.Sphere, new Vector3(6, 0), Quaternion.Euler(0, 0, 90), size, Color.blue);
            }
            Capture();
            Assert.Greater(Read(0, 0.7f).r, 0.4f);
            Assert.Less(Read(0.7f, 0).r, 0.25f);
            Assert.Greater(Read(3.7f, 0).g, 0.4f);
            Assert.Less(Read(3, 0.7f).g, 0.25f);
            Assert.Greater(Read(6, 0.7f).b, 0.4f);
            Assert.Less(Read(6.7f, 0).b, 0.25f);
        }

        [UnityTest]
        public IEnumerator CommandsAppearOnceAndHaveCorrectDepthOrder()
        {
            yield return null;
            using (Draw.Command(_camera, DrawStage.BeforeTransparents))
                Draw.Disc(new Vector3(3, 0), 1.5f, Color.red);
            using (Draw.Command(_camera))
                Draw.Disc(new Vector3(3, 0), 0.6f, Color.green);
            Capture();
            Color center = Read(3, 0), rim = Read(4, 0);
            Assert.Greater(center.g, center.r + 0.15f);
            Assert.Greater(rim.r, rim.g + 0.15f);
            Assert.IsFalse(FrameQueue.Pending(_camera, DrawStage.AfterTransparents));
            Capture();
            Assert.Less(Read(3, 0).g, center.g - 0.15f);
        }

        [UnityTest]
        public IEnumerator MeshRendererUsesPerInstanceProperties()
        {
            var left = Shape<Rectangle>(new Vector3(1, 0));
            left.Color = Color.red;
            left.Size = new Vector2(2, 1);
            var right = Shape<Disc>(new Vector3(5, 0));
            right.Radius = 0.8f;
            right.Color = Color.blue;
            yield return null;
            Capture();
            Assert.Greater(Read(1.7f, 0).r, Read(1.7f, 0).b + 0.15f);
            Assert.Greater(Read(5, 0).b, Read(5, 0).r + 0.15f);
            right.enabled = false;
            left.Color = Color.green;
            Capture();
            Assert.Greater(Read(1, 0).g, Read(1, 0).r + 0.15f);
            Assert.Less(Read(5, 0).b, 0.35f);
        }

        [UnityTest]
        public IEnumerator RingHasHoleAndHeartHasNoInteriorSeam()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.Heart(new Vector3(1, 0), Vector2.one * 2.4f, Color.white);
                Draw.Ring(new Vector3(5, 0), 1, 0.25f, Color.white);
            }
            Capture();
            float solid = Read(1, 0).r;
            Assert.Greater(solid, 0.45f);
            for (int i = 0; i < 32; i++)
            {
                float x = 0.035f + i * 0.012f;
                float y = (0.828427f - x - 0.09375f) / 0.90625f;
                Assert.Greater(Read(1 + x * 1.2f, y * 1.2f).r, solid * 0.93f);
            }
            Assert.Greater(Read(6, 0).r - Read(5, 0).r, 0.3f);
        }

        [UnityTest]
        public IEnumerator ReusablePathsSurviveDeferredRendering()
        {
            yield return null;
            using (Draw.Command(_camera))
            using (var polygon = new PolygonPath())
            using (var line = new PolylinePath())
            {
                polygon.AddPoints(new[] { new Vector3(0, -1), new Vector3(2, -1), new Vector3(1, 1) });
                Draw.Polygon(polygon, Color.green);
                line.AddPoints(new[] { new Vector3(4, 0), new Vector3(5, 0), new Vector3(6, 1) });
                Draw.PolylineGeometry = PolylineGeometry.Flat2D;
                Draw.Polyline(line, false, 0.2f, Color.red);
            }
            Capture();
            Assert.Greater(Read(1, 0).g, Read(1, 0).r + 0.15f);
            Assert.Greater(Read(4.5f, 0).r, Read(4.5f, 0).g + 0.15f);
        }

        [UnityTest]
        public IEnumerator DashedCircleMatchesComponentThroughTheSeam()
        {
            var disc = Shape<Disc>(new Vector3(1, 0));
            disc.Type = DiscType.Ring;
            disc.Radius = 1;
            disc.Thickness = 0.18f;
            disc.UseDashes = true;
            disc.DashStyle = new DashStyle(0.35f, 0.35f);
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.UseDashes = true;
                Draw.DashStyle = disc.DashStyle;
                Draw.Ring(new Vector3(5, 0), 1, 0.18f, Color.white);
            }
            Capture();

            // При радиусе 1 получаем девять полных штрихов и девять зазоров.
            for (int i = 0; i < 18; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI / 9;
                float dx = Mathf.Cos(angle), dy = Mathf.Sin(angle);
                foreach (float x in new[] { 1f, 5f })
                {
                    float value = Read(x + dx, dy).r;
                    if ((i & 1) == 0) Assert.Greater(value, 0.45f, $"dash {i}");
                    else Assert.Less(value, 0.25f, $"gap {i}");
                }
            }
        }

        [UnityTest]
        public IEnumerator OpaqueSolidsOccludeFarCommands()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.BlendMode = BlendMode.Opaque;
                Draw.Shape3D(Solid.Cuboid, new Vector3(1, 0), Quaternion.identity, Vector3.one * 1.5f, Color.red, 4, 0);
                Draw.Shape3D(Solid.Sphere, new Vector3(5, 0), Quaternion.identity, Vector3.one * 1.5f, Color.blue, 24, 0);
                Draw.BlendMode = BlendMode.Transparent;
                Draw.Rectangle(new Vector3(3, 0, 2), new Vector2(6, 1), 0, Color.green);
            }
            Capture();
            Assert.Greater(Read(1, 0).r, Read(1, 0).g + 0.25f);
            Assert.Greater(Read(3, 0).g, Read(3, 0).r + 0.25f);
            Assert.Greater(Read(5, 0).b, Read(5, 0).g + 0.25f);
        }

        [UnityTest]
        public IEnumerator TextureDoesNotLeakIntoNextDraw()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.Image(Texture2D.blackTexture, new Vector3(1, 0), Vector2.one, Color.white);
                Draw.Image(Texture2D.whiteTexture, new Vector3(3, 0), Vector2.one, Color.green);
                Draw.Disc(new Vector3(5, 0), 0.5f, Color.red);
            }
            Capture();
            Assert.Less(Read(1, 0).g, 0.25f);
            Assert.Greater(Read(3, 0).g, Read(3, 0).r + 0.25f);
            Assert.Greater(Read(5, 0).r, Read(5, 0).g + 0.25f);
        }

        [UnityTest]
        public IEnumerator ARecycledGradientDoesNotChangeTheNextLineOrDisc()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                var gradient = Paint.Corners(Color.red, Color.blue, Color.blue, Color.red);
                Draw.Disc(new Vector3(3, 0), 1.5f, gradient);
            }
            Capture();
            Assert.Greater(Read(2, 0).r, Read(2, 0).b + 0.2f);
            Assert.Greater(Read(4, 0).b, Read(4, 0).r + 0.2f);

            using (Draw.Command(_camera))
            {
                Draw.Tint = Color.green;
                Draw.LineGeometry = LineGeometry.Flat2D;
                Draw.LineEndCaps = LineEndCap.Round;
                Draw.Line(new Vector3(2, 0), new Vector3(4, 0), 0.8f, Color.white);
            }
            Capture();
            Assert.Greater(Read(1.8f, 0).g, 0.5f);
            Assert.Greater(Read(4.2f, 0).g, 0.5f);
            var center = Read(3, 0);
            Assert.Greater(center.g, Mathf.Max(center.r, center.b) + 0.3f);
            Assert.Less(Read(3, 0.65f).g, 0.25f);

            using (Draw.Command(_camera))
                Draw.Disc(new Vector3(3, 0), 1.5f, Color.red);
            Capture();
            Assert.Greater(Read(4, 0).r, 0.5f);
            Assert.Less(Read(4, 0).b, 0.25f);
        }

        [UnityTest]
        public IEnumerator SeparateCamerasDoNotConsumeEachOthersCommands()
        {
            var second = new GameObject("Second camera").AddComponent<Camera>();
            second.transform.SetParent(_root.transform, false);
            second.CopyFrom(_camera);
            second.enabled = false;
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.Disc(new Vector3(3, 0), 1, Color.red);
                using (Draw.Command(second))
                    Draw.Disc(new Vector3(3, 0), 1, Color.green);
            }
            Capture();
            Assert.Greater(Read(3, 0).r, Read(3, 0).g + 0.25f);
            Assert.IsTrue(FrameQueue.Pending(second, DrawStage.AfterTransparents));
            var first = _camera;
            _camera = second;
            try
            {
                Capture();
                Assert.Greater(Read(3, 0).g, Read(3, 0).r + 0.25f);
            }
            finally
            {
                second.targetTexture = null;
                _camera = first;
            }
        }

        [UnityTest]
        public IEnumerator StencilWritesOnlyInsideTheContour()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.SetStencil(1, CompareFunction.Always, StencilOp.Replace);
                Draw.Disc(new Vector3(3, 0), 1, Color.clear);
                Draw.SetStencil(1, CompareFunction.Equal);
                Draw.Rectangle(new Vector3(3, 0), new Vector2(4, 3), 0, Color.red);
            }
            Capture();
            Assert.Greater(Read(3, 0).r, 0.45f);
            Assert.Less(Read(3.9f, 0.9f).r, 0.25f);
        }

        [UnityTest]
        public IEnumerator EverySymbolProducesASeparateVisibleSilhouette()
        {
            yield return null;
            using (Draw.Command(_camera))
                for (int i = 0; i < 16; i++)
                    Draw.Icon((Symbol)i, new Vector3(-0.5f + i % 8, i / 8 - 0.5f),
                        Vector2.one * 0.9f, Color.white);
            Capture();
            for (int i = 0; i < 16; i++)
            {
                int count = 0;
                for (int dx = -28; dx < 29; dx += 2)
                    for (int dy = -28; dy < 29; dy += 2)
                        if (Read(-0.5f + i % 8 + dx / 64f, i / 8 - 0.5f + dy / 64f).r > 0.4f)
                            count++;
                Assert.Greater(count, 40, ((Symbol)i).ToString());
            }
        }

        [UnityTest]
        public IEnumerator UniformScaleKeepsStrokeThicknessInPixels()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.ThicknessSpace = ThicknessSpace.Pixels;
                Draw.Ring(new Vector3(1, 0), 1, 8, Color.white);
                Draw.Matrix = Matrix4x4.TRS(new Vector3(5, 0), Quaternion.identity, Vector3.one * 4);
                Draw.Ring(Vector3.zero, 0.25f, 8, Color.white);
            }
            Capture();
            foreach (float x in new[] { 1f, 5f })
            {
                int count = 0;
                for (int i = -20; i < 20; i++)
                    if (Read(x + 1 + i / 64f, 0).r > 0.5f)
                        count++;
                Assert.That(count, Is.InRange(7, 9));
            }
        }

        [UnityTest]
        public IEnumerator QuadAndTriangleUseBothEndsOfTheGradient()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                var gradient = Paint.Horizontal(Color.red, Color.blue);
                Draw.Quad(new Vector3(0, -1), new Vector3(2, -1), new Vector3(2, 1), new Vector3(0, 1), gradient);
                Draw.Triangle(new Vector3(4, -1), new Vector3(6, -1), new Vector3(4, 1), gradient);
            }
            Capture();
            foreach (float x in new[] { 0f, 4f })
            {
                Color left = Read(x + 0.08f, -0.9f), right = Read(x + 1.8f, -0.9f);
                Assert.Greater(left.r, left.b + 0.15f);
                Assert.Greater(right.b, right.r + 0.15f);
            }
        }

        [UnityTest]
        public IEnumerator FlatStrokeFollowsLocalNormalUnderNonUniformScale()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                Draw.Matrix = Matrix4x4.TRS(new Vector3(3, 0), Quaternion.identity, new Vector3(5, 1, 1));
                Draw.LineGeometry = LineGeometry.Flat2D;
                Draw.Line(new Vector3(-0.5f, 1), new Vector3(0.5f, 1), 0.1f, Color.red);
                Draw.UseDashes = true;
                Draw.DashStyle = new DashStyle(0.3f, 0.1f);
                Draw.Line(new Vector3(-0.5f, -1), new Vector3(0.5f, -1), 0.1f, Color.red);
            }
            Capture();
            foreach (float y in new[] { -1f, 1f })
            {
                Assert.Greater(Read(3, y).r, 0.4f);
                Assert.Less(Read(3, y + 0.15f).r, 0.25f);
            }
        }

        [UnityTest]
        public IEnumerator DarkenDoesNotClampTheBackgroundAroundADisc()
        {
            yield return null;
            var original = _target;
            _target = RenderTexture.GetTemporary(512, 256, 24, RenderTextureFormat.ARGBHalf);
            _camera.targetTexture = _target;
            _camera.allowHDR = true;
            try
            {
                using (Draw.Command(_camera))
                {
                    var center = new Vector3(3, 0);
                    Draw.Rectangle(center, new Vector2(7, 3.9f), new Color(2, 2, 2, 1));
                    Draw.BlendMode = BlendMode.Darken;
                    Draw.Disc(center, 1.5f, Color.black);
                    Draw.BlendMode = BlendMode.Multiply;
                    Draw.Disc(new Vector3(0, 0), 0.4f, new Color(0, 0, 0, 0.01f));
                    var fade = new Color(0, 0, 0, 0.75f);
                    Draw.Disc(new Vector3(6, 0.75f), 0.4f, fade);
                    // Чёрный с такой же альфой в режиме Transparent задаёт эталон в том же кадре.
                    Draw.BlendMode = BlendMode.Transparent;
                    Draw.Disc(new Vector3(6, -0.75f), 0.4f, fade);
                    // Вычитание белого делает ограничение до 1 видимым даже после тональной компрессии.
                    Draw.BlendMode = BlendMode.Subtract;
                    Draw.Rectangle(center, new Vector2(7, 3.9f), Color.white);
                }
                Capture();
                float outside = Read(0.6f, 1.3f).g;
                float corner = Read(4.3f, 1.3f).g;
                Assert.That(corner, Is.EqualTo(outside).Within(0.12f));
                Assert.Greater(outside, 0.4f);
                Assert.That(Read(0, 0).g, Is.EqualTo(outside).Within(0.12f));
                float dimmed = Read(6, 0.75f).g;
                Assert.Less(dimmed, outside - 0.25f);
                Assert.That(dimmed, Is.EqualTo(Read(6, -0.75f).g).Within(0.06f));
                Assert.Less(Read(3, 0).g, 0.25f);
            }
            finally
            {
                _camera.targetTexture = original;
                RenderTexture.ReleaseTemporary(_target);
                _target = original;
            }
        }

        [UnityTest]
        public IEnumerator InstancingRangeAndGradient()
        {
            yield return null;
            using (Draw.Command(_camera))
            {
                for (int i = 0; i < 130; i++)
                    Draw.Disc(new Vector3(0.1f * (i % 65), i < 65 ? 1 : -1), 0.055f, i < 65 ? Color.red : Color.blue);
                Draw.Rectangle(new Vector3(3, 0), new Vector2(5, 0.6f), 0.1f, Paint.Horizontal(Color.red, Color.blue));
            }
            Capture();
            Assert.Greater(Read(6.4f, 1).r, 0.4f);
            Assert.Greater(Read(6.4f, -1).b, 0.4f);
            Assert.Greater(Read(1, 0).r, Read(1, 0).b);
            Assert.Greater(Read(5, 0).b, Read(5, 0).r);
        }
    }
}
