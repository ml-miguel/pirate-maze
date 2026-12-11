using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Достаёт префабы из Resources/Models и подгоняет их под клетку.
    /// Масштаб и посадка считаются по габаритам меша, потому что модели из
    /// разных паков приходят в разных единицах и с разным пивотом.
    /// </summary>
    internal static class ModelLibrary
    {
        private static Shader _urpLit;

        public static GameObject Prefab(string name)
        {
            return Resources.Load<GameObject>("Models/" + name);
        }

        public static GameObject SpawnFitted(
            Transform parent,
            string prefabName,
            Vector3 localPosition,
            float targetSize,
            bool fitHeight,
            float yaw)
        {
            GameObject prefab = Prefab(prefabName);
            if (prefab == null) return null;

            GameObject instance = Object.Instantiate(prefab, parent, false);
            instance.name = prefabName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = Vector3.one;

            Bounds bounds = WorldBounds(instance);

            float extent = fitHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
            if (extent < 0.0001f) extent = 1f;

            float scale = targetSize / extent;
            instance.transform.localScale = new Vector3(scale, scale, scale);

            bounds = WorldBounds(instance);

            Vector3 center = parent.InverseTransformPoint(bounds.center);
            Vector3 bottom = parent.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));

            instance.transform.localPosition = localPosition + new Vector3(-center.x, -bottom.y, -center.z);

            EnsureUrpMaterials(instance);

            return instance;
        }

        /// <summary>
        /// Паки приходят с Built-in шейдерами, а проект на URP — такие материалы
        /// рисуются розовым. Пересобираем их на лету, не трогая чужие ассеты.
        /// </summary>
        private static void EnsureUrpMaterials(GameObject root)
        {
            if (_urpLit == null) _urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (_urpLit == null) return;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();

            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;

                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (source == null) continue;
                    if (source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline")) continue;

                    var converted = new Material(_urpLit);
                    converted.name = source.name + " (URP)";

                    if (source.HasProperty("_MainTex")) converted.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                    if (source.HasProperty("_Color")) converted.SetColor("_BaseColor", source.GetColor("_Color"));

                    if (source.HasProperty("_BumpMap"))
                    {
                        converted.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                        converted.EnableKeyword("_NORMALMAP");
                    }

                    if (source.HasProperty("_MetallicGlossMap"))
                    {
                        converted.SetTexture("_MetallicGlossMap", source.GetTexture("_MetallicGlossMap"));
                        converted.EnableKeyword("_METALLICGLOSSMAP");
                    }

                    converted.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : 0.4f);

                    materials[m] = converted;
                }

                renderers[i].sharedMaterials = materials;
            }
        }

        public static Bounds WorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one * 0.1f);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            return bounds;
        }
    }
}
