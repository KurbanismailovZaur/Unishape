using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Unishape;
using Timer = System.Diagnostics.Stopwatch;

/// <summary>Пример для пустой сцены в отдельной сборке. Папку для результатов задаёт --output=.</summary>
public sealed class UnishapeBenchmark : MonoBehaviour
{
    private enum Workload { Color, Resize, Discs, Lines, Mixed, Paths, Spheres }

    private const int Warmup = 60;
    private const int Frames = 180;
    private const int Rounds = 4;
    private const float Step = 0.045f;
    private readonly Rectangle[] _panels = new Rectangle[192];
    private readonly Vector3[] _grid = new Vector3[256];
    private readonly StringBuilder _csv = new(450000);
    private readonly PolygonPath _area = new();
    private readonly PolylinePath _outline = new();
    private readonly Color _cool = new(0.13f, 0.8f, 0.95f);
    private readonly Color _warm = new(1, 0.35f, 0.18f);
    private GameObject _container;
    private Camera _camera;
    private RenderTexture _target;
    private Texture2D _pixel;
    private string _output;
    private Workload _work;
    private int _round;
    private int _frame;

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Application.runInBackground = true;
        _output = Path.Combine(Application.persistentDataPath, "Unishape-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        foreach (var arg in Environment.GetCommandLineArgs())
            if (arg.StartsWith("--output=", StringComparison.Ordinal))
                _output = arg.Substring(9);
        if (Directory.Exists(_output) && Directory.GetFileSystemEntries(_output).Length != 0)
        {
            Debug.LogError("Choose an empty output directory.");
            enabled = false;
            Application.Quit(1);
            return;
        }

        Directory.CreateDirectory(_output);
        File.WriteAllText(Path.Combine(_output, "machine.txt"),
            $"{Application.unityVersion} | {GraphicsSettings.currentRenderPipeline.GetType().Name} | " +
            $"{SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | " +
            $"{SystemInfo.graphicsDeviceType} | {QualitySettings.activeColorSpace}");
        _csv.AppendLine("case,round,frame,update_ms,render_ms,readback_ms");
        _camera = gameObject.AddComponent<Camera>();
        _camera.enabled = false;
        _camera.orthographic = true;
        _camera.orthographicSize = 4;
        _camera.allowMSAA = false;
        _camera.transform.position = new Vector3(0, 0, -10);
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = Color.black;
        _target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        _camera.targetTexture = _target;
        _pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        _container = new GameObject("Panels");
        for (int i = 0; i < _panels.Length; i++)
        {
            var obj = new GameObject("Panel");
            obj.transform.SetParent(_container.transform, false);
            obj.transform.position = new Vector3((i % 16 - 7.5f) * 0.81f, (i / 16 - 5.5f) * 0.62f);
            var panel = _panels[i] = obj.AddComponent<Rectangle>();
            panel.Type = Rectangle.RectangleType.RoundedBorder;
            panel.CornerRadius = 0.10f;
        }
        for (int i = 0; i < _grid.Length; i++)
            _grid[i] = new Vector3((i % 32 - 15.5f) * 0.42f, (i / 32 - 3.5f) * 0.88f);

        for (int i = 0; i < 48; i++)
        {
            float angle = 2 * Mathf.PI * i / 48;
            float radius = 0.45f + 0.11f * Mathf.Cos(6 * angle);
            var point = radius * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            _area.AddPoint(point);
            _outline.AddPoint(point);
        }
        Prepare();
    }

    private void Prepare()
    {
        _frame = -Warmup;
        _container.SetActive(_work <= Workload.Resize);
        if (_work != Workload.Color) return;
        foreach (var panel in _panels)
        {
            panel.Size = Vector2.one * 0.48f;
            panel.Thickness = 0.075f;
        }
    }

    private void UpdatePanels(float t)
    {
        for (int i = 0; i < _panels.Length; i++)
        {
            float phase = Mathf.Sin(t + i) * 0.5f + 0.5f;
            var panel = _panels[i];
            var color = Color.Lerp(_cool, _warm, phase);
            if (_work == Workload.Color)
                panel.Color = color;
            else
            {
                using var change = panel.BeginUpdate();
                panel.Size = new Vector2(0.42f + 0.11f * phase, 0.32f + 0.17f * phase);
                panel.Thickness = 0.04f + 0.035f * phase;
                panel.Color = color;
            }
        }
    }

    private void Submit(float t)
    {
        using var scope = Draw.Command(_camera);
        if (_work == Workload.Paths)
        {
            Draw.PolylineGeometry = PolylineGeometry.Flat2D;
            Draw.PolylineJoins = PolylineJoins.Round;
            var rotation = Quaternion.Euler(0, 0, t * 10);
            for (int i = 0; i < 48; i++)
            {
                var point = new Vector3((i % 8 - 3.5f) * 1.65f, (i / 8 - 2.5f) * 1.25f);
                Draw.Matrix = Matrix4x4.TRS(point, rotation, Vector3.one);
                Draw.Polygon(_area, _cool);
                Draw.Polyline(_outline, true, 0.035f, _warm);
            }
            return;
        }

        Draw.LineGeometry = LineGeometry.Flat2D;
        Draw.LineEndCaps = LineEndCap.Round;
        for (int i = 0; i < _grid.Length; i++)
        {
            var point = _grid[i];
            float phase = Mathf.Sin(t + i) * 0.5f + 0.5f;
            float r = 0.125f + phase * 0.045f;
            var color = Color.Lerp(_cool, _warm, phase);
            switch (_work)
            {
                case Workload.Discs:
                    Draw.Disc(point, r, color);
                    break;
                case Workload.Lines:
                    Draw.Line(point - Vector3.right * r, point + Vector3.right * r, 0.06f, color);
                    break;
                case Workload.Spheres:
                    Draw.Sphere(point, r, color, 24);
                    break;
                case Workload.Mixed:
                    switch (i % 5)
                    {
                        case 0: Draw.Ring(point, r, 0.055f, color); break;
                        case 1: Draw.Disc(point, r, color); break;
                        case 2: Draw.Rectangle(point, new Vector2(0.32f, 0.36f), 0.065f, color); break;
                        case 3: Draw.Line(point - Vector3.right * r, point + Vector3.right * r, 0.06f, color); break;
                        case 4: Draw.Arc(point, r, 0.045f, t, t + 4.5f, ArcEndCap.Round, color); break;
                    }
                    break;
            }
        }
    }

    private static string TimeMs(long start, long end) =>
        ((end - start) * 1000.0 / Timer.Frequency).ToString("F6", CultureInfo.InvariantCulture);

    private void RecordFrame()
    {
        float t = _frame * Step;
        long start = Timer.GetTimestamp();
        if (_work <= Workload.Resize) UpdatePanels(t);
        else Submit(t);
        long updated = Timer.GetTimestamp();
        _camera.Render();
        long rendered = Timer.GetTimestamp();
        var previous = RenderTexture.active;
        long end;
        try
        {
            RenderTexture.active = _target;
            _pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            end = Timer.GetTimestamp();
            if (_frame == -30 && _round == 0)
                SaveCapture();
        }
        finally
        {
            RenderTexture.active = previous;
        }
        if (_frame < 0) return;
        _csv.Append(_work).Append(',').Append(_round).Append(',').Append(_frame).Append(',')
            .Append(TimeMs(start, updated)).Append(',').Append(TimeMs(start, rendered)).Append(',')
            .Append(TimeMs(start, end)).AppendLine();
    }

    private void SaveCapture()
    {
        var image = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
        try
        {
            image.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0, false);
            int visible = 0;
            foreach (var pixel in image.GetPixels32())
                if (pixel.r > 128 || pixel.g > 128 || pixel.b > 128)
                    visible++;
            if (visible < 1000)
                throw new InvalidOperationException($"Check the render setup for {_work}.");
            File.WriteAllBytes(Path.Combine(_output, _work + ".png"), image.EncodeToPNG());
            File.AppendAllText(Path.Combine(_output, "pixels.csv"), $"{_work},{visible}\n");
        }
        finally
        {
            Destroy(image);
        }
    }

    private void Update()
    {
        try
        {
            RecordFrame();
            if (++_frame < Frames) return;
            if (_work == Workload.Spheres)
            {
                if (++_round == Rounds)
                {
                    File.WriteAllText(Path.Combine(_output, "samples.csv"), _csv.ToString());
                    enabled = false;
                    Application.Quit(0);
                    return;
                }
                _work = Workload.Color;
            }
            else
                _work++;
            Prepare();
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(_output, "error.txt"), exception.ToString());
            enabled = false;
            Application.Quit(2);
        }
    }

    private void OnDestroy()
    {
        _area.Dispose();
        _outline.Dispose();
        if (_camera) _camera.targetTexture = null;
        if (_target) Destroy(_target);
        if (_pixel) Destroy(_pixel);
        if (_container) Destroy(_container);
    }
}
