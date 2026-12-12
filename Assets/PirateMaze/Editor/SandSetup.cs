using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает материалы песка из сгенерированных текстур и делает префабы
    /// для сухой и мокрой клетки. Существующие префабы не пересобираются.
    /// </summary>
    public static class SandSetup
    {
        private const string Textures = "Assets/PirateMaze/Resources/Textures/";
        private const string Materials = "Assets/PirateMaze/Materials/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";

        [MenuItem("PirateMaze/Rebuild Sand Materials")]
        public static void Rebuild()
        {
            SetRepeat(Textures + "sand_dry.png");
            SetRepeat(Textures + "sand_wet.png");

            Material dry = MakeMaterial("SandDry", "sand_dry.png");
            Material wet = MakeMaterial("SandWet", "sand_wet.png");

            if (dry != null) AssignToChild("CellSand", "Sand", dry);

            if (wet == null) return;

            DuplicatePrefab("CellSand", "CellSandWet");
            AssignToChild("CellSandWet", "Sand", wet);
            AssignToChild("Beach", "Slope", wet);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: материалы песка собраны");
        }

        private static Material MakeMaterial(string name, string textureFile)
        {
            string path = Materials + name + ".mat";
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + textureFile);

            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            }

            material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);

            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void SetRepeat(string texturePath)
        {
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null) return;
            if (importer.wrapMode == TextureWrapMode.Repeat) return;

            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }

        /// <summary>Меняет материал конкретного дочернего объекта в префабе.</summary>
        private static void AssignToChild(string prefabName, string childName, Material material)
        {
            string path = Prefabs + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform child = root.transform.Find(childName);

            if (child != null)
            {
                var renderer = child.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = material;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void DuplicatePrefab(string from, string to)
        {
            string target = Prefabs + to + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(target) != null) return;

            AssetDatabase.CopyAsset(Prefabs + from + ".prefab", target);
        }
    }
}
