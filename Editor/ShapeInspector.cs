using UnityEditor;
using UnityEngine;

namespace Unishape.Editor
{
    /// <summary>Показывает параметры, которые влияют на выбранную фигуру. Углы в сборке остаются в радианах.</summary>
    [CanEditMultipleObjects, CustomEditor(typeof(ShapeRenderer), true)]
    internal sealed class ShapeInspector : UnityEditor.Editor
    {
        private SerializedProperty Field(string name, string label = null)
        {
            var property = serializedObject.FindProperty(name);
            EditorGUILayout.PropertyField(property, label == null ? null : new GUIContent(label), true);
            return property;
        }

        private void DiscFields()
        {
            var type = Field("_type");
            bool ring = type.hasMultipleDifferentValues || (DiscType)type.intValue is DiscType.Ring or DiscType.Arc;
            Field("_radius");
            if (ring)
                Field("_thickness");
            if (type.hasMultipleDifferentValues || (DiscType)type.intValue is DiscType.Pie or DiscType.Arc)
            {
                Field("_start", "Start (rad)");
                Field("_end", "End (rad)");
                if (ring) Field("_caps");
            }
            if (!ring)
                return;
            var dashed = Field("_useDashes");
            if (dashed.hasMultipleDifferentValues || dashed.boolValue)
            {
                Field("_dashType");
                Field("_dashLength");
                Field("_dashGap");
                Field("_dashOffset");
            }
        }

        private void RectFields()
        {
            var type = Field("_type");
            Field("_pivot");
            Field("_width");
            Field("_height");
            if (type.hasMultipleDifferentValues || (type.intValue & 1) != 0)
                Field("_radius", "Corner Radius");
            if (type.hasMultipleDifferentValues || (type.intValue & 2) != 0)
                Field("_thickness");
        }

        private void IconFields()
        {
            var symbol = Field("_symbol");
            var kind = (Symbol)symbol.intValue;
            Field("_size");
            if (symbol.hasMultipleDifferentValues || kind is Symbol.RegularPolygon or Symbol.Star or Symbol.Flower or Symbol.Gear)
                Field("_points");
            if (symbol.hasMultipleDifferentValues || kind is not (Symbol.Ellipse or Symbol.RegularPolygon or Symbol.Diamond or Symbol.Heart or Symbol.Capsule))
                Field("_ratio");
            Field("_stroke");
        }

        private void PaintFields()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Appearance", EditorStyles.boldLabel);
            Field("_color");
            if (target is SolidShape)
                return;
            if (target is Triangle)
            {
                var mode = Field("_colorMode");
                if (mode.hasMultipleDifferentValues || mode.intValue != 0)
                {
                    Field("_colorB");
                    Field("_colorC");
                    return;
                }
            }

            var gradient = Field("_gradient");
            if (gradient.hasMultipleDifferentValues || gradient.intValue != 0)
                Field("_endColor");
            if (gradient.hasMultipleDifferentValues || (GradientMode)gradient.intValue == GradientMode.FourCorners)
            {
                Field("_topRight");
                Field("_topLeft");
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("Geometry", EditorStyles.boldLabel);
            switch (target)
            {
                case Disc: DiscFields(); break;
                case Rectangle: RectFields(); break;
                case IconShape: IconFields(); break;
                case SolidShape:
                    var solid = Field("_kind");
                    Field("_size");
                    if (solid.hasMultipleDifferentValues || (Solid)solid.intValue is not (Solid.Pyramid or Solid.Cuboid or Solid.Octahedron))
                        Field("_detail");
                    Field("_lighting");
                    break;
                case Line:
                    Field("_start");
                    Field("_end");
                    Field("_caps");
                    Field("_thickness");
                    break;
                case Triangle:
                    Field("_a");
                    Field("_b");
                    Field("_c");
                    Field("_roundness");
                    break;
            }
            PaintFields();
            Field("_blend");
            var queue = serializedObject.FindProperty("_queue");
            queue.isExpanded = EditorGUILayout.Foldout(queue.isExpanded, "Depth and stencil", true);
            if (queue.isExpanded)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    Field("_queue", "Queue (-1 = auto)");
                    Field("_depth");
                    Field("_stencilId", "Stencil ID (URP 0–15, HDRP 0–3)");
                    Field("_stencilTest");
                    Field("_stencilPass");
                }
            }
            serializedObject.ApplyModifiedProperties();
        }

        private void OnSceneGUI()
        {
            using var data = new SerializedObject(target);
            using (new Handles.DrawingScope(((ShapeRenderer)target).transform.localToWorldMatrix))
            {
                if (target is Triangle)
                {
                    EditPoint(data.FindProperty("_a"));
                    EditPoint(data.FindProperty("_b"));
                    EditPoint(data.FindProperty("_c"));
                }
                else if (target is Line)
                {
                    EditPoint(data.FindProperty("_start"));
                    EditPoint(data.FindProperty("_end"));
                }
                else if (target is Disc)
                {
                    var r = data.FindProperty("_radius");
                    EditorGUI.BeginChangeCheck();
                    var point = Handles.Slider(Vector3.right * r.floatValue, Vector3.right,
                        HandleUtility.GetHandleSize(Vector3.zero) * 0.08f, Handles.DotHandleCap, 0f);
                    if (EditorGUI.EndChangeCheck())
                        r.floatValue = Mathf.Max(0, point.x);
                }
            }
            data.ApplyModifiedProperties();
        }

        internal static void EditPoint(SerializedProperty property)
        {
            bool flat = property.propertyType == SerializedPropertyType.Vector2;
            Vector3 p = flat ? (Vector3)property.vector2Value : property.vector3Value;
            EditorGUI.BeginChangeCheck();
            var point = Handles.Slider2D(p, Vector3.forward, Vector3.right, Vector3.up,
                HandleUtility.GetHandleSize(p) * 0.07f, Handles.DotHandleCap, Vector2.zero);
            if (!EditorGUI.EndChangeCheck()) return;
            if (flat) property.vector2Value = point;
            else property.vector3Value = point;
        }
    }

    [CanEditMultipleObjects, CustomEditor(typeof(PathShape))]
    internal sealed class PathInspector : UnityEditor.Editor
    {
        private void OnSceneGUI()
        {
            using var data = new SerializedObject(target);
            using (new Handles.DrawingScope(((PathShape)target).transform.localToWorldMatrix))
            {
                var points = data.FindProperty("_points");
                for (int i = 0; i < points.arraySize; i++)
                    ShapeInspector.EditPoint(points.GetArrayElementAtIndex(i));
            }
            data.ApplyModifiedProperties();
        }
    }
}
