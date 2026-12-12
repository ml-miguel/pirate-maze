using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Настраивает анимации персонажей: зацикливает клипы, собирает контроллеры
    /// и вешает их на префабы. Правки в префабах сохраняются.
    /// </summary>
    public static class AnimationSetup
    {
        private const string AnimFolder = "Assets/PirateMaze/Animations/";
        private const string Prefabs = "Assets/PirateMaze/Resources/Prefabs/";

        private const string HumanFbx = "Assets/Import/Mini Simple Characters Skeleton Demo/Models/Animations/mini simple characters animations.fbx";
        private const string MedievalFbx = "Assets/Import/JC_LP_MedievalCharacters_LITE/Models/SM_MedievalMaleLite_01.fbx";
        private const string SkeletonFbx = "Assets/Import/Mini Simple Characters Skeleton Demo/Models/mini simple skeleton demo.fbx";
        private const string GoblinFbx = "Assets/Import/Goblin_Character/Model/Goblin.fbx";

        [MenuItem("PirateMaze/Rebuild Animations")]
        public static void Rebuild()
        {
            EnsureFolder("Assets/PirateMaze", "Animations");

            SetLoops(HumanFbx, new[] { "|Idle", "|Walk", "|Run" });
            SetLoops(GoblinFbx, new[] { "Anim,Idle", "Anim_WALK" });

            AnimationClip humanIdle = FindClip(HumanFbx, "|Idle");
            AnimationClip humanWalk = FindClip(HumanFbx, "|Walk");

            if (humanIdle != null && humanWalk != null)
            {
                RuntimeAnimatorController humanoid = BuildController("HumanoidLocomotion", humanIdle, humanWalk);
                Configure("Pirate", MedievalFbx, humanoid);
                Configure("MonsterSkeleton", SkeletonFbx, humanoid);
            }

            AnimationClip goblinIdle = FindClip(GoblinFbx, "Anim,Idle");
            AnimationClip goblinWalk = FindClip(GoblinFbx, "Anim_WALK");

            if (goblinIdle != null && goblinWalk != null)
            {
                RuntimeAnimatorController goblin = BuildController("GoblinLocomotion", goblinIdle, goblinWalk);
                Configure("MonsterGoblin", GoblinFbx, goblin);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PirateMaze: анимации настроены");
        }

        /// <summary>Включает зацикливание нужных клипов в настройках импорта FBX.</summary>
        private static void SetLoops(string fbxPath, string[] nameParts)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            bool changed = false;

            foreach (ModelImporterClipAnimation clip in clips)
            {
                if (clip.loopTime) continue;

                foreach (string part in nameParts)
                {
                    if (clip.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) < 0) continue;

                    clip.loopTime = true;
                    changed = true;
                    break;
                }
            }

            if (!changed) return;

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static AnimationClip FindClip(string fbxPath, string namePart)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                var clip = asset as AnimationClip;
                if (clip == null) continue;
                if (clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                if (clip.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) < 0) continue;

                return clip;
            }

            return null;
        }

        private static Avatar LoadAvatar(string fbxPath)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                var avatar = asset as Avatar;
                if (avatar != null) return avatar;
            }

            return null;
        }

        private static RuntimeAnimatorController BuildController(string name, AnimationClip idle, AnimationClip walk)
        {
            string path = AnimFolder + name + ".controller";
            AssetDatabase.DeleteAsset(path);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;

            AnimatorState walkState = machine.AddState("Walk");
            walkState.motion = walk;

            AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.12f;
            toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walking");

            AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.12f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walking");

            return controller;
        }

        /// <summary>Вешает аниматор на префаб, не пересобирая его содержимое.</summary>
        private static void Configure(string prefabName, string avatarSource, RuntimeAnimatorController controller)
        {
            string prefabPath = Prefabs + prefabName + ".prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            Animator animator = root.GetComponentInChildren<Animator>(true);

            if (animator == null)
            {
                SkinnedMeshRenderer skinned = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                GameObject target = skinned != null ? skinned.gameObject : root;
                animator = target.AddComponent<Animator>();
            }

            animator.avatar = LoadAvatar(avatarSource);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (AssetDatabase.IsValidFolder(parent + "/" + name)) return;
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
