using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/Rectangle")]
    public sealed class Rectangle : ShapeRenderer
    {
        public enum RectangleType { HardSolid, RoundedSolid, HardBorder, RoundedBorder }

        [SerializeField] private RectangleType _type;
        [SerializeField] private RectPivot _pivot = RectPivot.Center;
        [SerializeField, Min(0)] private float _width = 1;
        [SerializeField, Min(0)] private float _height = 1;
        [SerializeField, Min(0)] private float _radius = 0.1f;
        [SerializeField, Min(0)] private float _thickness = 0.05f;

        public RectangleType Type
        {
            get => _type;
            set { if (_type != value) { _type = value; Changed(false); } }
        }

        public RectPivot Pivot
        {
            get => _pivot;
            set { if (_pivot != value) { _pivot = value; Changed(); } }
        }

        public float Width { get => _width; set => Dimension(ref _width, value); }
        public float Height { get => _height; set => Dimension(ref _height, value); }
        public float CornerRadius { get => _radius; set => Positive(ref _radius, value, false); }
        public float Thickness { get => _thickness; set => Dimension(ref _thickness, value, false); }

        public Vector2 Size
        {
            get => new(_width, _height);
            set
            {
                float width = Mathf.Max(value.x, 0), height = Mathf.Max(value.y, 0);
                if (width == _width && height == _height) return;
                _width = width;
                _height = height;
                Resize(true);
            }
        }

        private void Dimension(ref float field, float value, bool bounds = true)
        {
            value = Mathf.Max(value, 0);
            if (value == field)
                return;
            field = value;
            Resize(bounds);
        }

        private void Resize(bool bounds)
        {
            if (_pivot == RectPivot.Corner)
            {
                Changed(bounds);
                return;
            }
            Reshape(Dimensions(), bounds);
        }

        private Vector4 Dimensions()
        {
            bool border = _type is RectangleType.HardBorder or RectangleType.RoundedBorder;
            if (border && _thickness <= 0)
                return new Vector4((int)Form.Box, 0, 0, 0);
            return new Vector4((int)Form.Box, 0.5f * _width, 0.5f * _height, border ? _thickness : 0);
        }

        private Vector3 Center => _pivot == RectPivot.Center ? default : new Vector3(_width * 0.5f, _height * 0.5f);

        private protected override Ink Describe()
        {
            bool rounded = _type is RectangleType.RoundedSolid or RectangleType.RoundedBorder;
            var dimensions = Dimensions();
            return new Ink(Form.Box, dimensions.y, dimensions.z, dimensions.w, Fill,
                new Vector3(rounded ? _radius : 0, 0), Center);
        }

        private protected override Bounds Extent() => new(Center, new Vector3(_width, _height, 0.001f));
    }
}
