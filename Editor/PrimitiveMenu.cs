using UnityEditor;
using UnityEngine;

namespace Unishape.Editor
{
    internal static class PrimitiveMenu
    {
        [MenuItem("GameObject/Unishape/Rectangle", false, 10)]
        private static void RectangleItem(MenuCommand command) => Create<Rectangle>(command);

        [MenuItem("GameObject/Unishape/Disc", false, 10)]
        private static void DiscItem(MenuCommand command) => Create<Disc>(command);

        [MenuItem("GameObject/Unishape/Triangle", false, 10)]
        private static void TriangleItem(MenuCommand command) => Create<Triangle>(command);

        [MenuItem("GameObject/Unishape/Line", false, 10)]
        private static void LineItem(MenuCommand command) => Create<Line>(command);

        [MenuItem("GameObject/Unishape/Symbol", false, 10)]
        private static void SymbolItem(MenuCommand command) => Create<IconShape>(command);

        [MenuItem("GameObject/Unishape/3D primitive", false, 10)]
        private static void SolidItem(MenuCommand command) => Create<SolidShape>(command);

        [MenuItem("GameObject/Unishape/Path", false, 10)]
        private static void PathItem(MenuCommand command) => Create<PathShape>(command);

        [MenuItem("GameObject/Unishape/Quad", false, 10)]
        private static void QuadItem(MenuCommand command) => Create<Quad>(command);

        [MenuItem("GameObject/Unishape/Image", false, 10)]
        private static void ImageItem(MenuCommand command) => Create<ImageShape>(command);

        private static void Create<T>(MenuCommand command) where T : Component
        {
            var go = new GameObject(typeof(T).Name, typeof(T));
            GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeGameObject = go;
        }

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= ResourcesCache.Reset;
            AssemblyReloadEvents.beforeAssemblyReload += ResourcesCache.Reset;
        }
    }
}
