using UnityEngine;

namespace Unishape
{
    [ExecuteAlways, AddComponentMenu("Unishape/Image")]
    public sealed class ImageShape : ShapeDrawer
    {
        public Texture Texture;
        public Color Tint = Color.white;
        public Vector2 Size = Vector2.one;
        public DrawStage Stage = DrawStage.AfterTransparents;

        public override void DrawFrame(Camera camera)
        {
            if (!Texture)
                return;
            using (Draw.Command(camera, Stage))
            {
                Draw.Matrix = transform.localToWorldMatrix;
                Draw.Image(Texture, Vector3.zero, Size, Tint);
            }
        }
    }
}
