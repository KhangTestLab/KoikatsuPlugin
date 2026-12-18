using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace KK_MetalloidMaker
{
    public enum MetalloidReflectionStyle
    {
        LiquidMercuryTMSR = 0,
        BrightMirrorStudio = 1,
        SceneEnvironmentOnly = 2
    }

    /// <summary>
    /// Generates high-contrast procedural HDR/LDR studio chrome cubemaps so that
    /// Unity's Standard metallic shader renders true liquid-mercury reflections
    /// (broad glossy highlight bands + deep dark fresnel contours) in Character Maker
    /// and dark Studio maps without requiring external Reflection Probes or graphics mods.
    /// </summary>
    public static class MetalloidCubemapFactory
    {
        private static Cubemap _liquidMercuryCube;
        private static Cubemap _brightMirrorCube;

        public static Cubemap GetCubemap(MetalloidReflectionStyle style)
        {
            if (style == MetalloidReflectionStyle.BrightMirrorStudio)
            {
                if (_brightMirrorCube == null)
                    _brightMirrorCube = GenerateStudioCubemap(true);
                return _brightMirrorCube;
            }

            if (style == MetalloidReflectionStyle.LiquidMercuryTMSR)
            {
                if (_liquidMercuryCube == null)
                    _liquidMercuryCube = GenerateStudioCubemap(false);
                return _liquidMercuryCube;
            }

            return null;
        }

        private static Cubemap GenerateStudioCubemap(bool brightStudio)
        {
            const int size = 128;
            TextureFormat fmt = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf)
                ? TextureFormat.RGBAHalf
                : TextureFormat.RGBA32;

            Cubemap cube = new Cubemap(size, fmt, true);
            cube.name = brightStudio ? "KK_Metalloid_BrightMirrorCube" : "KK_Metalloid_LiquidMercuryCube";
            cube.wrapMode = TextureWrapMode.Clamp;
            cube.filterMode = FilterMode.Trilinear;

            CubemapFace[] faces = new CubemapFace[]
            {
                CubemapFace.PositiveX,
                CubemapFace.NegativeX,
                CubemapFace.PositiveY,
                CubemapFace.NegativeY,
                CubemapFace.PositiveZ,
                CubemapFace.NegativeZ
            };

            Color[] pixels = new Color[size * size];

            for (int f = 0; f < faces.Length; f++)
            {
                CubemapFace face = faces[f];
                for (int y = 0; y < size; y++)
                {
                    float v = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = ((x + 0.5f) / size) * 2f - 1f;
                        Vector3 dir = FaceUvToDirection(face, u, v).normalized;
                        pixels[y * size + x] = EvaluateStudioChrome(dir, brightStudio);
                    }
                }
                cube.SetPixels(pixels, face);
            }

            cube.Apply(true, true);
            return cube;
        }

        private static Vector3 FaceUvToDirection(CubemapFace face, float u, float v)
        {
            // Unity Cubemap face orientation convention (v increases downward in SetPixels)
            switch (face)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, -v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1f, -v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1f, v);
                case CubemapFace.NegativeY: return new Vector3(u, -1f, -v);
                case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f);
                case CubemapFace.NegativeZ: return new Vector3(-u, -v, -1f);
                default: return Vector3.up;
            }
        }

        /// <summary>
        /// Evaluates a high-contrast liquid-mercury photo-studio lighting dome.
        /// Symmetric vertical studio softboxes + overhead key ring separated by deep dark studio gaps
        /// create crisp gleaming highlight bands down limbs/breasts/hair and dark liquid-chrome silhouettes
        /// from any camera angle.
        /// </summary>
        private static Color EvaluateStudioChrome(Vector3 d, bool brightStudio)
        {
            float baseDark = brightStudio ? 0.14f : 0.022f;
            float lum = baseDark;

            // Elevation factor (-1 = floor, 0 = horizon, +1 = zenith)
            float y = d.y;

            // 1. Overhead studio key dome (gives smooth top-down sheen on hair, shoulders, chest, cheekbones)
            float topCap = Mathf.Clamp01((y - 0.35f) / 0.65f);
            lum += Mathf.Pow(topCap, 1.8f) * (brightStudio ? 1.55f : 1.35f);

            // 2. Primary symmetric vertical front & back key softboxes (creates the iconic vertical chrome bands
            //    running smoothly down thighs, stomach, breasts, and hair strands from any viewing angle)
            lum += SoftboxGlow(d, new Vector3(0.18f, 0.34f, 0.92f).normalized, 0.42f, 2.2f, brightStudio ? 1.85f : 2.15f);
            lum += SoftboxGlow(d, new Vector3(-0.18f, 0.34f, -0.92f).normalized, 0.42f, 2.2f, brightStudio ? 1.85f : 2.15f);

            // 3. Secondary sleek diagonal rim softboxes (gives hair curls and rounded forms secondary chrome ribbons
            //    while preserving dark vertical shadow troughs between the lights!)
            lum += SoftboxGlow(d, new Vector3(-0.78f, 0.25f, 0.57f).normalized, 0.30f, 3.0f, brightStudio ? 1.25f : 1.15f);
            lum += SoftboxGlow(d, new Vector3(0.78f, 0.25f, -0.57f).normalized, 0.30f, 3.0f, brightStudio ? 1.25f : 1.15f);

            // 4. Vertical studio strip lights along +/-X with sharp dark separation
            float az = Mathf.Atan2(d.x, d.z); // -pi .. pi
            float stripWave = Mathf.Abs(Mathf.Cos(az * 2f)); // 4 crisp vertical bands around horizon
            float horizonBand = Mathf.Exp(-Mathf.Pow((y - 0.08f) / 0.42f, 2f));
            float sharpStrip = Mathf.Pow(stripWave, brightStudio ? 3.5f : 6.5f) * horizonBand;
            lum += sharpStrip * (brightStudio ? 0.95f : 0.85f);

            // 5. Subtle lower studio bounce so under-bust / inner-thighs stay dark metallic instead of dead flat black
            float lowerBounce = Mathf.Clamp01((-y - 0.15f) / 0.85f);
            lum += lowerBounce * (brightStudio ? 0.16f : 0.065f);

            // Very slight cool-studio neutrality so colored alloys (Cobalt/Copper/Gold) stay pure and vivid
            return new Color(lum, lum, lum * 1.015f, 1f);
        }

        private static float SoftboxGlow(Vector3 dir, Vector3 center, float radiusCosFalloff, float sharpness, float intensity)
        {
            float dot = Vector3.Dot(dir, center);
            float minDot = 1f - radiusCosFalloff;
            if (dot <= minDot)
                return 0f;
            float t = (dot - minDot) / radiusCosFalloff;
            return Mathf.Pow(t, sharpness) * intensity;
        }
    }
}
