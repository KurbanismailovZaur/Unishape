using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Unishape.Tests
{
    public sealed class ContractTests
    {
        private GameObject _root;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Unishape.Tests");
            _camera = _root.AddComponent<Camera>();
            _camera.enabled = false;
            Draw.ResetAllDrawStates();
        }

        [TearDown]
        public void TearDown()
        {
            FrameQueue.Reset();
            Draw.Restart();
            Object.DestroyImmediate(_root);
        }

        private T Create<T>() where T : Component
        {
            var child = new GameObject(typeof(T).Name);
            child.transform.SetParent(_root.transform, false);
            return child.AddComponent<T>();
        }

        [Test]
        public void EditsAreAtomicAndNest()
        {
            var rect = Create<Rectangle>();
            int initial = rect.Revision;
            using (rect.BeginUpdate())
            {
                rect.Size = new Vector2(4, 5);
                using (rect.BeginUpdate())
                {
                    rect.Thickness = 0.3f;
                    rect.Color = Color.red;
                }
                Assert.That(rect.Revision, Is.EqualTo(initial));
            }

            Assert.That(rect.Revision, Is.EqualTo(initial + 1));
            rect.Color = Color.red;
            rect.Width = 4;
            Assert.That(rect.Revision, Is.EqualTo(initial + 1));
            var bounds = rect.GetComponent<MeshRenderer>().localBounds;
            Assert.That(bounds.size.x, Is.EqualTo(4));
            Assert.That(bounds.size.y, Is.EqualTo(5));
        }

        [Test]
        public void CenterAndCornerPivotsAffectCulling()
        {
            var rect = Create<Rectangle>();
            var renderer = rect.GetComponent<MeshRenderer>();
            rect.Size = new Vector2(4, 2);
            rect.Pivot = RectPivot.Corner;
            Assert.AreEqual(new Vector3(2, 1, 0), renderer.localBounds.center);
            rect.Pivot = RectPivot.Center;
            Assert.AreEqual(Vector3.zero, renderer.localBounds.center);
            rect.Width = -1;
            Assert.AreEqual(0, rect.Width);
        }

        [Test]
        public void RoundTripThroughDisabledState()
        {
            var disc = Create<Disc>();
            var renderer = disc.GetComponent<MeshRenderer>();
            disc.enabled = false;
            disc.Radius = 2;
            disc.Type = DiscType.Arc;
            disc.Thickness = 0.5f;
            Assert.IsFalse(renderer.enabled);
            disc.enabled = true;
            Assert.IsTrue(renderer.enabled);
            Assert.AreEqual(4.5f, renderer.localBounds.size.x);
        }

        [Test]
        public void MaterialsAreSharedOnlyForMatchingStates()
        {
            var a = Create<Disc>();
            var b = Create<Rectangle>();
            var ra = a.GetComponent<MeshRenderer>();
            var rb = b.GetComponent<MeshRenderer>();
            Assert.AreSame(ra.sharedMaterial, rb.sharedMaterial);
            a.ZTest = CompareFunction.Always;
            Assert.AreNotSame(ra.sharedMaterial, rb.sharedMaterial);
            a.ZTest = CompareFunction.LessEqual;
            Assert.AreSame(ra.sharedMaterial, rb.sharedMaterial);
            a.SetStencil(5, CompareFunction.Equal);
            Assert.AreNotSame(ra.sharedMaterial, rb.sharedMaterial);
            Assert.AreEqual(5, ra.sharedMaterial.GetInt("_Ref"));
        }

        [Test]
        public void GroupTintIsReversible()
        {
            var group = _root.AddComponent<ShapeGroup>();
            var shape = Create<Disc>();
            var block = new MaterialPropertyBlock();
            group.Tint = new Color(1, 0, 0, 0.25f);
            shape.GetComponent<MeshRenderer>().GetPropertyBlock(block);
            Assert.AreEqual(0.25f, block.GetVector(Keys.A).w);
            Assert.AreEqual(Color.white, shape.Color);
            group.enabled = false;
            shape.GetComponent<MeshRenderer>().GetPropertyBlock(block);
            Assert.AreEqual(1, block.GetVector(Keys.A).w);
        }

        [Test]
        public void TriangleBoundsContainAllPoints()
        {
            var shape = Create<Triangle>();
            shape.B = new Vector3(7, 6, 8);
            var bounds = shape.GetComponent<MeshRenderer>().localBounds;
            Assert.IsTrue(bounds.Contains(shape.A) && bounds.Contains(shape.B) && bounds.Contains(shape.C));
        }

        [Test]
        public void AllSolidsAreFiniteSharedAndBounded([Values] Solid kind)
        {
            var mesh = SolidMeshes.Get(kind, 18);
            Assert.AreSame(mesh, SolidMeshes.Get(kind, 18));
            Assert.Greater(mesh.vertexCount, 3);
            Assert.Greater(mesh.GetIndexCount(0), 0);
            Assert.That(mesh.bounds.size.magnitude, Is.InRange(0.1f, 1.733f));
        }

        [TestCase(Solid.Sphere, 266, 528)]
        [TestCase(Solid.Capsule, 290, 576)]
        [TestCase(Solid.Torus, 288, 576)]
        public void SmoothSolidsHaveClosedSeamsAndNoCollapsedFaces(Solid kind, int vertexCount, int triangles)
        {
            var mesh = SolidMeshes.Get(kind, 24);
            Assert.AreEqual(vertexCount, mesh.vertexCount);
            Assert.AreEqual(triangles * 3, mesh.GetIndexCount(0));
            using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new Unity.Collections.NativeArray<Vector3>(vertexCount, Unity.Collections.Allocator.Temp);
            using var normals = new Unity.Collections.NativeArray<Vector3>(vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(vertices);
            data[0].GetNormals(normals);
            var indices = data[0].GetIndexData<ushort>();
            var edges = new System.Collections.Generic.HashSet<(int, int)>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                var face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                Assert.Greater(Vector3.Dot(face, normals[a]), 0);
                Assert.IsTrue(edges.Add((a, b)) && edges.Add((b, c)) && edges.Add((c, a)));
            }
            foreach (var (a, b) in edges)
                Assert.IsTrue(edges.Contains((b, a)));
        }

        [TestCase(3)]
        [TestCase(16)]
        public void CylinderCapVerticesMatchTheSideWall(int detail)
        {
            var mesh = SolidMeshes.Get(Solid.Cylinder, detail);
            using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
            using var normals = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(vertices);
            data[0].GetNormals(normals);

            int checkedPoints = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (Mathf.Abs(normals[i].y) > 0.1f) continue;
                bool matched = false;
                for (int j = 0; j < vertices.Length; j++)
                    if (Mathf.Abs(normals[j].y) > 0.9f && vertices[i] == vertices[j])
                        matched = true;
                Assert.IsTrue(matched, $"No cap vertex at {vertices[i]}");
                checkedPoints++;
            }
            Assert.AreEqual(detail * 2, checkedPoints);
        }

        [Test]
        public void ScopesRestoreStateEvenWhenNested()
        {
            Draw.Tint = Color.blue;
            using (Draw.Command(_camera))
            {
                Draw.Tint = Color.green;
                using (Draw.Command(_camera))
                {
                    Draw.Push();
                    Draw.PushMatrix();
                    Draw.Matrix = Matrix4x4.zero;
                    Draw.Tint = Color.yellow;
                }
                Assert.AreEqual(Color.green, Draw.Tint);
                Assert.AreEqual(Matrix4x4.identity, Draw.Matrix);
            }
            Assert.AreEqual(Color.blue, Draw.Tint);
            Assert.Throws<InvalidOperationException>(Draw.PopMatrix);
        }

        [Test]
        public void ACommandIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => Draw.Command(null));
            Assert.Throws<InvalidOperationException>(() => Draw.Disc(Vector3.zero, 1, Color.red));
        }

        [Test]
        public void EmptyAndDegenerateCommandsDoNotCreatePasses()
        {
            using (Draw.Command(_camera))
            {
                Draw.Disc(Vector3.zero, 0, Color.red);
                Draw.Line(Vector3.zero, Vector3.zero, 1, Color.red);
                Draw.Pie(Vector3.zero, 1, 2, 2, Color.red);
            }
            Assert.IsNull(FrameQueue.Schedule(_camera, DrawStage.AfterTransparents));
        }

        [Test]
        public void ConsecutiveCompatibleCommandsShareABatch()
        {
            for (int i = 0; i < 2; i++)
                using (Draw.Command(_camera))
                    for (int j = 0; j < Layer.InstanceLimit + 1; j++)
                        Draw.Disc(Vector3.zero, 1, Color.red);
            var batches = FrameQueue.Schedule(_camera, DrawStage.AfterTransparents).Items;
            Assert.AreEqual(SystemInfo.supportsInstancing ? 3 : 2 * (Layer.InstanceLimit + 1), batches.Count);
            Assert.AreEqual(SystemInfo.supportsInstancing ? 2 : 1, batches[batches.Count - 1].Count);
        }

        [Test]
        public void SingleDrawDropsUnusedVectorsWhenTheBlockIsRecycled()
        {
            var batch = new Batch();
            var surface = new Surface(BlendMode.Transparent, CompareFunction.LessEqual);
            batch.Begin(ResourcesCache.Plane, surface, null, false);
            var paint = Paint.Corners(Color.red, Color.blue, Color.white, Color.green);
            batch.Add(Matrix4x4.identity, new Ink(Form.Quad, 1, 1, 0, paint, offset: Vector4.one));
            batch.Upload();
            foreach (int key in new[] { Keys.Options, Keys.Offset, Keys.B, Keys.C, Keys.D })
                Assert.IsTrue(batch.Block.HasVector(key));

            batch.Recycle();
            batch.Begin(ResourcesCache.Plane, surface, null, false);
            batch.Add(Matrix4x4.identity, Ink.Uniform(new Vector4((float)Form.Path, 0.1f), Color.red));
            batch.Upload();
            Assert.AreEqual((Vector4)Color.red, batch.Block.GetVector(Keys.A));
            Assert.AreEqual((float)Form.Path, batch.Block.GetVector(Keys.Shape).x);
            foreach (int key in new[] { Keys.Options, Keys.Offset, Keys.B, Keys.C, Keys.D })
                Assert.IsFalse(batch.Block.HasVector(key));
        }

        [Test]
        public void GradientChannelsGrowAfterAUniformBatchAndSurviveFurtherGrowth()
        {
            var batch = new Batch();
            var surface = new Surface(BlendMode.Transparent, CompareFunction.LessEqual);
            var gradient = Paint.Corners(Color.red, Color.green, Color.blue, Color.white);
            var varying = new Ink(Form.Disc, 1, 1, 0, gradient);
            var last = new Ink(Form.Disc, 1, 1, 0, Paint.Corners(Color.white, Color.red, Color.green, Color.blue));
            var uniform = new Ink(Form.Disc, 1, 1, 0, Color.red);
            for (int pass = 0; pass < 3; pass++)
            {
                batch.Begin(ResourcesCache.Plane, surface, null, false);
                int count = 8 << pass;
                int index = pass == 1 ? -1 : count / 2 - 1;
                for (int i = 0; i < count; i++)
                {
                    var value = i == index ? varying : uniform;
                    if (pass == 2 && i == count - 1) value = last;
                    batch.Add(Matrix4x4.identity, value);
                }
                batch.Upload();
                if (index >= 0)
                {
                    Assert.AreEqual((Vector4)Color.green, batch.Block.GetVectorArray(Keys.B)[index]);
                    Assert.AreEqual((Vector4)Color.blue, batch.Block.GetVectorArray(Keys.C)[index]);
                    Assert.AreEqual((Vector4)Color.white, batch.Block.GetVectorArray(Keys.D)[index]);
                    Assert.AreEqual(0f, batch.Block.GetVectorArray(Keys.Options)[index + 1].w);
                }
                if (pass == 2)
                {
                    Assert.AreEqual((Vector4)Color.red, batch.Block.GetVectorArray(Keys.B)[count - 1]);
                    Assert.AreEqual((Vector4)Color.green, batch.Block.GetVectorArray(Keys.C)[count - 1]);
                    Assert.AreEqual((Vector4)Color.blue, batch.Block.GetVectorArray(Keys.D)[count - 1]);
                }
                batch.Recycle();
            }
        }

        [Test]
        public void ZeroWidthOutlinesDoNotBecomeSolidFills()
        {
            using (Draw.Command(_camera))
            {
                Draw.Ring(Vector3.zero, 1, 0, Color.red);
                Draw.Arc(Vector3.zero, 1, 0, 0, 4, ArcEndCap.None, Color.red);
                Draw.RectangleBorder(Vector3.zero, Vector2.one, 0, 0, Color.red);
            }
            Assert.IsFalse(FrameQueue.Pending(_camera, DrawStage.AfterTransparents));
            var rect = Create<Rectangle>();
            rect.Type = Rectangle.RectangleType.HardBorder;
            rect.Thickness = 0;
            rect.Size = Vector2.one * 3;
            var properties = new MaterialPropertyBlock();
            rect.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
            Assert.AreEqual(0, properties.GetVector(Keys.Shape).y);
            var disc = Create<Disc>();
            disc.Type = DiscType.Ring;
            disc.Thickness = 0;
            disc.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
            Assert.AreEqual(0, properties.GetVector(Keys.Shape).y);
        }

        [Test]
        public void RecordingCannotMutateAScheduledBatch()
        {
            using (Draw.Command(_camera))
                Draw.Disc(Vector3.zero, 1, Color.blue);
            var layer = FrameQueue.Schedule(_camera, DrawStage.AfterTransparents);
            using (Draw.Command(_camera))
                Assert.Throws<InvalidOperationException>(() => Draw.Disc(Vector3.one, 1, Color.red));
            Assert.AreEqual(1, layer.Items[0].Count);
        }

        [Test]
        public void MatrixScopeRestoresTheTransformAfterAnException()
        {
            using (Draw.Command(_camera))
            {
                var matrix = Matrix4x4.Translate(new Vector3(3, 5, 2));
                Draw.Matrix = matrix;
                Assert.Throws<InvalidOperationException>(() =>
                {
                    using (Draw.MatrixScope)
                    {
                        Draw.Matrix = Matrix4x4.identity;
                        throw new InvalidOperationException();
                    }
                });
                Assert.AreEqual(matrix, Draw.Matrix);
            }
        }

        [Test]
        public void AllSupportedBlendStatesHaveIndependentMaterials([Values] BlendMode blend)
        {
            var a = Create<Rectangle>();
            a.BlendMode = blend;
            var material = a.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual((int)blend, material.GetInt("_Mode"));
            Assert.AreEqual(blend == BlendMode.Opaque ? 1 : 0, material.GetInt("_Write"));
            var b = Create<SolidShape>();
            b.BlendMode = blend;
            var solid = b.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreNotSame(material, solid);
            Assert.IsTrue(solid.IsKeywordEnabled("US_VOLUME"));
            Assert.IsFalse(material.IsKeywordEnabled("US_VOLUME"));
        }

        [Test]
        public void StageDepthAndOrderArePreserved()
        {
            using (Draw.Command(_camera, DrawStage.BeforeTransparents))
                Draw.Disc(Vector3.zero, 1, Color.red);
            using (Draw.Command(_camera))
            {
                Draw.Disc(Vector3.zero, 1, Color.blue);
                Draw.ZTest = CompareFunction.Always;
                Draw.Disc(Vector3.zero, 1, Color.red);
                Draw.ZTest = CompareFunction.LessEqual;
                Draw.Disc(Vector3.zero, 1, Color.green);
            }
            var before = FrameQueue.Schedule(_camera, DrawStage.BeforeTransparents);
            var after = FrameQueue.Schedule(_camera, DrawStage.AfterTransparents);
            Assert.That(before.Items.Count, Is.EqualTo(1));
            Assert.That(after.Items.Count, Is.EqualTo(3));
            Assert.IsFalse(after.NeedsDepthWrite);
            Assert.AreEqual(CompareFunction.Always, after.Items[1].Surface.Depth);
            Assert.IsNull(FrameQueue.Schedule(_camera, DrawStage.AfterTransparents));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ConcavePolygonHasTheRightArea(bool reverse)
        {
            using var path = new PolygonPath();
            Vector3[] source = { new(0,0), new(3,0), new(3,1), new(1,1), new(1,3), new(0,3) };
            if (reverse) Array.Reverse(source);
            path.AddPoints(source);
            path.AddPoint(source[0]);
            var mesh = path.Prepare((int)PolygonTriangulation.EarClipping).Mesh;
            var v = mesh.vertices;
            var tri = mesh.triangles;
            float area = 0;
            for (int i = 0; i < tri.Length; i += 3)
                area += Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]).magnitude * 0.5f;
            Assert.AreEqual(5, area, 0.0001f);
        }

        [Test]
        public void GeometryLivesUntilItsLastReader()
        {
            var polygon = new PolygonPath();
            polygon.AddPoints(new[] { Vector3.zero, Vector3.right, Vector3.up });
            var first = polygon.Prepare(1);
            using (Draw.Command(_camera))
            {
                Draw.Polygon(polygon, Color.red);
                polygon[1] = Vector3.right * 2;
                Draw.Polygon(polygon, Color.blue);
            }
            Assert.AreEqual(2, polygon.RebuildCount);
            Assert.AreEqual(1, first.Mesh.bounds.size.x);
            polygon.Dispose();
            Assert.IsTrue(first.Mesh);
            Assert.Throws<ObjectDisposedException>(() => polygon.AddPoint(Vector3.one));
            FrameQueue.Reset();
            Assert.IsFalse(first.Mesh);
        }

        [Test]
        public void RebuildOnlyOnTopologyOrPointChanges()
        {
            using var path = new PolylinePath();
            path.AddPoint(Vector3.zero);
            path.BezierTo(Vector3.up, Vector3.right, Vector3.one, 12);
            Assert.AreEqual(13, path.Count);
            using (Draw.Command(_camera))
            {
                Draw.PolylineGeometry = PolylineGeometry.Flat2D;
                Draw.Polyline(path, false, 1, Color.red);
                Draw.Polyline(path, false, 2, Color.blue);
                Assert.AreEqual(1, path.RebuildCount);
                Draw.Polyline(path, true, 2, Color.red);
                Assert.AreEqual(2, path.RebuildCount);
            }
        }
    }
}
