using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unishape
{
    /// <summary>Запись команд главного потока для одной камеры. Состояние восстанавливается при выходе из области.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class Draw
    {
        private struct State
        {
            internal Matrix4x4 Matrix;
            internal Surface Surface;
            internal Color Tint;
            internal bool Tinted, Transformed;
            internal bool UseDashes;
            internal DashStyle Dash;
            internal ThicknessSpace Space;
            internal LineEndCap Cap;
            internal LineGeometry Line;
            internal PolylineGeometry Polyline;
            internal PolylineJoins Join;
        }

        private struct Context
        {
            internal Camera Camera;
            internal DrawStage Stage;
            internal Layer Layer;
            internal Vector3 Forward;
            internal Mesh Plane, SolidMesh;
            internal Solid SolidKind;
            internal int Detail;
            internal float Pixel;
            internal int MatrixDepth;
            internal int StyleDepth;
            internal int Id;
        }

        private static readonly Stack<(Context, State)> _scopes = new();
        private static readonly Stack<Matrix4x4> _matrices = new();
        private static readonly Stack<State> _styles = new();
        private static State _state;
        private static Context _context;
        private static int _next;

        public static Matrix4x4 Matrix
        {
            get => _state.Matrix;
            set { _state.Matrix = value; _state.Transformed = !value.Equals(Matrix4x4.identity); }
        }
        public static Color Tint
        {
            get => _state.Tint;
            set { _state.Tint = value; _state.Tinted = !value.Equals(Color.white); }
        }
        public static LineGeometry LineGeometry { get => _state.Line; set => _state.Line = value; }
        public static LineEndCap LineEndCaps { get => _state.Cap; set => _state.Cap = value; }
        public static PolylineGeometry PolylineGeometry { get => _state.Polyline; set => _state.Polyline = value; }
        public static PolylineJoins PolylineJoins { get => _state.Join; set => _state.Join = value; }
        public static ThicknessSpace ThicknessSpace { get => _state.Space; set => _state.Space = value; }
        public static bool UseDashes { get => _state.UseDashes; set => _state.UseDashes = value; }
        public static DashStyle DashStyle { get => _state.Dash; set => _state.Dash = value; }
        public static BlendMode BlendMode
        {
            get => _state.Surface.Blend;
            set
            {
                ref var s = ref _state.Surface;
                s = new Surface(value, s.Depth, s.Queue, s.Stencil, s.StencilTest, s.StencilPass);
            }
        }

        public static CompareFunction ZTest
        {
            get => _state.Surface.Depth;
            set
            {
                ref var s = ref _state.Surface;
                s = new Surface(s.Blend, value, s.Queue, s.Stencil, s.StencilTest, s.StencilPass);
            }
        }

        static Draw() => ResetAllDrawStates();

        internal static void Restart()
        {
            _scopes.Clear();
            _matrices.Clear();
            _styles.Clear();
            _context = default;
            ResetAllDrawStates();
        }

        public static void SetStencil(byte reference, CompareFunction compare, StencilOp pass = StencilOp.Keep)
        {
            ref var s = ref _state.Surface;
            s = new Surface(s.Blend, s.Depth, s.Queue, reference, compare, pass);
        }

        public static void ResetAllDrawStates()
        {
            _state = new State
            {
                Matrix = Matrix4x4.identity,
                Tint = Color.white,
                Surface = new Surface(BlendMode.Transparent, CompareFunction.LessEqual),
                Line = LineGeometry.Billboard,
                Cap = LineEndCap.Round,
                Polyline = PolylineGeometry.Billboard,
                Join = PolylineJoins.Round,
                Dash = new DashStyle(0.15f, 0.1f)
            };
        }

        public readonly struct SavedMatrix : IDisposable
        {
            private readonly int _depth;
            internal SavedMatrix(int depth) => _depth = depth;
            public void Dispose()
            {
                if (_matrices.Count != _depth)
                    throw new InvalidOperationException("Close matrix scopes in reverse order.");
                PopMatrix();
            }
        }

        public static SavedMatrix MatrixScope
        {
            get
            {
                PushMatrix();
                return new SavedMatrix(_matrices.Count);
            }
        }

        public static void PushMatrix() => _matrices.Push(_state.Matrix);
        public static void PopMatrix()
        {
            if (_matrices.Count <= _context.MatrixDepth)
                throw new InvalidOperationException("No saved matrix in the current scope.");
            Matrix = _matrices.Pop();
        }

        public static void Push() => _styles.Push(_state);
        public static void Pop()
        {
            if (_styles.Count <= _context.StyleDepth)
                throw new InvalidOperationException("No saved style in the current scope.");
            _state = _styles.Pop();
        }

        public readonly struct Scope : IDisposable
        {
            private readonly int _id;
            internal Scope(int id) => _id = id;
            public void Dispose()
            {
                if (_context.Id != _id || _id == 0)
                    throw new InvalidOperationException("Close drawing scopes once, in reverse order.");
                while (_matrices.Count > _context.MatrixDepth)
                    _matrices.Pop();
                while (_styles.Count > _context.StyleDepth)
                    _styles.Pop();
                (_context, _state) = _scopes.Pop();
            }
        }

        /// <summary>Откройте блок через using. Вложенные блоки наследуют стиль и имеют собственную камеру.</summary>
        public static Scope Command(Camera camera, DrawStage stage = DrawStage.AfterTransparents)
        {
            if (!camera)
                throw new ArgumentNullException(nameof(camera));
            _scopes.Push((_context, _state));
            _context = new Context
            {
                Camera = camera, Stage = stage, Forward = camera.transform.forward,
                MatrixDepth = _matrices.Count, StyleDepth = _styles.Count, Id = ++_next
            };
            return new Scope(_next);
        }

        private static Layer Current()
        {
            if (_context.Id == 0)
                throw new InvalidOperationException("Open a Draw.Command(camera) scope before drawing.");
            return _context.Layer ??= FrameQueue.For(_context.Camera, _context.Stage);
        }

        private static float Width(float value, Vector3 center, bool local = true)
        {
            if (_state.Space == ThicknessSpace.Meters)
                return value;
            var camera = _context.Camera;
            if (!camera)
                throw new InvalidOperationException("A camera is required for screen units.");
            if (local && _state.Transformed)
                value /= Mathf.Max(1e-7f, ((Vector3)_state.Matrix.GetColumn(0)).magnitude);
            float height = Mathf.Max(1, camera.pixelHeight);
            if (_state.Space == ThicknessSpace.ShortSidePercent)
                value *= 0.01f * Mathf.Min(height, camera.pixelWidth);
            if (camera.orthographic)
            {
                if (_context.Pixel == 0)
                    _context.Pixel = 2 * camera.orthographicSize / height;
                return value * _context.Pixel;
            }

            return value * 2 * Mathf.Abs(Vector3.Dot(center - camera.transform.position, _context.Forward)) /
                (height * Mathf.Abs(camera.projectionMatrix.m11));
        }

        private static void Emit(in Matrix4x4 transform, in Ink ink, Mesh mesh = null, Texture texture = null)
        {
            if (ReferenceEquals(mesh, null))
                mesh = _context.Plane ??= ResourcesCache.Plane;
            Current().Append(mesh, _state.Surface, texture, transform, ink);
        }

        private static Matrix4x4 At(Vector3 center)
        {
            var m = _state.Matrix;
            var p = _state.Transformed ? m.MultiplyPoint3x4(center) : center;
            m.m03 = p.x;
            m.m13 = p.y;
            m.m23 = p.z;
            return m;
        }

        private static Matrix4x4 At(Vector3 center, Quaternion rotation)
        {
            var local = Matrix4x4.TRS(center, rotation, Vector3.one);
            return _state.Transformed ? _state.Matrix * local : local;
        }

        private static Paint Brush(in Paint paint) => _state.Tinted ? paint.Tint(_state.Tint) : paint;

        internal static Matrix4x4 Basis(Vector3 origin, Vector3 x, Vector3 y, Vector3 z) =>
            new(new Vector4(x.x, x.y, x.z, 0), new Vector4(y.x, y.y, y.z, 0),
                new Vector4(z.x, z.y, z.z, 0), new Vector4(origin.x, origin.y, origin.z, 1));
    }
}
