using System;
using TMPro;
using UnityEngine;

namespace Unishape
{
    /// <summary>Переиспользуемая надпись. Шрифт и его атлас остаются собственностью проекта.</summary>
    public sealed class Label : IDisposable
    {
        private readonly TextMeshPro _text;
        private string _value;
        private Color _color = Color.white;
        private float _size;
        private bool _dirty = true;
        private bool _disposed;

        public string Value
        {
            get => _value;
            set { if (_value != value) { _value = value ?? string.Empty; _dirty = true; } }
        }

        public float Size
        {
            get => _size;
            set { if (_size != value) { _size = Mathf.Max(0.001f, value); _dirty = true; } }
        }

        public Color Color
        {
            get => _color;
            set { if (!_color.Equals(value)) { _color = value; _dirty = true; } }
        }

        public Label(TMP_FontAsset font, string value, float size)
        {
            if (!font)
                throw new ArgumentNullException(nameof(font));

            var go = new GameObject("Unishape label", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
            go.SetActive(false);
            _text = go.AddComponent<TextMeshPro>();
            _text.font = font;
            _text.alignment = TextAlignmentOptions.Center;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            _text.richText = true;
            _text.rectTransform.sizeDelta = new Vector2(100, 100);
            go.SetActive(true);
            _text.renderer.forceRenderingOff = true;
            Value = value;
            Size = size;
        }

        /// <summary>Вызывать внутри Draw.Command. Меняйте текст до первой отправки текущей камеры.</summary>
        public void DrawAt(Vector3 center, Quaternion rotation)
        {
            if (_disposed || !_text)
                throw new ObjectDisposedException(nameof(Label));
            if (string.IsNullOrEmpty(_value)) return;
            if (_dirty)
            {
                _text.text = _value;
                _text.color = _color;
                _text.fontSize = _size * 10;
                _text.ForceMeshUpdate(true);
                foreach (var renderer in _text.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.forceRenderingOff = true;
                _dirty = false;
            }
            var matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
            var info = _text.textInfo;
            for (int i = 0; i < info.materialCount; i++)
            {
                var part = info.meshInfo[i];
                if (part.mesh && part.material && part.vertexCount > 0)
                    Draw.CustomMesh(part.mesh, part.material, matrix);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_text)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(_text.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(_text.gameObject);
            }
            _disposed = true;
        }
    }
}
