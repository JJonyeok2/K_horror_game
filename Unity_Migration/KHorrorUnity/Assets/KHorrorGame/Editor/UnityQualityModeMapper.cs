using System;
using System.IO;

namespace KHorrorGame.EditorTools
{
    public static class UnityQualityModeMapper
    {
        public static bool ReadGodotLowSpecMode(string projectGodotPath)
        {
            if (string.IsNullOrWhiteSpace(projectGodotPath))
            {
                throw new ArgumentException("project.godot path is required.", nameof(projectGodotPath));
            }

            if (!File.Exists(projectGodotPath))
            {
                throw new FileNotFoundException("Could not find project.godot.", projectGodotPath);
            }

            var inKHorrorSection = false;
            foreach (var rawLine in File.ReadAllLines(projectGodotPath))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    inKHorrorSection = string.Equals(line, "[k_horror]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                if (!inKHorrorSection || !line.StartsWith("low_spec_mode", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var separator = line.IndexOf('=');
                if (separator < 0)
                {
                    return false;
                }

                return string.Equals(line.Substring(separator + 1).Trim(), "true", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        public static UnityQualityModeRecommendation BuildRecommendation(bool lowSpecMode)
        {
            if (lowSpecMode)
            {
                return new UnityQualityModeRecommendation(
                    true,
                    0.8f,
                    false,
                    false,
                    false,
                    2,
                    24f,
                    false,
                    "Low-spec mode maps Godot's reduced fog/PBR/shadow path to a cheaper URP profile.");
            }

            return new UnityQualityModeRecommendation(
                false,
                1f,
                true,
                true,
                true,
                8,
                72f,
                true,
                "Development mode keeps the full Korean horror atmosphere: PBR, shadows, fog, and post processing.");
        }

        public static string MappingTableMarkdown()
        {
            return "| Godot `low_spec_mode` | Unity URP target | Render Scale | Shadows | Volumetric Fog | Additional Lights |\n" +
                   "| --- | --- | ---: | --- | --- | ---: |\n" +
                   "| `false` | Development / visual target | `1.0` | Main and additional shadows on | Volumetric Fog on | `8` |\n" +
                   "| `true` | Low-spec fallback | `0.8` | Shadows reduced or off | Volumetric Fog off | `2` |\n";
        }
    }

    public sealed class UnityQualityModeRecommendation
    {
        public UnityQualityModeRecommendation(
            bool lowSpecMode,
            float renderScale,
            bool shadowsEnabled,
            bool volumetricFogEnabled,
            bool postProcessingEnabled,
            int maxAdditionalLights,
            float shadowDistance,
            bool pbrMaterialsPreferred,
            string notes)
        {
            LowSpecMode = lowSpecMode;
            RenderScale = renderScale;
            ShadowsEnabled = shadowsEnabled;
            VolumetricFogEnabled = volumetricFogEnabled;
            PostProcessingEnabled = postProcessingEnabled;
            MaxAdditionalLights = maxAdditionalLights;
            ShadowDistance = shadowDistance;
            PbrMaterialsPreferred = pbrMaterialsPreferred;
            Notes = notes ?? string.Empty;
        }

        public bool LowSpecMode { get; }
        public float RenderScale { get; }
        public bool ShadowsEnabled { get; }
        public bool VolumetricFogEnabled { get; }
        public bool PostProcessingEnabled { get; }
        public int MaxAdditionalLights { get; }
        public float ShadowDistance { get; }
        public bool PbrMaterialsPreferred { get; }
        public string Notes { get; }
    }
}
