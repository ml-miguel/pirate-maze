using PirateMaze.View;
using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>Добавляет ChestView в префаб сундука, не пересобирая его.</summary>
    public static class ChestSetup
    {
        [MenuItem("PirateMaze/Add Chest View")]
        public static void AddView()
        {
            const string path = "Assets/PirateMaze/Resources/Prefabs/Chest.prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning("PirateMaze: нет Chest.prefab");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);

            if (root.GetComponent<ChestView>() == null) root.AddComponent<ChestView>();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);

            Debug.Log("PirateMaze: ChestView добавлен");
        }
    }
}
