using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>Мелочь для прототипа: примитивы с нужным цветом и размером.</summary>
    internal static class Primitives
    {
        private static Shader _lit;

        public static Material CreateMaterial(Color color)
        {
            if (_lit == null)
            {
                _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
            }

            var material = new Material(_lit);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.18f);

            return material;
        }

        /// <summary>Прозрачный материал URP: переключение режима поверхности требует ручной настройки.</summary>
        public static Material CreateTransparent(Color color, float alpha)
        {
            var material = CreateMaterial(new Color(color.r, color.g, color.b, alpha));

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0.75f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            return material;
        }

        public static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            return Make(PrimitiveType.Cube, parent, name, position, size, material);
        }

        public static GameObject Capsule(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            return Make(PrimitiveType.Capsule, parent, name, position, size, material);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 position, float diameter, Material material)
        {
            return Make(PrimitiveType.Sphere, parent, name, position, Vector3.one * diameter, material);
        }

        private static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            return go;
        }
    }
}
