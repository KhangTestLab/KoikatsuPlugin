using System;
using System.Collections.Generic;
using ExtensibleSaveFormat;
using UnityEngine;

namespace KK_MetalloidMaker
{
    public enum MetalloidPreset
    {
        Custom = 0,
        Cobalt = 1,
        Silver = 2,
        Lead = 3,
        Copper = 4,
        Gold = 5
    }

    public enum MetalloidShaderMode
    {
        UnityStandardPBR = 0,
        UnityStandardSpecular = 1,
        KoikatsuToonMetallic = 2
    }

    public enum ScleraMode
    {
        KeepWhite = 0,
        MatchAlloy = 1,
        DarkCyber = 2
    }

    public enum MetalloidEyeStyle
    {
        SolidGlowingIris = 0,
        GlowingCyberRing = 1,
        KeepOriginalPattern = 2
    }

    [Serializable]
    public class MetalloidData
    {
        public const int CurrentSaveVersion = 2;

        public bool Enabled = false;
        public MetalloidPreset Preset = MetalloidPreset.Cobalt;
        public MetalloidShaderMode ShaderMode = MetalloidShaderMode.UnityStandardPBR;

        // Liquid-Chrome Reflection Studio Probe settings
        public MetalloidReflectionStyle ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
        public float ReflectionIntensity = 2.05f;

        // Primary alloy material parameters (defaults to Cobalt)
        public Color AlloyColor = new Color(0.12f, 0.70f, 0.62f, 1f); // #1FB29E Emerald-Teal Cobalt
        public float Metallic = 0.94f;
        public float Smoothness = 0.93f;
        public float AmbientFill = 0.00f;
        public bool StripOriginalTextures = true;
        public bool PreserveOutline = false;
        public Color OutlineColor = new Color(0.03f, 0.05f, 0.06f, 1f);

        // Region toggles
        public bool ApplyToFace = true;
        public bool ApplyToBody = true;
        public bool ApplyToHair = true;
        public bool ApplyToBrowsLashes = true;
        public bool ApplyToClothes = false;
        public bool ApplyToAccessories = false;

        // Optional separate alloy color for Clothes & Accessories (e.g., 2.0 satin armor or glowing cyan emblems)
        public bool UseAccentForGear = false;
        public Color AccentColor = new Color(0.06f, 0.95f, 0.91f, 1f); // #0FF2E8 Aqua-Cyan accent
        public float AccentMetallic = 0.92f;
        public float AccentSmoothness = 0.90f;
        public float AccentEmission = 0.25f;

        // Glowing Metalloid Eyes (sampled aqua-cyan #0FF2E8)
        public bool GlowingEyes = true;
        public bool UseOriginalEyeColor = false;
        public MetalloidEyeStyle EyeStyle = MetalloidEyeStyle.GlowingCyberRing;
        public Color EyeGlowColor = new Color(0.06f, 0.95f, 0.91f, 1f); // #0FF2E8 Aqua-Cyan
        public float EyeGlowIntensity = 2.00f;
        public ScleraMode EyeScleraMode = ScleraMode.MatchAlloy;

        // Signature TMSR / Metal Sun glowing cyan chest rings
        public bool GlowingChestRings = true;
        public float ChestRingScale = 1.0f;
        public float ChestRingOffsetZ = 0.0f;

        // Gradual / Progressive Transformation (Dual-Shell Liquid Chrome)
        public float TransformProgress = 1.0f;
        public MetalloidTransitionDirection TransitionDirection = MetalloidTransitionDirection.OrganicPatches;
        public float TransitionEdgeSoftness = 0.14f;
        public bool TransitionSoftFade = true;
        public bool DissolveClothesDuringTF = false;
        public bool GlowingTransitionEdge = false;
        public float TransformPlaySpeed = 0.18f;

        public static readonly string[] TransitionDirectionNames = new string[]
        {
            "Organic Patches (Spreading)",
            "Asymmetric (107933077 Style)",
            "Bottom-Up (Feet -> Head)",
            "Top-Down (Head -> Feet)",
            "Core-Outward (Chest -> Out)"
        };

        public static readonly string[] PresetNames = new string[]
        {
            "Custom",
            "Cobalt (#1FB29E)",
            "Silver (#DCE0E6)",
            "Lead (#36363C)",
            "Copper (#E03B04)",
            "Gold (#EDA614)"
        };

        public static readonly string[] ShaderModeNames = new string[]
        {
            "Liquid Chrome PBR (Recommended)",
            "Chrome Specular Setup",
            "Koikatsu Toon Metallic (Outline)"
        };

        public static readonly string[] ReflectionStyleNames = new string[]
        {
            "Liquid Mercury (TMSR Chrome)",
            "Bright Mirror Studio",
            "Scene Environment Only"
        };

        public static readonly string[] EyeStyleNames = new string[]
        {
            "Solid Glowing Iris",
            "Cyber Optical Sensor (Ring)",
            "Original Eye Pattern (Glowing)"
        };

        public static readonly string[] ScleraModeNames = new string[]
        {
            "Keep White",
            "Match Metalloid Alloy (Default)",
            "Dark Cybernetic"
        };

        public void ApplyPreset(MetalloidPreset preset)
        {
            Preset = preset;
            switch (preset)
            {
                case MetalloidPreset.Cobalt:
                    // Deep emerald-teal chrome (#1FB29E)
                    AlloyColor = new Color(0.12f, 0.70f, 0.62f, 1f);
                    Metallic = 0.94f;
                    Smoothness = 0.93f;
                    ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
                    ReflectionIntensity = 2.05f;
                    AmbientFill = 0.00f;
                    EyeGlowColor = new Color(0.06f, 0.95f, 0.91f, 1f); // #0FF2E8
                    EyeGlowIntensity = 2.00f;
                    GlowingEyes = true;
                    EyeStyle = MetalloidEyeStyle.GlowingCyberRing;
                    EyeScleraMode = ScleraMode.MatchAlloy;
                    GlowingChestRings = true;
                    StripOriginalTextures = true;
                    break;

                case MetalloidPreset.Silver:
                    // Mirror chrome silver (#DCE0E6)
                    AlloyColor = new Color(0.86f, 0.88f, 0.90f, 1f);
                    Metallic = 0.96f;
                    Smoothness = 0.94f;
                    ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
                    ReflectionIntensity = 2.15f;
                    AmbientFill = 0.02f;
                    EyeGlowColor = new Color(0.06f, 0.95f, 0.91f, 1f); // #0FF2E8
                    EyeGlowIntensity = 1.95f;
                    GlowingEyes = true;
                    EyeStyle = MetalloidEyeStyle.SolidGlowingIris;
                    EyeScleraMode = ScleraMode.MatchAlloy;
                    GlowingChestRings = true;
                    StripOriginalTextures = true;
                    break;

                case MetalloidPreset.Lead:
                    // Glossy dark gunmetal / black-chrome (#36363C)
                    AlloyColor = new Color(0.21f, 0.21f, 0.24f, 1f);
                    Metallic = 0.93f;
                    Smoothness = 0.91f;
                    ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
                    ReflectionIntensity = 2.10f;
                    AmbientFill = 0.00f;
                    EyeGlowColor = new Color(0.04f, 0.94f, 0.91f, 1f); // #0AF0E8
                    EyeGlowIntensity = 2.10f;
                    GlowingEyes = true;
                    EyeStyle = MetalloidEyeStyle.GlowingCyberRing;
                    EyeScleraMode = ScleraMode.MatchAlloy;
                    GlowingChestRings = true;
                    StripOriginalTextures = true;
                    break;

                case MetalloidPreset.Copper:
                    // Vivid molten orange-red copper (#E03B04)
                    AlloyColor = new Color(0.88f, 0.23f, 0.02f, 1f);
                    Metallic = 0.94f;
                    Smoothness = 0.92f;
                    ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
                    ReflectionIntensity = 2.15f;
                    AmbientFill = 0.00f;
                    EyeGlowColor = new Color(0.06f, 0.96f, 0.90f, 1f); // #0FF5E6
                    EyeGlowIntensity = 2.00f;
                    GlowingEyes = true;
                    EyeStyle = MetalloidEyeStyle.SolidGlowingIris;
                    EyeScleraMode = ScleraMode.MatchAlloy;
                    GlowingChestRings = true;
                    StripOriginalTextures = true;
                    break;

                case MetalloidPreset.Gold:
                    // Rich warm 24k molten gold (#EDA614)
                    AlloyColor = new Color(0.93f, 0.65f, 0.08f, 1f);
                    Metallic = 0.95f;
                    Smoothness = 0.92f;
                    ReflectionStyle = MetalloidReflectionStyle.LiquidMercuryTMSR;
                    ReflectionIntensity = 2.15f;
                    AmbientFill = 0.00f;
                    EyeGlowColor = new Color(0.04f, 0.96f, 0.95f, 1f); // #0AF5F2
                    EyeGlowIntensity = 2.05f;
                    GlowingEyes = true;
                    EyeStyle = MetalloidEyeStyle.SolidGlowingIris;
                    EyeScleraMode = ScleraMode.MatchAlloy;
                    GlowingChestRings = true;
                    StripOriginalTextures = true;
                    break;

                case MetalloidPreset.Custom:
                default:
                    break;
            }
        }

        public void ApplyStageFullMetalloid()
        {
            Enabled = true;
            TransformProgress = 1.0f;
            ApplyToFace = true;
            ApplyToBody = true;
            ApplyToHair = true;
            ApplyToBrowsLashes = true;
            GlowingEyes = true;
            GlowingChestRings = true;
        }

        public void ApplyStageBodyOnlyMidTF()
        {
            Enabled = true;
            TransformProgress = 0.50f;
            TransitionDirection = MetalloidTransitionDirection.OrganicPatches;
            TransitionSoftFade = true;
            ApplyToFace = true;
            ApplyToBody = true;
            ApplyToHair = true;
            ApplyToBrowsLashes = true;
            GlowingEyes = true;
            GlowingChestRings = true;
        }

        public void ApplyStageGlowingEyesOnly()
        {
            Enabled = true;
            TransformProgress = 1.0f;
            DissolveClothesDuringTF = false;
            ApplyToFace = false;
            ApplyToBody = false;
            ApplyToHair = false;
            ApplyToBrowsLashes = false;
            ApplyToClothes = false;
            ApplyToAccessories = false;
            GlowingEyes = true;
            GlowingChestRings = false;
        }

        public void ResetToDefault()
        {
            Enabled = false;
            ShaderMode = MetalloidShaderMode.UnityStandardPBR;
            ApplyPreset(MetalloidPreset.Cobalt);
            UseOriginalEyeColor = false;
            ApplyToFace = true;
            ApplyToBody = true;
            ApplyToHair = true;
            ApplyToBrowsLashes = true;
            ApplyToClothes = false;
            ApplyToAccessories = false;
            UseAccentForGear = false;
            AccentColor = new Color(0.06f, 0.95f, 0.91f, 1f);
            AccentMetallic = 0.92f;
            AccentSmoothness = 0.90f;
            AccentEmission = 0.25f;
            PreserveOutline = false;
            OutlineColor = new Color(0.03f, 0.05f, 0.06f, 1f);
            ChestRingScale = 1.0f;
            ChestRingOffsetZ = 0.0f;
            TransformProgress = 1.0f;
            TransitionDirection = MetalloidTransitionDirection.OrganicPatches;
            TransitionEdgeSoftness = 0.14f;
            TransitionSoftFade = true;
            DissolveClothesDuringTF = false;
            GlowingTransitionEdge = false;
            TransformPlaySpeed = 0.18f;
        }

        public MetalloidData Clone()
        {
            return (MetalloidData)MemberwiseClone();
        }

        public PluginData ToPluginData()
        {
            if (!Enabled)
                return null;

            PluginData pd = new PluginData();
            pd.version = CurrentSaveVersion;
            Dictionary<string, object> d = pd.data;

            d["Enabled"] = Enabled;
            d["Preset"] = (int)Preset;
            d["ShaderMode"] = (int)ShaderMode;

            d["ReflStyle"] = (int)ReflectionStyle;
            d["ReflIntensity"] = ReflectionIntensity;

            SaveColor(d, "Alloy", AlloyColor);
            d["Metallic"] = Metallic;
            d["Smoothness"] = Smoothness;
            d["AmbientFill"] = AmbientFill;
            d["StripTex"] = StripOriginalTextures;
            d["Outline"] = PreserveOutline;
            SaveColor(d, "OutlineCol", OutlineColor);

            d["Face"] = ApplyToFace;
            d["Body"] = ApplyToBody;
            d["Hair"] = ApplyToHair;
            d["BrowsLashes"] = ApplyToBrowsLashes;
            d["Clothes"] = ApplyToClothes;
            d["Accessories"] = ApplyToAccessories;

            d["UseAccent"] = UseAccentForGear;
            SaveColor(d, "Accent", AccentColor);
            d["AccentMetallic"] = AccentMetallic;
            d["AccentSmoothness"] = AccentSmoothness;
            d["AccentEmission"] = AccentEmission;

            d["GlowingEyes"] = GlowingEyes;
            d["OrigEyeCol"] = UseOriginalEyeColor;
            d["EyeStyle"] = (int)EyeStyle;
            SaveColor(d, "EyeCol", EyeGlowColor);
            d["EyeIntensity"] = EyeGlowIntensity;
            d["ScleraMode"] = (int)EyeScleraMode;

            d["ChestRings"] = GlowingChestRings;
            d["RingScale"] = ChestRingScale;
            d["RingOffsetZ"] = ChestRingOffsetZ;

            d["TFProgress"] = TransformProgress;
            d["TFDir"] = (int)TransitionDirection;
            d["TFSoft"] = TransitionEdgeSoftness;
            d["TFSoftFade"] = TransitionSoftFade;
            d["TFDissolve"] = DissolveClothesDuringTF;
            d["TFGlowEdge"] = GlowingTransitionEdge;
            d["TFSpeed"] = TransformPlaySpeed;

            return pd;
        }

        public static MetalloidData FromPluginData(PluginData pd)
        {
            MetalloidData data = new MetalloidData();
            data.ResetToDefault();

            if (pd == null || pd.data == null)
                return data;

            Dictionary<string, object> d = pd.data;

            data.Enabled = ReadBool(d, "Enabled", false);
            int presetVal = ReadInt(d, "Preset", (int)MetalloidPreset.Cobalt);
            data.Preset = (presetVal >= 0 && presetVal < PresetNames.Length)
                ? (MetalloidPreset)presetVal
                : MetalloidPreset.Custom;
            data.ShaderMode = (MetalloidShaderMode)ReadInt(d, "ShaderMode", (int)MetalloidShaderMode.UnityStandardPBR);

            int reflVal = ReadInt(d, "ReflStyle", (int)MetalloidReflectionStyle.LiquidMercuryTMSR);
            data.ReflectionStyle = (reflVal >= 0 && reflVal < ReflectionStyleNames.Length)
                ? (MetalloidReflectionStyle)reflVal
                : MetalloidReflectionStyle.LiquidMercuryTMSR;
            data.ReflectionIntensity = ReadFloat(d, "ReflIntensity", data.ReflectionIntensity);

            data.AlloyColor = ReadColor(d, "Alloy", data.AlloyColor);
            data.Metallic = ReadFloat(d, "Metallic", data.Metallic);
            data.Smoothness = ReadFloat(d, "Smoothness", data.Smoothness);
            data.AmbientFill = ReadFloat(d, "AmbientFill", data.AmbientFill);
            data.StripOriginalTextures = ReadBool(d, "StripTex", true);
            data.PreserveOutline = ReadBool(d, "Outline", false);
            data.OutlineColor = ReadColor(d, "OutlineCol", data.OutlineColor);

            data.ApplyToFace = ReadBool(d, "Face", true);
            data.ApplyToBody = ReadBool(d, "Body", true);
            data.ApplyToHair = ReadBool(d, "Hair", true);
            data.ApplyToBrowsLashes = ReadBool(d, "BrowsLashes", true);
            data.ApplyToClothes = ReadBool(d, "Clothes", false);
            data.ApplyToAccessories = ReadBool(d, "Accessories", false);

            data.UseAccentForGear = ReadBool(d, "UseAccent", false);
            data.AccentColor = ReadColor(d, "Accent", data.AccentColor);
            data.AccentMetallic = ReadFloat(d, "AccentMetallic", data.AccentMetallic);
            data.AccentSmoothness = ReadFloat(d, "AccentSmoothness", data.AccentSmoothness);
            data.AccentEmission = ReadFloat(d, "AccentEmission", data.AccentEmission);

            data.GlowingEyes = ReadBool(d, "GlowingEyes", true);
            data.UseOriginalEyeColor = ReadBool(d, "OrigEyeCol", false);
            if (d.ContainsKey("EyeStyle"))
            {
                int es = ReadInt(d, "EyeStyle", (int)MetalloidEyeStyle.GlowingCyberRing);
                data.EyeStyle = (es >= 0 && es < EyeStyleNames.Length)
                    ? (MetalloidEyeStyle)es
                    : MetalloidEyeStyle.SolidGlowingIris;
            }
            else
            {
                // Backwards compatibility with v1 cards
                bool pupilless = ReadBool(d, "Pupilless", true);
                data.EyeStyle = pupilless ? MetalloidEyeStyle.SolidGlowingIris : MetalloidEyeStyle.KeepOriginalPattern;
            }
            data.EyeGlowColor = ReadColor(d, "EyeCol", data.EyeGlowColor);
            data.EyeGlowIntensity = ReadFloat(d, "EyeIntensity", data.EyeGlowIntensity);
            data.EyeScleraMode = (ScleraMode)ReadInt(d, "ScleraMode", (int)ScleraMode.MatchAlloy);

            data.GlowingChestRings = ReadBool(d, "ChestRings", true);
            data.ChestRingScale = ReadFloat(d, "RingScale", 1.0f);
            data.ChestRingOffsetZ = ReadFloat(d, "RingOffsetZ", 0.0f);

            data.TransformProgress = Mathf.Clamp01(ReadFloat(d, "TFProgress", 1.0f));
            int dirVal = ReadInt(d, "TFDir", (int)MetalloidTransitionDirection.OrganicPatches);
            data.TransitionDirection = (dirVal >= 0 && dirVal < TransitionDirectionNames.Length)
                ? (MetalloidTransitionDirection)dirVal
                : MetalloidTransitionDirection.OrganicPatches;
            data.TransitionEdgeSoftness = Mathf.Clamp(ReadFloat(d, "TFSoft", 0.14f), 0.02f, 0.35f);
            data.TransitionSoftFade = ReadBool(d, "TFSoftFade", true);
            data.DissolveClothesDuringTF = ReadBool(d, "TFDissolve", false);
            data.GlowingTransitionEdge = ReadBool(d, "TFGlowEdge", false);
            data.TransformPlaySpeed = Mathf.Clamp(ReadFloat(d, "TFSpeed", 0.18f), 0.05f, 1.0f);

            return data;
        }

        private static void SaveColor(Dictionary<string, object> d, string prefix, Color c)
        {
            d[prefix + "R"] = c.r;
            d[prefix + "G"] = c.g;
            d[prefix + "B"] = c.b;
            d[prefix + "A"] = c.a;
        }

        private static Color ReadColor(Dictionary<string, object> d, string prefix, Color fallback)
        {
            return new Color(
                ReadFloat(d, prefix + "R", fallback.r),
                ReadFloat(d, prefix + "G", fallback.g),
                ReadFloat(d, prefix + "B", fallback.b),
                ReadFloat(d, prefix + "A", fallback.a)
            );
        }

        private static bool ReadBool(Dictionary<string, object> d, string key, bool fallback)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null)
            {
                try { return Convert.ToBoolean(v); } catch { }
            }
            return fallback;
        }

        private static int ReadInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null)
            {
                try { return Convert.ToInt32(v); } catch { }
            }
            return fallback;
        }

        private static float ReadFloat(Dictionary<string, object> d, string key, float fallback)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null)
            {
                try { return Convert.ToSingle(v); } catch { }
            }
            return fallback;
        }
    }
}
