using System.Collections.Generic;
using UnityEngine;

namespace Unishape
{
    /// <summary>Умножает цвет постоянных MeshRenderer-фигур в иерархии. Вложенные группы перемножаются.</summary>
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Unishape/Tint group")]
    public sealed class ShapeGroup : MonoBehaviour
    {
        [SerializeField] private Color _tint = Color.white;
        private readonly List<ShapeRenderer> _members = new();
        public Color Tint
        {
            get => _tint;
            set
            {
                if (_tint.Equals(value)) return;
                _tint = value;
                Refresh();
            }
        }

        private void OnEnable() => Refresh();
        private void OnDisable() => Refresh();
        private void OnTransformChildrenChanged() => Refresh();
        private void OnDidApplyAnimationProperties() => Refresh();

#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= Refresh;
            UnityEditor.EditorApplication.delayCall += Refresh;
        }
#endif

        public void Refresh()
        {
            if (!this)
                return;
            GetComponentsInChildren(true, _members);
            foreach (var shape in _members)
                if (shape)
                    shape.RefreshTint();
            _members.Clear();
        }
    }
}
