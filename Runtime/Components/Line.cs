using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/Line")]
    public sealed class Line : ShapeRenderer
    {
        [SerializeField] private Vector2 _start = new(-0.5f, 0);
        [SerializeField] private Vector2 _end = new(0.5f, 0);
        [SerializeField] private LineEndCap _caps = LineEndCap.Round;
        [SerializeField, Min(0)] private float _thickness = 0.05f;

        public Vector2 Start { get => _start; set { _start = value; Changed(); } }
        public Vector2 End { get => _end; set { _end = value; Changed(); } }
        public float Thickness { get => _thickness; set => Positive(ref _thickness, value); }
        public LineEndCap Caps { get => _caps; set { _caps = value; Changed(); } }

        private protected override Ink Describe()
        {
            var delta = _end - _start;
            var center = (_start + _end) * 0.5f;
            return new Ink(Form.LocalSegment, delta.magnitude * 0.5f, Thickness * 0.5f, 0, Fill,
                new Vector3((int)_caps, 0, Mathf.Atan2(delta.y, delta.x)), new Vector4(center.x, center.y));
        }

        private protected override Bounds Extent()
        {
            var bounds = new Bounds(_start, Vector3.zero);
            bounds.Encapsulate(_end);
            bounds.Expand(_thickness * 1.42f);
            return bounds;
        }
    }
}
