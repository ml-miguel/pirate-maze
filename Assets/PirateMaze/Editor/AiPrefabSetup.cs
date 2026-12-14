using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает префаб из сгенерированной модели пальмы: два куска (ствол и
    /// крона) с плоскими цветами, масштаб под высоту, низ на нуле.
    /// </summary>
    public static class AiPrefabSetup
    {
        private const string Models = "Assets/PirateMaze/Resources/Models/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";
        private const string Materials = "Assets/PirateMaze/Materials/";

        [MenuItem("PirateMaze/Rebuild AI Palm")]
        public static void Rebuild()
        {
            Material trunk = MakeMaterial("PalmAiTrunk", new Color(0.55f, 0.34f, 0.16f));
            Material crown = MakeMaterial("PalmAiCrown", new Color(0.34f, 0.72f, 0.24f));

            var root = new GameObject("PalmAI");

            AddPart(root.transform, "palm_ai_trunk", trunk);
            AddPart(root.transform, "palm_ai_crown", crown);

            Fit(root, 2.7f);

            string path = Prefabs + "PalmAI.prefab";
            AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: PalmAI собран");
        }

        private static void AddPart(Transform parent, string modelName, Material material)
        {
            string path = Models + modelName + ".obj";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (model == null)
            {
                Debug.LogWarning("PirateMaze: нет модели " + modelName);
                return;
            }

            GameObject instance = Object.Instantiate(model);
            instance.name = modelName;
            instance.transform.SetParent(parent, false);

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
            }
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = Materials + name + ".mat";
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.2f);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);

            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        /// <summary>Масштаб по высоте, низ на нуле, центр по X/Z в нуле.</summary>
        private static void Fit(GameObject root, float targetHeight)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            if (bounds.size.y < 0.0001f) return;

            root.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            root.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }
    }
}
