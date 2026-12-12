using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Собирает варианты стен из пальм и скал, чтобы остров не выглядел
    /// одинаковым. Префабы пересобираются при каждом запуске: это
    /// сгенерированный декор, ручных правок в них нет.
    /// </summary>
    public static class VarietySetup
    {
        private const string Models = "Assets/PirateMaze/Resources/Models/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";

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
            Build("WallA", new[]
            {
                new Piece("palms_triple", new Vector3(-1.05f, 0f, 0f), 2.7f, 15f),
                new Piece("palm", new Vector3(0.15f, 0f, 0.15f), 3.0f, 70f),
                new Piece("palm_oasis", new Vector3(1.15f, 0f, -0.1f), 2.5f, 200f),
                new Piece("bush", new Vector3(0.5f, 0f, -0.55f), 1.1f, 110f),
                new Piece("bush", new Vector3(-0.4f, 0f, 0.55f), 0.9f, 20f)
            });

            Build("WallB", new[]
            {
                new Piece("palm_desert", new Vector3(-1.1f, 0f, 0.1f), 2.8f, 40f),
                new Piece("palms_triple", new Vector3(0.7f, 0f, -0.1f), 2.4f, 120f),
                new Piece("bush", new Vector3(-0.2f, 0f, -0.55f), 1.2f, 250f),
                new Piece("bush", new Vector3(0.9f, 0f, 0.5f), 0.9f, 60f)
            });

            Build("WallC", new[]
            {
                new Piece("palm_oasis", new Vector3(-0.9f, 0f, -0.1f), 2.3f, 300f),
                new Piece("palms_triple", new Vector3(0.9f, 0f, 0.1f), 2.2f, 80f),
                new Piece("bush", new Vector3(0f, 0f, 0.5f), 1.3f, 150f),
                new Piece("bush", new Vector3(0f, 0f, -0.5f), 1.1f, 30f),
                new Piece("bush", new Vector3(0.4f, 0f, 0f), 0.9f, 220f)
            });

            Build("RockA", new[]
            {
                new Piece("rock", new Vector3(0f, 0f, 0f), 1.9f, 25f),
                new Piece("rock", new Vector3(0.55f, 0f, 0.45f), 1.1f, 140f)
            });

            Build("RockB", new[]
            {
                new Piece("rock", new Vector3(-0.5f, 0f, -0.3f), 1.2f, 70f),
                new Piece("rock", new Vector3(0.45f, 0f, -0.1f), 1.5f, 200f),
                new Piece("rock", new Vector3(0f, 0f, 0.5f), 0.9f, 320f)
            });

            Build("RockC", new[]
            {
                new Piece("rock", new Vector3(0f, 0f, 0f), 2.6f, 300f)
            });

            Build("ThicketA", new[]
            {
                new Piece("palm", new Vector3(-0.6f, 0f, -0.4f), 2.9f, 40f),
                new Piece("palm_oasis", new Vector3(0.6f, 0f, 0.5f), 2.5f, 180f),
                new Piece("bush", new Vector3(0.7f, 0f, -0.6f), 1.2f, 90f),
                new Piece("bush", new Vector3(-0.7f, 0f, 0.6f), 1.0f, 260f)
            });

            Build("ThicketB", new[]
            {
                new Piece("palms_triple", new Vector3(0f, 0f, 0.1f), 2.8f, 70f),
                new Piece("bush", new Vector3(-0.8f, 0f, -0.5f), 1.3f, 20f),
                new Piece("bush", new Vector3(0.8f, 0f, -0.6f), 1.1f, 150f)
            });

            Build("ThicketC", new[]
            {
                new Piece("palm_desert", new Vector3(-0.5f, 0f, 0.3f), 2.7f, 210f),
                new Piece("palm", new Vector3(0.7f, 0f, -0.3f), 2.4f, 100f),
                new Piece("bush", new Vector3(0.2f, 0f, 0.8f), 1.2f, 40f)
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: варианты стен и скал собраны");
        }

        private static void Build(string name, Piece[] pieces)
        {
            var root = new GameObject(name);

            foreach (Piece piece in pieces)
            {
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(Models + piece.Model + ".prefab");
                if (source == null)
                {
                    Debug.LogWarning("PirateMaze: нет модели " + piece.Model);
                    continue;
                }

                GameObject instance = Object.Instantiate(source);
                instance.name = piece.Model;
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
