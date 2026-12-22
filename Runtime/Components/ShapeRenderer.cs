using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    /// <summary>Постоянная фигура. Материал и меш разделяются, цвет и геометрия хранятся в блоке свойств.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public abstract class ShapeRenderer : MonoBehaviour
    {
        [Flags]
        private enum Change { Ink = 1, Bounds = 2, Material = 4, Mesh = 8, All = 15 }

        [SerializeField] private Color _color = Color.white;
        [SerializeField] private GradientMode _gradient;
        [SerializeField] private Color _endColor = Color.white;
        [SerializeField] private Color _topRight = Color.white;
        [SerializeField] private Color _topLeft = Color.white;
        [SerializeField] private BlendMode _blend;
        [SerializeField] private CompareFunction _depth = CompareFunction.LessEqual;
        [SerializeField] private int _queue = -1;
        [SerializeField] private byte _stencilId;
        [SerializeField] private CompareFunction _stencilTest = CompareFunction.Always;
        [SerializeField] private StencilOp _stencilPass = StencilOp.Keep;

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Change _pending = Change.All;
        private int _editDepth;
        private bool _ready;
        private Color _tint = Color.white;
        private Color _linearTint = Color.white;
        private Ink _previous;
        private bool _initialized;
        internal int Revision { get; private set; }

        public Color Color
        {
            get => _color;
            set
            {
                if (_color.Equals(value)) return;
                _color = value;
                if (_ready && _editDepth == 0 && _initialized)
                {
                    Color tint = ResourcesCache.Linear ? value.linear * _linearTint : value * _tint;
                    _previous.A = tint;
                    _block.SetVector(Keys.A, tint);
                    _renderer.SetPropertyBlock(_block);
                    Revision++;
                }
                else
                    Mark(Change.Ink);
            }
        }

        public Paint Fill
        {
            get => _gradient switch
            {
                GradientMode.Horizontal => Paint.Horizontal(_color, _endColor),
                GradientMode.Vertical => Paint.Vertical(_color, _endColor),
                GradientMode.Radial => Paint.Radial(_color, _endColor),
                GradientMode.Angular => Paint.Angular(_color, _endColor),
                GradientMode.FourCorners => Paint.Corners(_color, _endColor, _topRight, _topLeft),
                _ => _color
            };
            set
            {
                _gradient = value.Mode;
                _color = value.A;
                _endColor = value.B;
                _topRight = value.C;
                _topLeft = value.D;
                Mark(Change.Ink);
            }
        }

        public BlendMode BlendMode
        {
            get => _blend;
            set { if (_blend != value) { _blend = value; Mark(Change.Material); } }
        }

        public CompareFunction ZTest
        {
            get => _depth;
            set { if (_depth != value) { _depth = value; Mark(Change.Material); } }
        }

        public int RenderQueue
        {
            get => _queue;
            set { if (_queue != value) { _queue = value; Mark(Change.Material); } }
        }

        public int SortingOrder
        {
            get => Target.sortingOrder;
            set => Target.sortingOrder = value;
        }

        public int SortingLayerID
        {
            get => Target.sortingLayerID;
            set => Target.sortingLayerID = value;
        }

        private MeshRenderer Target => _renderer ? _renderer : _renderer = GetComponent<MeshRenderer>();

        public readonly struct Edit : IDisposable
        {
            private readonly ShapeRenderer _owner;
            private readonly int _level;
            internal Edit(ShapeRenderer owner)
            {
                _owner = owner;
                _level = ++owner._editDepth;
            }

            public void Dispose()
            {
                if (ReferenceEquals(_owner, null) || _owner._editDepth != _level)
                    throw new InvalidOperationException("Close edits in reverse order, once per BeginUpdate.");
                if (--_owner._editDepth == 0)
                    _owner.Apply();
            }
        }

        /// <summary>Объединяет изменения до закрытия внешнего блока using. Без выделения памяти.</summary>
        public Edit BeginUpdate() => new(this);

        public void SetStencil(byte reference, CompareFunction compare, StencilOp pass = StencilOp.Keep)
        {
            _stencilId = reference;
            _stencilTest = compare;
            _stencilPass = pass;
            Mark(Change.Material);
        }

        private protected abstract Ink Describe();
        private protected abstract Bounds Extent();
        private protected virtual Mesh Geometry() => ResourcesCache.Plane;

        private protected void Changed(bool bounds = true) => Mark(bounds ? Change.Ink | Change.Bounds : Change.Ink);
        private protected void MeshChanged() => Mark(Change.Ink | Change.Mesh | Change.Bounds);

        private protected void Positive(ref float field, float value, bool bounds = true)
        {
            value = Mathf.Max(0, value);
            if (value == field)
                return;
            field = value;
            Changed(bounds);
        }

        // При анимации размера меняется только один вектор. Не пересчитываем градиент и материал.
        private protected void Reshape(Vector4 shape, bool bounds)
        {
            if (!_ready || _editDepth != 0 || !_initialized)
            {
                Changed(bounds);
                return;
            }

            _previous.Shape = shape;
            _block.SetVector(Keys.Shape, shape);
            _renderer.SetPropertyBlock(_block);
            if (bounds)
                _renderer.localBounds = Extent();
            Revision++;
        }

        private void Mark(Change flags)
        {
            _pending |= flags;
            if (_editDepth == 0 && _ready)
                Apply();
        }

        private void Apply()
        {
            if (!_ready || _pending == 0)
                return;
            if ((_pending & Change.Mesh) != 0)
                _filter.sharedMesh = Geometry();
            if ((_pending & Change.Material) != 0)
                _renderer.sharedMaterial = ResourcesCache.Get(new Surface(_blend, _depth, _queue, _stencilId, _stencilTest, _stencilPass), this is SolidShape);
            if ((_pending & Change.Ink) != 0)
            {
                var data = Describe();
                if (!_tint.Equals(Color.white))
                {
                    Vector4 tint = ResourcesCache.Linear ? _linearTint : _tint;
                    data.A = Vector4.Scale(data.A, tint);
                    data.B = Vector4.Scale(data.B, tint);
                    data.C = Vector4.Scale(data.C, tint);
                    data.D = Vector4.Scale(data.D, tint);
                }
                if (!_initialized || !_previous.Shape.Equals(data.Shape)) _block.SetVector(Keys.Shape, data.Shape);
                if (this is not SolidShape && (!_initialized || !_previous.Options.Equals(data.Options)))
                    _block.SetVector(Keys.Options, data.Options);
                if (!_previous.Offset.Equals(data.Offset)) _block.SetVector(Keys.Offset, data.Offset);
                if (!_initialized || !_previous.A.Equals(data.A)) _block.SetVector(Keys.A, data.A);
                if (!_previous.B.Equals(data.B)) _block.SetVector(Keys.B, data.B);
                if (!_previous.C.Equals(data.C)) _block.SetVector(Keys.C, data.C);
                if (!_previous.D.Equals(data.D)) _block.SetVector(Keys.D, data.D);
                _previous = data;
                _initialized = true;
                _renderer.SetPropertyBlock(_block);
            }
            if ((_pending & Change.Bounds) != 0)
                _renderer.localBounds = Extent();
            _pending = 0;
            Revision++;
        }

        internal void RefreshTint()
        {
            Color tint = Color.white;
            for (var parent = transform; parent; parent = parent.parent)
                if (parent.TryGetComponent<ShapeGroup>(out var group) && group.isActiveAndEnabled)
                    tint *= group.Tint;
            if (tint.Equals(_tint))
                return;
            _tint = tint;
            _linearTint = tint.linear;
            Changed(false);
        }

        private void OnTransformParentChanged() => RefreshTint();

        private void OnEnable()
        {
            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _block ??= new MaterialPropertyBlock();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.enabled = true;
            RefreshTint();
            _ready = true;
            Mark(Change.All);
        }

        private void OnDisable()
        {
            _ready = false;
            if (_renderer)
                _renderer.enabled = false;
        }

        private void OnDidApplyAnimationProperties() => Mark(Change.All);

#if UNITY_EDITOR
        private void OnValidate()
        {
            // OnValidate может вызываться из потока загрузки.
            UnityEditor.EditorApplication.delayCall -= RefreshInspector;
            UnityEditor.EditorApplication.delayCall += RefreshInspector;
        }

        private void RefreshInspector()
        {
            if (this && isActiveAndEnabled && gameObject.scene.IsValid())
                Mark(Change.All);
        }
#endif
    }
}
