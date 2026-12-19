using System;
using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает префабы из сгенерированных моделей: куски с плоскими цветами,
    /// масштаб под высоту, низ на нуле. Каждый префаб — один объект, готовый
    /// к постановке в мир.
    /// </summary>
    public static class AiPrefabSetup
    {
        private const string Models = "Assets/PirateMaze/Resources/Models/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";
        private const string Materials = "Assets/PirateMaze/Materials/";

        [MenuItem("PirateMaze/Rebuild AI Prefabs")]
        public static void RebuildAll()
        {
            Material leaf = MakeMaterial("AiLeaf", new Color(0.34f, 0.72f, 0.24f));
            Material leafDark = MakeMaterial("AiLeafDark", new Color(0.24f, 0.55f, 0.20f));
            Material trunk = MakeMaterial("AiTrunk", new Color(0.55f, 0.34f, 0.16f));
            Material rock = MakeMaterial("AiRock", new Color(0.78f, 0.72f, 0.62f));
            Material wood = MakeMaterial("AiWood", new Color(0.55f, 0.35f, 0.18f));

            Build("PalmAI", 2.7f, Part("palm_ai_trunk", trunk), Part("palm_ai_crown", leaf));
            Build("PalmB", 2.4f, Part("ai_palm_b_base", trunk), Part("ai_palm_b_top", leafDark));
            Build("BushAI", 1.2f, Part("ai_bush_base", trunk), Part("ai_bush_top", leaf));
            Build("FernAI", 1.0f, Part("ai_fern", leafDark));
            Build("RockBigAI", 2.4f, Part("ai_rock_big", rock));
            Build("RockSmallAI", 0.9f, Part("ai_rock_small", rock));
            Build("ChestAI", 0.75f, Part("ai_chest", wood));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: AI-префабы собраны");
        }

        [MenuItem("PirateMaze/Rebuild AI Palm")]
        public static void Rebuild()
        {
            Material leaf = MakeMaterial("AiLeaf", new Color(0.34f, 0.72f, 0.24f));
            Material trunk = MakeMaterial("AiTrunk", new Color(0.55f, 0.34f, 0.16f));

            Build("PalmAI", 2.7f, Part("palm_ai_trunk", trunk), Part("palm_ai_crown", leaf));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static Tuple<string, Material> Part(string modelName, Material material)
        {
            return Tuple.Create(modelName, material);
        }

        private static void Build(string prefabName, float height, params Tuple<string, Material>[] parts)
        {
            var root = new GameObject(prefabName);

            foreach (var part in parts)
            {
                if (!AddPart(root.transform, part.Item1, part.Item2))
                {
                    Debug.LogWarning("PirateMaze: не собрал " + prefabName + ", нет " + part.Item1);
                    UnityEngine.Object.DestroyImmediate(root);
                    return;
                }
            }

            Fit(root, height);

            string path = Prefabs + prefabName + ".prefab";
            AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static bool AddPart(Transform parent, string modelName, Material material)
        {
            string path = Models + modelName + ".obj";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (model == null) return false;

            GameObject instance = UnityEngine.Object.Instantiate(model);
            instance.name = modelName;
            instance.transform.SetParent(parent, false);

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
            }

            return true;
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
