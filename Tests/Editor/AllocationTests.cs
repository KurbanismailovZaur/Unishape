using System;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Unishape.Tests
{
    public sealed class AllocationTests
    {
        [Test]
        public void WarmEditsCommandsAndCachedPathsDoNotAllocate()
        {
            var owner = new GameObject("Unishape GC");
            var camera = owner.AddComponent<Camera>();
            camera.enabled = false;
            var rect = owner.AddComponent<Rectangle>();
            using var polygon = new PolygonPath();
            using var line = new PolylinePath();
            var points = new[] { Vector3.zero, Vector3.up, Vector3.right };
            polygon.AddPoints(points);
            line.AddPoints(points);
            using var recorder = new ProfilerRecorder(ProfilerCategory.Internal, "GC.Alloc", 4096,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            try
            {
                Assert.IsTrue(recorder.Valid);
                int Measure(bool calibrate)
                {
                    recorder.Reset();
                    recorder.Start();
                    for (int i = 0; i < 16; i++)
                    {
                        if (calibrate)
                            GC.KeepAlive(new byte[64]);
                        using (rect.BeginUpdate())
                        {
                            rect.Width = i + 1;
                            rect.Height = i + 2;
                            rect.Color = i % 2 == 0 ? Color.red : Color.white;
                        }

                        using (Draw.Command(camera))
                        {
                            Draw.Disc(Vector3.zero, i + 1, Color.white);
                            Draw.Line(Vector3.left, Vector3.right, 0.1f, Color.blue);
                            Draw.Polygon(polygon, Color.yellow);
                            Draw.PolylineGeometry = PolylineGeometry.Flat2D;
                            Draw.Polyline(line, true, 0.1f, Color.cyan);
                        }
                    }
                    FrameQueue.Schedule(camera, DrawStage.AfterTransparents);
                    recorder.Stop();
                    return recorder.Count;
                }

                Measure(false);
                FrameQueue.Finish(default, camera);
                Assert.GreaterOrEqual(Measure(true), 16);
                FrameQueue.Finish(default, camera);
                Assert.AreEqual(0, Measure(false));
            }
            finally
            {
                FrameQueue.Reset();
                Object.DestroyImmediate(owner);
            }
        }
    }
}
