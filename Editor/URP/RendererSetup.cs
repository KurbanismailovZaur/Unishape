using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unishape.Editor
{
    /// <summary>Добавляет проход только к выбранному ассету Renderer Data.</summary>
    public static class RendererSetup
    {
        private const string Menu = "Tools/Unishape/Add to selected URP renderer";

        [MenuItem(Menu, true)]
        private static bool CanInstall() => Selection.activeObject is ScriptableRendererData;

        [MenuItem(Menu)]
        private static void InstallSelection()
        {
            Install((ScriptableRendererData)Selection.activeObject);
            AssetDatabase.SaveAssets();
        }

        public static UnishapeRendererFeature Install(ScriptableRendererData renderer)
        {
            if (!renderer || !AssetDatabase.Contains(renderer))
                throw new ArgumentException("Select a saved renderer asset.", nameof(renderer));

            foreach (var current in renderer.rendererFeatures)
                if (current is UnishapeRendererFeature installed)
                    return installed;

            var feature = ScriptableObject.CreateInstance<UnishapeRendererFeature>();
            feature.name = "Unishape";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            Undo.RegisterCreatedObjectUndo(feature, "Add Unishape");
            var data = new SerializedObject(renderer);
            var features = data.FindProperty("m_RendererFeatures");
            var keys = data.FindProperty("m_RendererFeatureMap");
            int index = features.arraySize++;
            features.GetArrayElementAtIndex(index).objectReferenceValue = feature;
            keys.arraySize = features.arraySize;
            for (int i = 0; i <= index; i++)
            {
                var obj = features.GetArrayElementAtIndex(i).objectReferenceValue;
                if (obj && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id))
                    keys.GetArrayElementAtIndex(i).longValue = id;
            }
            data.ApplyModifiedProperties();
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            return feature;
        }
    }
}
