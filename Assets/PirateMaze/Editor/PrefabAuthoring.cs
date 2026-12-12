using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает префабы и материалы из моделей паков. Запуск: меню PirateMaze/Rebuild Prefabs
    /// или через CLI: PrefabAuthoring.Rebuild().
    /// </summary>
    public static class PrefabAuthoring
    {
        private const string Models = "Assets/PirateMaze/Resources/Models/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";
        private const string Materials = "Assets/PirateMaze/Materials/";

        [MenuItem("PirateMaze/Rebuild Prefabs")]
        public static void Rebuild()
        {
            EnsureFolder("Assets/PirateMaze", "Materials");
            EnsureFolder("Assets/PirateMaze", "Resources");
            EnsureFolder("Assets/PirateMaze/Resources", "Prefabs");

            Material sand = CreateSand();
            Material dirt = CreateFlat("Dirt", new Color(0.48f, 0.40f, 0.30f));
            Material water = CreateFlat("Water", new Color(0.16f, 0.42f, 0.56f));
            Material gold = CreateFlat("Gold", new Color(1f, 0.82f, 0.25f));
            Material foam = CreateFlat("Foam", new Color(0.95f, 0.97f, 1f));

            BuildBeach(sand, foam);

            BuildCellSand(sand);
            BuildCellThicket();
            BuildHedge();
            BuildPirate();
            BuildCharacter("Goblin", "goblin", "MonsterGoblin");
            BuildCharacter("Skeleton", "skeleton", "MonsterSkeleton");
            BuildChest();
            BuildCoin(gold);
            BuildSea(water);

            BuildSingle("Pebble", "rock", 0.5f);
            BuildSingle("Bush", "bush", 1.0f);
            BuildSingle("Palm", "palm", 2.4f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: префабы пересобраны");
        }

        // ---------- материалы ----------

        private static Material CreateSand()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = "Sand";

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PirateMaze/Resources/Textures/sand.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PirateMaze/Resources/Textures/sand_normal.png");

            if (albedo != null)
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            }

            material.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.78f));

            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
                material.EnableKeyword("_NORMALMAP");
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 0.45f);
            }

            return SaveMaterial(material, "Sand");
        }

        private static Material CreateFlat(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);

            return SaveMaterial(material, name);
        }

        private static Material SaveMaterial(Material material, string name)
        {
            string path = Materials + name + ".mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        // ---------- клетки ----------

        private static void BuildCellSand(Material sand)
        {
            var root = new GameObject("CellSand");

            var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = "Sand";
            tile.transform.SetParent(root.transform, false);
            tile.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            tile.transform.localScale = new Vector3(3.45f, 0.2f, 3.45f);
            tile.GetComponent<Renderer>().sharedMaterial = sand;

            Save(root, "CellSand");
        }

        private static void BuildCellThicket()
        {
            var root = new GameObject("CellThicket");

            AddFitted(root.transform, "palm", new Vector3(0.55f, 0f, 0.55f), 2.6f, 0f);
            AddFitted(root.transform, "rock", new Vector3(-0.6f, 0f, 0.5f), 1.3f, 40f);
            AddFitted(root.transform, "bush", new Vector3(0.4f, 0f, -0.6f), 0.9f, 90f);
            AddFitted(root.transform, "bush", new Vector3(-0.5f, 0f, -0.7f), 0.8f, 200f);

            Save(root, "CellThicket");
        }

        /// <summary>Стенка между двумя проходимыми, но несвязанными клетками: плотный ряд пальм.</summary>
        private static void BuildHedge()
        {
            var root = new GameObject("Hedge");

            AddFitted(root.transform, "palms_triple", new Vector3(-1.05f, 0f, 0f), 2.3f, 15f);
            AddFitted(root.transform, "palm_desert", new Vector3(0f, 0f, 0.1f), 2.5f, 75f);
            AddFitted(root.transform, "palm_oasis", new Vector3(1.05f, 0f, -0.1f), 2.2f, 200f);
            AddFitted(root.transform, "bush", new Vector3(0.35f, 0f, -0.45f), 0.9f, 110f);
            AddFitted(root.transform, "bush", new Vector3(-0.4f, 0f, 0.45f), 0.8f, 20f);

            Save(root, "Hedge");
        }

        // ---------- персонажи ----------

        private static void BuildPirate()
        {
            var root = new GameObject("Pirate");

            GameObject model = AddModel(root.transform, "pirate", 1.6f);

            if (model != null)
            {
                Transform head = FindBone(model, "Head");
                if (head != null) AttachToBone(head, "hat", 0.45f, 0.6f);
            }

            Save(root, "Pirate");
        }

        private static void BuildCharacter(string modelName, string resourceName, string prefabName)
        {
            var root = new GameObject(prefabName);
            AddModel(root.transform, resourceName, 1.35f);
            Save(root, prefabName);
            modelName.ToString();
        }

        private static void BuildChest()
        {
            var root = new GameObject("Chest");

            var chest = AddModel(root.transform, "chest", 0.7f);
            if (chest != null) AddModel(root.transform, "chest_lid", 0.72f, new Vector3(0f, 0.42f, 0f));

            Save(root, "Chest");
        }

        private static void BuildCoin(Material gold)
        {
            var root = new GameObject("Coin");

            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "Coin";
            coin.transform.SetParent(root.transform, false);
            coin.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            coin.transform.localScale = new Vector3(0.26f, 0.03f, 0.26f);
            coin.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            coin.GetComponent<Renderer>().sharedMaterial = gold;

            Save(root, "Coin");
        }

        /// <summary>Пляжная кромка: склон в воду и полоса пены у воды.</summary>
        private static void BuildBeach(Material sand, Material foam)
        {
            var root = new GameObject("Beach");

            var slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slope.name = "Slope";
            slope.transform.SetParent(root.transform, false);
            slope.transform.localScale = new Vector3(3.45f, 0.15f, 1.6f);
            slope.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            slope.transform.localPosition = new Vector3(0f, -0.4f, 0.69f);
            slope.GetComponent<Renderer>().sharedMaterial = sand;

            var foamStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foamStrip.name = "Foam";
            foamStrip.transform.SetParent(root.transform, false);
            foamStrip.transform.localScale = new Vector3(3.45f, 0.05f, 0.22f);
            foamStrip.transform.localPosition = new Vector3(0f, -0.43f, 0.74f);
            foamStrip.GetComponent<Renderer>().sharedMaterial = foam;

            Save(root, "Beach");
        }

        private static void BuildSingle(string prefabName, string modelName, float height)
        {
            var root = new GameObject(prefabName);
            AddModel(root.transform, modelName, height);
            Save(root, prefabName);
        }

        private static void BuildSea(Material water)
        {
            var root = new GameObject("Sea");

            var plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plane.name = "Water";
            plane.transform.SetParent(root.transform, false);
            plane.transform.localPosition = Vector3.zero;
            plane.transform.localScale = new Vector3(120f, 0.1f, 120f);
            plane.GetComponent<Renderer>().sharedMaterial = water;

            Save(root, "Sea");
        }

        // ---------- помощники ----------

        private static GameObject AddModel(Transform parent, string name, float target, Vector3 offset)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".prefab");
            if (src == null)
            {
                Debug.LogWarning("PirateMaze: нет модели " + name);
                return null;
            }

            GameObject instance = Object.Instantiate(src);
            instance.name = name;
            instance.transform.SetParent(parent, false);

            Fit(instance, target);
            instance.transform.localPosition += offset;

            return instance;
        }

        private static GameObject AddModel(Transform parent, string name, float target)
        {
            return AddModel(parent, name, target, Vector3.zero);
        }

        private static void AddFitted(Transform parent, string name, Vector3 offset, float target, float yaw)
        {
            GameObject model = AddModel(parent, name, target, offset);
            if (model == null) return;

            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Подгоняет объект: масштаб по высоте и низ на нуле.</summary>
        private static void Fit(GameObject go, float targetHeight)
        {
            Bounds bounds = Bounds(go);
            if (bounds.size.y < 0.0001f) return;

            float scale = targetHeight / bounds.size.y;
            go.transform.localScale = Vector3.one * scale;

            bounds = Bounds(go);
            go.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }

        private static void AttachToBone(Transform bone, string modelName, float worldSize, float lift)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Models + modelName + ".prefab");
            if (src == null) return;

            GameObject instance = Object.Instantiate(src);
            instance.name = modelName;
            instance.transform.SetParent(bone, false);

            Bounds bounds = Bounds(instance);
            float extent = Mathf.Max(bounds.size.x, bounds.size.z);
            if (extent < 0.0001f) return;

            float parentScale = Mathf.Abs(bone.lossyScale.x);
            if (parentScale < 0.0001f) parentScale = 1f;

            float scale = worldSize / extent / parentScale;
            instance.transform.localScale = Vector3.one * scale;

            bounds = Bounds(instance);
            Vector3 desired = bone.position + Vector3.up * (bounds.size.y * lift);
            instance.transform.position += desired - bounds.center;
        }

        private static Bounds Bounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static Transform FindBone(GameObject root, string boneName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, boneName, System.StringComparison.Ordinal)) return all[i];
            }
            return null;
        }

        /// <summary>Сохраняет префаб, только если его ещё нет: ручные правки не затираются.</summary>
        private static void Save(GameObject root, string name)
        {
            string path = Prefabs + name + ".prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                Object.DestroyImmediate(root);
                return;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (AssetDatabase.IsValidFolder(parent + "/" + name)) return;
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
