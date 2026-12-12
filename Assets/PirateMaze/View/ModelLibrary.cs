using System;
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
            return Resources.Load<GameObject>("Prefabs/" + name);
        }

        /// <summary>Готовит готовый префаб к показу: материалы и покой.</summary>
        public static void Prepare(GameObject root)
        {
            EnsureUrpMaterials(root);
            PlayIdle(root);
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

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent, false);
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
            PlayIdle(instance);

            return instance;
        }

        /// <summary>
        /// Сажает предмет на кость (шляпу на голову). Масштаб считается от
        /// размера кости, чтобы вещь не улетела при другом масштабе персонажа.
        /// </summary>
        public static GameObject AttachToBone(GameObject modelRoot, string boneName, string prefabName, float worldSize, float yaw, float lift)
        {
            Transform bone = FindBone(modelRoot, boneName);
            if (bone == null) return null;

            GameObject prefab = Prefab(prefabName);
            if (prefab == null) return null;

            GameObject instance = UnityEngine.Object.Instantiate(prefab, bone, false);
            instance.name = prefabName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = Vector3.one;

            Bounds bounds = WorldBounds(instance);
            float extent = Mathf.Max(bounds.size.x, bounds.size.z);
            if (extent < 0.0001f) extent = 1f;

            float parentScale = Mathf.Abs(bone.lossyScale.x);
            if (parentScale < 0.0001f) parentScale = 1f;

            float scale = worldSize / extent / parentScale;
            instance.transform.localScale = new Vector3(scale, scale, scale);

            bounds = WorldBounds(instance);

            Vector3 desired = bone.position + Vector3.up * (bounds.size.y * lift);
            Vector3 delta = desired - bounds.center;

            instance.transform.localPosition += bone.InverseTransformVector(delta);

            EnsureUrpMaterials(instance);

            return instance;
        }

        public static Bounds WorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one * 0.1f);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            return bounds;
        }

        /// <summary>
        /// Анимационные контроллеры из паков сами уводят модель в атаку или смерть,
        /// поэтому играем клип покоя напрямую, в обход контроллера.
        /// </summary>
        private static void PlayIdle(GameObject root)
        {
            Animator[] animators = root.GetComponentsInChildren<Animator>();

            for (int i = 0; i < animators.Length; i++)
            {
                Animator animator = animators[i];
                animator.applyRootMotion = false;

                if (animator.runtimeAnimatorController == null) continue;

                AnimationClip idle = FindIdleClip(animator);
                if (idle == null)
                {
                    animator.enabled = false;
                    continue;
                }

                AnimPlayback playback = animator.gameObject.AddComponent<AnimPlayback>();
                playback.Play(animator, idle);
            }
        }

        private static AnimationClip FindIdleClip(Animator animator)
        {
            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;

            for (int i = 0; i < clips.Length; i++)
            {
                string name = clips[i].name.ToLowerInvariant();
                if (!name.Contains("idle")) continue;
                if (name.Contains("walk") || name.Contains("die") || name.Contains("attack")) continue;

                return clips[i];
            }

            return null;
        }

        /// <summary>Материал из старого Built-in пайплайна — только такие и конвертируем.</summary>
        private static bool IsBuiltInShader(Material material)
        {
            if (material.shader == null) return false;

            string name = material.shader.name;
            return name == "Standard"
                   || name == "Diffuse"
                   || name == "Specular"
                   || name.StartsWith("Legacy Shaders")
                   || name.StartsWith("Mobile/");
        }

        private static Transform FindBone(GameObject root, string boneName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, boneName, StringComparison.Ordinal)) return all[i];
            }

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.IndexOf(boneName, StringComparison.OrdinalIgnoreCase) >= 0) return all[i];
            }

            return null;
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

                    // Родные URP и Shader Graph материалы уже совместимы: трогать
                    // их нельзя, иначе теряются текстуры и вершинные цвета.
                    if (!IsBuiltInShader(source)) continue;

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
    }
}
