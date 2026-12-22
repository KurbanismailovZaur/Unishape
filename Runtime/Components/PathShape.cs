using System;
using UnityEngine;

namespace Unishape
{
    [ExecuteAlways, AddComponentMenu("Unishape/Path")]
    public sealed class PathShape : ShapeDrawer
    {
        [SerializeField] private Vector3[] _points = { new(-0.5f, -0.5f), new(0, 0.5f), new(0.5f, -0.5f) };
        [SerializeField] private bool _closed = true;
        [SerializeField] private bool _filled;
        [SerializeField] private Color _fill = new(0.2f, 0.5f, 1, 0.75f);
        [SerializeField] private Color _stroke = Color.white;
        [SerializeField, Min(0)] private float _thickness = 0.05f;
        [SerializeField] private PolylineJoins _joins = PolylineJoins.Round;
        [SerializeField] private DrawStage _stage = DrawStage.AfterTransparents;
        private PolygonPath _polygon;
        private PolylinePath _line;
        private bool _dirty = true;

        public bool Closed { get => _closed; set => _closed = value; }
        public bool Filled { get => _filled; set => _filled = value; }
        public Color Fill { get => _fill; set => _fill = value; }
        public Color Stroke { get => _stroke; set => _stroke = value; }
        public float Thickness { get => _thickness; set => _thickness = Mathf.Max(0, value); }
        public PolylineJoins Joins { get => _joins; set => _joins = value; }
        public DrawStage Stage { get => _stage; set => _stage = value; }
        public int Count => _points.Length;
        public Vector3 this[int index]
        {
            get => _points[index];
            set
            {
                if (_points[index].Equals(value)) return;
                _points[index] = value;
                _dirty = true;
            }
        }

        public void SetPoints(ReadOnlySpan<Vector3> points)
        {
            if (_points.Length != points.Length)
                _points = new Vector3[points.Length];
            points.CopyTo(_points);
            _dirty = true;
        }

        private void OnValidate() => _dirty = true;

        public override void OnDisable()
        {
            base.OnDisable();
            _polygon?.Dispose();
            _line?.Dispose();
            _polygon = null;
            _line = null;
            _dirty = true;
        }

        public override void DrawFrame(Camera camera)
        {
            if (_dirty)
            {
                _polygon ??= new PolygonPath();
                _line ??= new PolylinePath();
                _polygon.Clear();
                _line.Clear();
                _polygon.AddPoints(_points);
                _line.AddPoints(_points);
                _dirty = false;
            }

            using (Draw.Command(camera, _stage))
            {
                Draw.Matrix = transform.localToWorldMatrix;
                Draw.PolylineGeometry = PolylineGeometry.Flat2D;
                Draw.PolylineJoins = _joins;
                if (_filled)
                    Draw.Polygon(_polygon, _fill);
                if (_thickness > 0)
                    Draw.Polyline(_line, _closed, _thickness, _stroke);
            }
        }
    }
}
