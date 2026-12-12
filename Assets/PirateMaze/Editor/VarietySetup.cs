using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает варианты стен из растений и скал. Стена — это плотный ряд
    /// пальм и кустарника, который реально перекрывает обзор, а не три куста.
    /// Клевер не используется: он игрушечного размера, и растянутый он выглядит
    /// как гигантский клевер.
    /// </summary>
    public static class VarietySetup
    {
        private const string Models = "Assets/PirateMaze/Resources/Models/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";

        private const string PlantA = "Assets/Import/Stylized Pirate Asset Set/Prefabs/Vegetation/Palm Plant_A.prefab";
        private const string PlantB = "Assets/Import/Stylized Pirate Asset Set/Prefabs/Vegetation/PalmPlant_B.prefab";
        private const string PlantDouble = "Assets/Import/Stylized Pirate Asset Set/Prefabs/Vegetation/palmPlant_Double.prefab";
        private const string Leafy = "Assets/Import/Stylized Pirate Asset Set/Prefabs/Vegetation/Leafy Plant.prefab";

        private const string Palm1 = "Assets/Import/PolyRonin/Desert Oasis Pack/Prefabs/Palm1.prefab";
        private const string Palm2 = "Assets/Import/PolyRonin/Desert Oasis Pack/Prefabs/Palm2.prefab";
        private const string Palm3 = "Assets/Import/PolyRonin/Desert Oasis Pack/Prefabs/Palm3.prefab";
        private const string Palm4 = "Assets/Import/PolyRonin/Desert Oasis Pack/Prefabs/Palm4.prefab";

        private struct Piece
        {
            public string Model;
            public Vector3 Offset;
            public float Height;
            public float Yaw;

            public Piece(string model, Vector3 offset, float height, float yaw)
            {
                Model = model;
                Offset = offset;
                Height = height;
                Yaw = yaw;
            }
        }

        [MenuItem("PirateMaze/Rebuild Variety")]
        public static void Rebuild()
        {
            // Стена идёт вдоль X и занимает всю границу клетки. Кустарник стоит
            // в два ряда с перекрытием, поэтому просветов для обзора не остаётся.
            Build("WallA", new[]
            {
                new Piece(Palm2, new Vector3(-1.35f, 0f, 0.2f), 3.2f, 20f),
                new Piece(Palm4, new Vector3(1.35f, 0f, -0.2f), 3.0f, 160f),
                new Piece(PlantA, new Vector3(-0.95f, 0f, 0.3f), 1.9f, 40f),
                new Piece(PlantA, new Vector3(0f, 0f, -0.35f), 2.0f, 200f),
                new Piece(PlantA, new Vector3(0.95f, 0f, 0.3f), 1.8f, 110f),
                new Piece(PlantDouble, new Vector3(-0.5f, 0f, -0.4f), 1.6f, 70f),
                new Piece(PlantDouble, new Vector3(0.5f, 0f, 0.4f), 1.5f, 250f),
                new Piece(PlantB, new Vector3(-1.4f, 0f, -0.35f), 1.2f, 15f),
                new Piece(PlantB, new Vector3(1.4f, 0f, 0.35f), 1.2f, 300f)
            });

            Build("WallB", new[]
            {
                new Piece(Palm1, new Vector3(-1.3f, 0f, -0.15f), 3.4f, 75f),
                new Piece(Palm3, new Vector3(1.3f, 0f, 0.15f), 3.1f, 220f),
                new Piece(PlantA, new Vector3(-0.85f, 0f, 0.35f), 2.1f, 130f),
                new Piece(PlantA, new Vector3(0.15f, 0f, -0.3f), 1.9f, 20f),
                new Piece(PlantA, new Vector3(1.0f, 0f, 0.35f), 2.0f, 260f),
                new Piece(PlantDouble, new Vector3(-1.4f, 0f, 0.35f), 1.5f, 90f),
                new Piece(PlantDouble, new Vector3(0.6f, 0f, 0.4f), 1.6f, 170f),
                new Piece(PlantB, new Vector3(-0.3f, 0f, 0.4f), 1.3f, 45f),
                new Piece(PlantB, new Vector3(0.75f, 0f, -0.4f), 1.1f, 310f)
            });

            Build("WallC", new[]
            {
                new Piece(Palm4, new Vector3(-1.25f, 0f, 0.2f), 2.9f, 300f),
                new Piece(Palm2, new Vector3(1.25f, 0f, -0.2f), 3.0f, 60f),
                new Piece(PlantDouble, new Vector3(-0.9f, 0f, -0.3f), 1.8f, 15f),
                new Piece(PlantDouble, new Vector3(-0.3f, 0f, 0.35f), 1.9f, 140f),
                new Piece(PlantDouble, new Vector3(0.35f, 0f, -0.35f), 1.7f, 250f),
                new Piece(PlantDouble, new Vector3(0.95f, 0f, 0.3f), 1.8f, 80f),
                new Piece(PlantB, new Vector3(-1.4f, 0f, 0.3f), 1.3f, 200f),
                new Piece(PlantB, new Vector3(1.4f, 0f, -0.3f), 1.3f, 30f),
                new Piece(Leafy, new Vector3(0f, 0f, 0.5f), 0.7f, 100f)
            });

            // Заросли внутри непроходимой клетки: тот же принцип, но по площади.
            Build("ThicketA", new[]
            {
                new Piece(Palm2, new Vector3(-0.6f, 0f, -0.4f), 2.9f, 40f),
                new Piece(PlantA, new Vector3(0.6f, 0f, 0.5f), 2.0f, 180f),
                new Piece(PlantA, new Vector3(-0.6f, 0f, 0.6f), 1.8f, 90f),
                new Piece(PlantDouble, new Vector3(0.7f, 0f, -0.6f), 1.7f, 260f),
                new Piece(PlantB, new Vector3(0f, 0f, 0f), 1.4f, 20f)
            });

            Build("ThicketB", new[]
            {
                new Piece(Palm3, new Vector3(0.1f, 0f, 0.1f), 3.2f, 70f),
                new Piece(PlantA, new Vector3(-0.8f, 0f, -0.5f), 2.0f, 20f),
                new Piece(PlantA, new Vector3(0.8f, 0f, -0.6f), 1.9f, 150f),
                new Piece(PlantDouble, new Vector3(-0.7f, 0f, 0.6f), 1.6f, 300f),
                new Piece(PlantB, new Vector3(0.6f, 0f, 0.6f), 1.3f, 240f)
            });

            Build("ThicketC", new[]
            {
                new Piece(Palm1, new Vector3(-0.5f, 0f, 0.3f), 3.0f, 210f),
                new Piece(PlantA, new Vector3(0.7f, 0f, -0.3f), 2.1f, 100f),
                new Piece(PlantDouble, new Vector3(-0.7f, 0f, -0.6f), 1.7f, 40f),
                new Piece(PlantB, new Vector3(0.2f, 0f, 0.8f), 1.4f, 40f),
                new Piece(Leafy, new Vector3(0.8f, 0f, 0.5f), 0.6f, 10f)
            });

            // Скалы крупнее и с растительностью по краям: одиночный камень
            // посреди песка выглядит как декорация, а не как препятствие.
            Build("RockA", new[]
            {
                new Piece("rock", new Vector3(0f, 0f, 0f), 2.7f, 25f),
                new Piece("rock", new Vector3(0.6f, 0f, 0.5f), 1.6f, 140f),
                new Piece(PlantB, new Vector3(-0.7f, 0f, 0.55f), 1.1f, 60f),
                new Piece(Leafy, new Vector3(0.65f, 0f, -0.6f), 0.6f, 200f)
            });

            Build("RockB", new[]
            {
                new Piece("rock", new Vector3(-0.55f, 0f, -0.35f), 1.7f, 70f),
                new Piece("rock", new Vector3(0.5f, 0f, -0.1f), 2.0f, 200f),
                new Piece("rock", new Vector3(0.05f, 0f, 0.6f), 1.3f, 320f),
                new Piece(PlantA, new Vector3(-0.8f, 0f, 0.5f), 1.6f, 20f),
                new Piece(PlantB, new Vector3(0.8f, 0f, 0.45f), 1.2f, 150f)
            });

            Build("RockC", new[]
            {
                new Piece("rock", new Vector3(0f, 0f, 0f), 3.2f, 300f),
                new Piece(PlantDouble, new Vector3(-0.65f, 0f, 0.5f), 1.4f, 90f),
                new Piece(PlantB, new Vector3(0.65f, 0f, -0.5f), 1.2f, 240f),
                new Piece(Leafy, new Vector3(0.55f, 0f, 0.6f), 0.7f, 30f)
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: варианты стен и зарослей собраны");
        }

        private static void Build(string name, Piece[] pieces)
        {
            var root = new GameObject(name);

            foreach (Piece piece in pieces)
            {
                GameObject source = LoadModel(piece.Model);
                if (source == null)
                {
                    Debug.LogWarning("PirateMaze: нет модели " + piece.Model);
                    continue;
                }

                GameObject instance = Object.Instantiate(source);
                instance.name = System.IO.Path.GetFileNameWithoutExtension(piece.Model);
                instance.transform.SetParent(root.transform, false);

                Fit(instance, piece.Height);
                instance.transform.localPosition += piece.Offset;
                instance.transform.localRotation = Quaternion.Euler(0f, piece.Yaw, 0f);
            }

            string path = Prefabs + name + ".prefab";
            AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        /// <summary>Путь — либо имя модели в Resources, либо полный путь к префабу.</summary>
        private static GameObject LoadModel(string model)
        {
            string path = model.Contains("/") ? model : Models + model + ".prefab";
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Масштаб по высоте и низ на нуле.</summary>
        private static void Fit(GameObject go, float targetHeight)
        {
            Bounds bounds = Measure(go);
            if (bounds.size.y < 0.0001f) return;

            go.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);

            bounds = Measure(go);
            go.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }

        private static Bounds Measure(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }
    }
}
