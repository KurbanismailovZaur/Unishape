using UnityEngine;

namespace Unishape
{
    [ExecuteAlways, AddComponentMenu("Unishape/Quad")]
    public sealed class Quad : ShapeDrawer
    {
        public Vector3 A = new(-0.5f, -0.5f);
        public Vector3 B = new(0.5f, -0.5f);
        public Vector3 C = new(0.5f, 0.5f);
        public Vector3 D = new(-0.5f, 0.5f);
        public Color ColorA = Color.white, ColorB = Color.white, ColorC = Color.white, ColorD = Color.white;
        public DrawStage Stage = DrawStage.AfterTransparents;

        public override void DrawFrame(Camera camera)
        {
            using (Draw.Command(camera, Stage))
            {
                Draw.Matrix = transform.localToWorldMatrix;
                Draw.Quad(A, B, C, D, ColorA, ColorB, ColorC, ColorD);
            }
        }
    }
}
