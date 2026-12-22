using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/Symbol")]
    public sealed class IconShape : ShapeRenderer
    {
        [SerializeField] private Symbol _symbol = Symbol.Star;
        [SerializeField] private Vector2 _size = Vector2.one;
        [SerializeField, Range(3, 128)] private int _points = 5;
        [SerializeField, Range(0.03f, 0.97f)] private float _ratio = 0.45f;
        [SerializeField, Min(0)] private float _stroke;

        public Symbol Symbol { get => _symbol; set { _symbol = value; Changed(false); } }
        public Vector2 Size { get => _size; set { _size = Vector2.Max(Vector2.zero, value); Changed(); } }
        public int Points { get => _points; set { _points = Mathf.Clamp(value, 3, 128); Changed(false); } }
        public float Ratio { get => _ratio; set { _ratio = Mathf.Clamp(value, 0.03f, 0.97f); Changed(false); } }
        public float Stroke { get => _stroke; set => Positive(ref _stroke, value, false); }

        private protected override Ink Describe() => new(Form.Symbol, _size.x * 0.5f, _size.y * 0.5f, _stroke, Fill,
            new Vector3((int)_symbol, _points, _ratio));

        private protected override Bounds Extent() => new(Vector3.zero, new Vector3(_size.x, _size.y, 0.001f));
    }
}
