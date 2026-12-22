using UnityEngine;

namespace Unishape
{
    [AddComponentMenu("Unishape/3D primitive")]
    public sealed class SolidShape : ShapeRenderer
    {
        [SerializeField] private Solid _kind;
        [SerializeField] private Vector3 _size = Vector3.one;
        [SerializeField, Range(3, 96)] private int _detail = 24;
        [SerializeField, Range(0, 1)] private float _lighting = 1;

        public Solid Kind { get => _kind; set { if (_kind != value) { _kind = value; MeshChanged(); } } }
        public Vector3 Size { get => _size; set { _size = Vector3.Max(Vector3.zero, value); Changed(); } }
        public int Detail { get => _detail; set { _detail = Mathf.Clamp(value, 3, 96); MeshChanged(); } }
        public float Lighting { get => _lighting; set => Positive(ref _lighting, Mathf.Clamp01(value), false); }

        private protected override Mesh Geometry() => SolidMeshes.Get(_kind, _detail);
        private protected override Ink Describe() => Ink.Volume(_size, _lighting, Color);
        private protected override Bounds Extent() => new(Vector3.zero, _size);
    }
}
