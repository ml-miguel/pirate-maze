using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PirateMaze.EditorTools
{
    /// <summary>
    /// Переключает окно Game на вертикальное разрешение телефона.
    /// Нужно, чтобы кадры и вёрстка интерфейса проверялись в том же
    /// соотношении сторон, в котором играют.
    /// </summary>
    public static class PortraitGameView
    {
        private const string SizeName = "PirateMaze 1080x1920";

        [MenuItem("PirateMaze/Game View: Portrait")]
        public static void UsePortrait()
        {
            Apply(1080, 1920);
        }

        [MenuItem("PirateMaze/Game View: Landscape")]
        public static void UseLandscape()
        {
            Apply(1920, 1080);
        }

        public static void Apply(int width, int height)
        {
            try
            {
                Assembly editorAssembly = typeof(Editor).Assembly;

                Type sizesType = editorAssembly.GetType("UnityEditor.GameViewSizes");
                Type gameViewType = editorAssembly.GetType("UnityEditor.GameView");
                Type sizeType = editorAssembly.GetType("UnityEditor.GameViewSize");
                Type sizeKindType = editorAssembly.GetType("UnityEditor.GameViewSizeType");

                if (sizesType == null || gameViewType == null || sizeType == null || sizeKindType == null)
                {
                    Debug.LogWarning("PirateMaze: не нашёл типы Game View");
                    return;
                }

                Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object instance = singletonType.GetProperty("instance").GetValue(null);

                object groupKind = sizesType.GetProperty("currentGroupType").GetValue(instance);
                object group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupKind });

                string display = SizeName + " " + width + "x" + height;

                int index = FindSize(group, display);

                if (index < 0)
                {
                    var constructor = sizeType.GetConstructor(new[] { sizeKindType, typeof(int), typeof(int), typeof(string) });
                    object kind = Enum.Parse(sizeKindType, "FixedResolution");
                    object size = constructor.Invoke(new[] { kind, (object)width, (object)height, display });

                    group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    index = FindSize(group, display);
                }

                if (index < 0)
                {
                    Debug.LogWarning("PirateMaze: не удалось добавить размер Game View");
                    return;
                }

                EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                MethodInfo select = gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (select == null)
                {
                    Debug.LogWarning("PirateMaze: нет SizeSelectionCallback");
                    return;
                }

                select.Invoke(gameView, new object[] { index, null });
                gameView.Repaint();

                Debug.Log("PirateMaze: Game View переключён на " + display);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("PirateMaze: портретный Game View не переключился: " + exception.Message);
            }
        }

        private static int FindSize(object group, string display)
        {
            var count = (int)group.GetType().GetProperty("totalCount").GetValue(group);
            MethodInfo getSize = group.GetType().GetMethod("GetGameViewSize");

            for (int i = 0; i < count; i++)
            {
                object size = getSize.Invoke(group, new object[] { i });
                var text = size.GetType().GetProperty("displayText").GetValue(size) as string;

                if (text == display) return i;
            }

            return -1;
        }
    }
}
