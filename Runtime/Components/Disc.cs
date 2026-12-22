using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/Disc and arc")]
    public sealed class Disc : ShapeRenderer
    {
        [SerializeField] private DiscType _type;
        [SerializeField, Min(0)] private float _radius = 0.5f;
        [SerializeField, Min(0)] private float _thickness = 0.06f;
        [SerializeField] private float _start;
        [SerializeField] private float _end = Mathf.PI * 1.5f;
        [SerializeField] private ArcEndCap _caps;
        [SerializeField] private bool _useDashes;
        [SerializeField, Min(0)] private float _dashLength = 0.15f;
        [SerializeField, Min(0)] private float _dashGap = 0.1f;
        [SerializeField] private float _dashOffset;
        [SerializeField] private DashType _dashType;

        public bool UseDashes { get => _useDashes; set { if (_useDashes != value) { _useDashes = value; Changed(false); } } }
        public DashStyle DashStyle
        {
            get => new(_dashLength, _dashGap, _dashOffset, _dashType);
            set
            {
                _dashLength = value.Length;
                _dashGap = value.Gap;
                _dashOffset = value.Offset;
                _dashType = value.Type;
                Changed(false);
            }
        }

        public DiscType Type { get => _type; set { if (_type != value) { _type = value; Changed(); } } }
        public float Radius { get => _radius; set => Positive(ref _radius, value); }
        public float Thickness { get => _thickness; set => Positive(ref _thickness, value); }
        public float StartAngle { get => _start; set { if (_start != value) { _start = value; Changed(false); } } }
        public float EndAngle { get => _end; set { if (_end != value) { _end = value; Changed(false); } } }
        public ArcEndCap Caps { get => _caps; set { if (_caps != value) { _caps = value; Changed(false); } } }

        private float Stroke => _type is DiscType.Ring or DiscType.Arc ? _thickness : 0;
        private float Outer => _radius + Stroke * 0.5f;

        private protected override Ink Describe()
        {
            float angle = Mathf.Abs(_end - _start) * 0.5f;
            bool partial = (_type is DiscType.Pie or DiscType.Arc) && angle < Mathf.PI;
            bool empty = _radius <= 0 || (partial && angle == 0) ||
                ((_type is DiscType.Ring or DiscType.Arc) && _thickness <= 0);
            float radius = empty ? 0 : Outer;
            bool dashed = Stroke > 0 && _useDashes;
            var options = partial ? new Vector3((_start + _end) * 0.5f, angle, (int)_caps) :
                new Vector3(Mathf.PI, Mathf.PI, 0);
            return new Ink(partial || dashed ? Form.Sector : Form.Disc, radius, radius, Stroke, Fill,
                options, dashed ? DashStyle.Pattern(_radius, !partial) : default);
        }

        private protected override Bounds Extent() => new(Vector3.zero, new Vector3(Outer * 2, Outer * 2, 0.001f));
    }
}
