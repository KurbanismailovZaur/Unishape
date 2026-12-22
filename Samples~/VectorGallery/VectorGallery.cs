using UnityEngine;

namespace Unishape.Samples
{
    /// <summary>Пример в плоскости XY. Ортографическая камера смотрит по оси Z, размер по вертикали 8.</summary>
    [ExecuteAlways]
    public sealed class VectorGallery : ShapeDrawer
    {
        [Range(0, 1)] public float Progress = 0.72f;
        public bool Animate = true;
        public Color Cold = new(0.13f, 0.79f, 0.94f);
        public Color Warm = new(1, 0.38f, 0.22f);
        private readonly PolylinePath _wave = new();

        public override void DrawFrame(Camera camera)
        {
            float t = Animate && Application.isPlaying ? Time.time : 0;
            float fraction = Animate && Application.isPlaying ? 0.5f + 0.42f * Mathf.Sin(t) : Progress;

            using (Draw.Command(camera))
            {
                Draw.ResetAllDrawStates();
                Draw.Matrix = transform.localToWorldMatrix;
                Draw.Rectangle(Vector3.zero, new Vector2(10.6f, 6.7f), 0.4f, new Color(0.055f, 0.083f, 0.15f));
                Draw.Ring(new Vector3(-3.3f, 1.4f), 1.05f, 0.18f, new Color(0.14f, 0.2f, 0.29f));
                float a = Mathf.PI * 0.5f;
                Draw.Arc(new Vector3(-3.3f, 1.4f), 1.05f, 0.18f, a - 2 * Mathf.PI * fraction, a, ArcEndCap.Round, Cold);
                Draw.Star(new Vector3(-3.3f, 1.4f), 0.6f, 5, 0.53f, Paint.Vertical(Warm, Color.yellow));

                Draw.PolylineGeometry = PolylineGeometry.Flat2D;
                Draw.PolylineJoins = PolylineJoins.Round;
                _wave.Clear();
                for (int i = 0; i <= 56; i++)
                {
                    float x = i / 56f;
                    float y = Mathf.Sin(12 * x - t * 1.7f) * 0.67f + Mathf.Cos(4 * x + t) * 0.31f;
                    _wave.AddPoint(new Vector3(-1.4f + 5.8f * x, y + 1.4f));
                }
                Draw.Polyline(_wave, false, 0.09f, Warm);

                for (int i = 0; i < 16; i++)
                {
                    Vector3 origin = new(-4.2f + 1.2f * (i % 8), -0.65f - 1.4f * (i / 8));
                    Draw.Icon((Symbol)i, origin, new Vector2(0.92f, 0.85f),
                        Paint.Vertical(Color.Lerp(Cold, Warm, i / 15f), Color.white), i == 8 ? 10 : 5);
                }
            }
        }

        private void OnDestroy() => _wave.Dispose();
    }
}
