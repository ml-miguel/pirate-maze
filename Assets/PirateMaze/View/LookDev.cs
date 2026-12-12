using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PirateMaze.View
{
    public enum LookPreset
    {
        BrightDay,
        Sunset,
        Cartoon,

        /// <summary>Тёплое солнце, глубокое море и дымка — ориентир Sea of Thieves.</summary>
        SeaOfThieves
    }

    /// <summary>
    /// Look-dev: переключает цвет, свет и пост-обработку, чтобы сравнить
    /// ощущение на одних и тех же ассетах, не трогая геометрию.
    /// </summary>
    public static class LookDev
    {
        private const string VolumeName = "LookDev Volume";

        public static void Apply(LookPreset preset)
        {
            Volume volume = GetVolume();

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "LookDev " + preset;
            volume.profile = profile;

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            Bloom bloom = profile.Add<Bloom>(true);
            Vignette vignette = profile.Add<Vignette>(true);
            WhiteBalance white = profile.Add<WhiteBalance>(true);
            Tonemapping tone = profile.Add<Tonemapping>(true);

            tone.mode.Override(TonemappingMode.ACES);

            Light sun = DirectionalLight();
            Camera camera = Camera.main;

            // Туман включаем только там, где он нужен пресету.
            RenderSettings.fog = false;

            switch (preset)
            {
                case LookPreset.BrightDay:
                    color.postExposure.Override(0.2f);
                    color.contrast.Override(14f);
                    color.saturation.Override(8f);
                    white.temperature.Override(8f);
                    bloom.intensity.Override(0.5f);
                    bloom.threshold.Override(1.1f);
                    vignette.intensity.Override(0.22f);

                    if (sun != null)
                    {
                        sun.color = new Color(1f, 0.97f, 0.9f);
                        sun.intensity = 1.45f;
                        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
                    }

                    RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.78f);
                    if (camera != null) camera.backgroundColor = new Color(0.42f, 0.72f, 0.95f);
                    break;

                case LookPreset.Sunset:
                    color.postExposure.Override(0.05f);
                    color.contrast.Override(8f);
                    color.saturation.Override(20f);
                    color.colorFilter.Override(new Color(1f, 0.93f, 0.84f));
                    white.temperature.Override(22f);
                    bloom.intensity.Override(0.75f);
                    bloom.threshold.Override(0.9f);
                    bloom.tint.Override(new Color(1f, 0.78f, 0.55f));
                    vignette.intensity.Override(0.3f);

                    if (sun != null)
                    {
                        sun.color = new Color(1f, 0.72f, 0.45f);
                        sun.intensity = 1.25f;
                        sun.transform.rotation = Quaternion.Euler(24f, -40f, 0f);
                    }

                    RenderSettings.ambientLight = new Color(0.44f, 0.36f, 0.40f);
                    if (camera != null) camera.backgroundColor = new Color(0.86f, 0.56f, 0.44f);
                    break;

                case LookPreset.Cartoon:
                    color.postExposure.Override(0.02f);
                    color.contrast.Override(24f);
                    color.saturation.Override(14f);
                    white.temperature.Override(0f);
                    bloom.intensity.Override(0.45f);
                    bloom.threshold.Override(1.05f);
                    vignette.intensity.Override(0.45f);

                    if (sun != null)
                    {
                        sun.color = Color.white;
                        sun.intensity = 1.6f;
                        sun.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
                    }

                    RenderSettings.ambientLight = new Color(0.36f, 0.38f, 0.44f);
                    if (camera != null) camera.backgroundColor = new Color(0.28f, 0.55f, 0.82f);
                    break;

                case LookPreset.SeaOfThieves:
                    color.postExposure.Override(0.12f);
                    color.contrast.Override(16f);
                    color.saturation.Override(6f);
                    white.temperature.Override(6f);
                    bloom.intensity.Override(0.55f);
                    bloom.threshold.Override(1.0f);
                    vignette.intensity.Override(0.35f);

                    if (sun != null)
                    {
                        sun.color = new Color(1f, 0.87f, 0.68f);
                        sun.intensity = 1.35f;
                        sun.transform.rotation = Quaternion.Euler(38f, -45f, 0f);
                    }

                    RenderSettings.ambientLight = new Color(0.42f, 0.52f, 0.62f);

                    // Дымка разделяет планы: без неё дальний берег сливается с ближним.
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.86f);
                    RenderSettings.fogStartDistance = 14f;
                    RenderSettings.fogEndDistance = 55f;

                    if (camera != null) camera.backgroundColor = new Color(0.55f, 0.74f, 0.86f);
                    break;
            }
        }

        private static Volume GetVolume()
        {
            var existing = GameObject.Find(VolumeName);
            if (existing != null)
            {
                var found = existing.GetComponent<Volume>();
                if (found != null) return found;
            }

            var host = new GameObject(VolumeName);
            var volume = host.AddComponent<Volume>();
            volume.isGlobal = true;

            // Шаблонный Global Volume из URP пусть не мешает.
            var template = GameObject.Find("Global Volume");
            if (template != null) template.SetActive(false);

            return volume;
        }

        private static Light DirectionalLight()
        {
            Light[] lights = Object.FindObjectsByType<Light>();

            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) return lights[i];
            }

            return null;
        }
    }
}
