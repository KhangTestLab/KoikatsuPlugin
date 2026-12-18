using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KK_MetalloidMaker
{
    public enum MetalloidTransitionDirection
    {
        OrganicPatches = 0,
        Asymmetric107933077 = 1,
        BottomUp = 2,
        TopDown = 3,
        CoreOutward = 4
    }

    /// <summary>
    /// Real-Time Sprites/Default + BakeMesh Liquid-Chrome Progressive Transformation Engine (v2.3).
    /// Because Koikatsu's compiled Standard shader strips _METALLICGLOSSMAP and _ALPHABLEND_ON,
    /// this engine renders the partial metallic overlay using Unity's always-included "Sprites/Default"
    /// shader (100% guaranteed SrcAlpha OneMinusSrcAlpha smooth alpha feathering!) with real-time
    /// camera-reactive Liquid-Mercury Chrome lighting computed per-vertex in LateUpdate().
    /// The underlying human meshes remain 100% untouched on Koikatsu's native matte anime shaders!
    /// All overlay shells live in a separate world-root container outside ChaControl so other plugins
    /// (OverlayMods / MaterialEditor) never scan or conflict with them.
    /// </summary>
    public class MetalloidTransitionEngine
    {
        private const int MapSize = 256;

        private class ChromeShellEntry
        {
            public int SourceRendererId;
            public Renderer SourceRenderer;
            public SkinnedMeshRenderer SourceSkinned;
            public MeshFilter SourceMeshFilter;

            public GameObject ShellObject;
            public MeshFilter ShellMeshFilter;
            public MeshRenderer ShellMeshRenderer;
            public Mesh BakedMesh;
            public Material ShellMaterial;
            public Texture2D MaskTexture;
            public Color32[] WorkPixels;

            public byte[] SourceAlpha;
            public bool HasSourceAlpha;
            public float[] SpatialU;
            public float[] SpatialY;
            public float[] SpatialDistChest;
            public float[] NoiseOrganic;
            public float[] NoiseBlocky;

            public bool IsFace;
            public bool IsHair;
            public bool IsClothes;
            public bool HasAnyVisibleMetal;

            // Latest alloy parameters for real-time LateUpdate vertex chrome shading
            public Color AlloyColor;
            public float Metallic;
            public float Smoothness;
            public float AmbientFill;
            public float ChromeBrightness;
            public bool BrightStudio;

            // Reusable vertex arrays to minimize GC allocations in LateUpdate
            public Color32[] CachedVertColors;
        }

        private class DissolveClothCache
        {
            public int MaterialId;
            public Color32[] OrigAlbedo;
            public byte[] OrigAlpha;
            public float[] SpatialU;
            public float[] SpatialY;
            public float[] SpatialDistChest;
            public float[] NoiseBlocky;
            public Texture2D WorkTex;
            public Color32[] WorkPx;
        }

        private GameObject _worldShellRoot;
        private readonly Dictionary<int, ChromeShellEntry> _shells = new Dictionary<int, ChromeShellEntry>();
        private readonly Dictionary<int, DissolveClothCache> _dissolveCache = new Dictionary<int, DissolveClothCache>();

        private static Shader _alphaBlendShader;

        private static Shader GetGuaranteedAlphaShader()
        {
            if (_alphaBlendShader == null)
                _alphaBlendShader = Shader.Find("Sprites/Default");
            if (_alphaBlendShader == null)
                _alphaBlendShader = Shader.Find("UI/Default");
            if (_alphaBlendShader == null)
                _alphaBlendShader = Shader.Find("Particles/Alpha Blended");
            return _alphaBlendShader;
        }

        private GameObject EnsureWorldShellRoot(ChaControl chaControl)
        {
            if (_worldShellRoot != null)
                return _worldShellRoot;

            string suffix = chaControl != null ? chaControl.GetInstanceID().ToString() : "0";
            _worldShellRoot = new GameObject("KK_Metalloid_ShellWorldRoot_" + suffix);
            _worldShellRoot.transform.position = Vector3.zero;
            _worldShellRoot.transform.rotation = Quaternion.identity;
            _worldShellRoot.transform.localScale = Vector3.one;
            return _worldShellRoot;
        }

        /// <summary>
        /// Called every LateUpdate while 0 < TransformProgress < 1.
        /// Bakes the live posed/animated/blendshaped mesh and computes real-time view-space
        /// Liquid-Mercury Chrome lighting into vertex colors on our Sprites/Default overlay shells.
        /// </summary>
        public void UpdateRealTimeShells()
        {
            if (_shells.Count == 0)
                return;

            Camera cam = GetActiveCamera();
            Vector3 camPos = cam != null ? cam.transform.position : new Vector3(0f, 1.3f, 2.5f);
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            Vector3 camForward = cam != null ? cam.transform.forward : Vector3.forward;

            // Key light positioned slightly above and to the upper-right of the camera for gorgeous specular highlights
            Vector3 keyLightDir = (-camForward * 0.72f + camUp * 0.62f + camRight * 0.30f).normalized;
            Vector3 rimLightDir = (-camForward * 0.35f + camUp * 0.55f - camRight * 0.75f).normalized;

            foreach (KeyValuePair<int, ChromeShellEntry> kv in _shells)
            {
                ChromeShellEntry entry = kv.Value;
                if (entry == null || entry.SourceRenderer == null || entry.ShellObject == null)
                    continue;

                bool shouldShow = entry.HasAnyVisibleMetal &&
                                  entry.SourceRenderer.enabled &&
                                  entry.SourceRenderer.gameObject.activeInHierarchy;

                if (entry.ShellObject.activeSelf != shouldShow)
                    entry.ShellObject.SetActive(shouldShow);

                if (!shouldShow)
                    continue;

                UpdateSingleShellGeometryAndChrome(entry, camPos, keyLightDir, rimLightDir);
            }
        }

        private static void UpdateSingleShellGeometryAndChrome(
            ChromeShellEntry entry,
            Vector3 camPos,
            Vector3 keyLightDir,
            Vector3 rimLightDir)
        {
            Transform srcT = entry.SourceRenderer.transform;
            Transform shellT = entry.ShellObject.transform;
            Mesh baked = entry.BakedMesh;

            bool isSkinned = (entry.SourceSkinned != null);
            if (isSkinned)
            {
                // Unity 5.6 BakeMesh bakes bone skinning, blendShapes, AND lossyScale into bakedMesh vertices.
                // Aligning shell position/rotation with localScale = Vector3.one gives exact 1:1 fit!
                entry.SourceSkinned.BakeMesh(baked);
                shellT.position = srcT.position;
                shellT.rotation = srcT.rotation;
                shellT.localScale = Vector3.one;
            }
            else if (entry.SourceMeshFilter != null && entry.SourceMeshFilter.sharedMesh != null)
            {
                Mesh srcMesh = entry.SourceMeshFilter.sharedMesh;
                if (baked.vertexCount != srcMesh.vertexCount && srcMesh.isReadable)
                {
                    baked.Clear();
                    baked.vertices = srcMesh.vertices;
                    baked.normals = srcMesh.normals;
                    baked.uv = srcMesh.uv;
                    baked.triangles = srcMesh.triangles;
                }
                shellT.position = srcT.position;
                shellT.rotation = srcT.rotation;
                shellT.localScale = srcT.lossyScale;
            }
            else
            {
                return;
            }

            Vector3[] verts = baked.vertices;
            if (verts == null || verts.Length == 0)
                return;

            Vector3[] norms = baked.normals;
            if (norms == null || norms.Length != verts.Length)
            {
                baked.RecalculateNormals();
                norms = baked.normals;
            }

            int vCount = verts.Length;
            // Push body shell 1.8mm outward along normals so high-curvature undersides (breasts/nipples)
            // never clip into the underlying body mesh; keep face tight at 0.65mm.
            float push = entry.IsFace ? 0.00065f : 0.0018f;

            // Push vertices slightly outward along normals to prevent Z-fighting with the untouched human mesh underneath
            if (isSkinned)
            {
                for (int i = 0; i < vCount; i++)
                {
                    verts[i].x += norms[i].x * push;
                    verts[i].y += norms[i].y * push;
                    verts[i].z += norms[i].z * push;
                }
                baked.vertices = verts;
            }

            if (entry.CachedVertColors == null || entry.CachedVertColors.Length != vCount)
            {
                entry.CachedVertColors = new Color32[vCount];
            }

            Color32[] cols = entry.CachedVertColors;
            Quaternion rot = shellT.rotation;
            Vector3 pos = shellT.position;

            Color alloy = entry.AlloyColor;
            float metallic = Mathf.Clamp01(entry.Metallic);
            float smooth = Mathf.Clamp01(entry.Smoothness);
            float chromeScale = Mathf.Clamp(entry.ChromeBrightness, 0.2f, 3.5f) * 0.56f;
            float ambFill = entry.AmbientFill;
            bool brightStudio = entry.BrightStudio;
            float specPow = Mathf.Lerp(10f, 84f, smooth * smooth);
            float specBoost = (0.45f + 0.95f * smooth) * (0.5f + 0.5f * metallic);

            // Specular highlight tint leans toward bright white-alloy for liquid mercury gleam
            float spR = Mathf.Lerp(alloy.r, 1.0f, 0.52f);
            float spG = Mathf.Lerp(alloy.g, 1.0f, 0.52f);
            float spB = Mathf.Lerp(alloy.b, 1.0f, 0.52f);

            for (int i = 0; i < vCount; i++)
            {
                Vector3 wn = rot * norms[i];
                float nLen = wn.magnitude;
                if (nLen > 1e-5f) wn /= nLen;
                else wn = Vector3.up;

                Vector3 wp = pos + (rot * verts[i]);
                Vector3 viewDir = camPos - wp;
                float vLen = viewDir.magnitude;
                if (vLen > 1e-5f) viewDir /= vLen;
                else viewDir = Vector3.forward;

                float ndotv = wn.x * viewDir.x + wn.y * viewDir.y + wn.z * viewDir.z;

                // Keep all front & curved-under surfaces (such as the underside of breasts) 100% solid;
                // hardware ZTest against the solid body underneath already rejects true backfaces!
                if (ndotv < -0.55f)
                {
                    cols[i] = new Color32(0, 0, 0, 0);
                    continue;
                }
                byte vertAlpha = (ndotv < -0.35f)
                    ? (byte)Mathf.Clamp(Mathf.RoundToInt(((ndotv + 0.55f) / 0.20f) * 255f), 0, 255)
                    : (byte)255;

                float clampedNdotV = ndotv > 0f ? ndotv : 0f;

                // Reflection vector R = reflect(-V, N) = 2*(N.V)*N - V
                float twoNdotV = 2f * clampedNdotV;
                Vector3 refl = new Vector3(
                    twoNdotV * wn.x - viewDir.x,
                    twoNdotV * wn.y - viewDir.y,
                    twoNdotV * wn.z - viewDir.z);

                // Sample exact shared Liquid-Mercury Studio Chrome dome!
                Color env = MetalloidCubemapFactory.EvaluateStudioChrome(refl, brightStudio);
                float envLum = env.r * chromeScale;

                // Smooth liquid-mercury Fresnel contour falloff at grazing edges (clean chrome depth without sooty black patches)
                float contour = 0.34f + 0.66f * Mathf.Pow(clampedNdotV, 0.48f);

                // Primary + secondary glossy specular highlights
                Vector3 h1 = keyLightDir + viewDir;
                float h1Len = h1.magnitude;
                float ndoth1 = h1Len > 1e-5f ? Mathf.Max(0f, (wn.x * h1.x + wn.y * h1.y + wn.z * h1.z) / h1Len) : 0f;
                float spec1 = Mathf.Pow(ndoth1, specPow) * specBoost;

                Vector3 h2 = rimLightDir + viewDir;
                float h2Len = h2.magnitude;
                float ndoth2 = h2Len > 1e-5f ? Mathf.Max(0f, (wn.x * h2.x + wn.y * h2.y + wn.z * h2.z) / h2Len) : 0f;
                float spec2 = Mathf.Pow(ndoth2, specPow * 0.65f) * (specBoost * 0.45f);

                float totalSpec = spec1 + spec2;
                float baseTerm = envLum * contour + ambFill;

                float cr = alloy.r * baseTerm + spR * totalSpec;
                float cg = alloy.g * baseTerm + spG * totalSpec;
                float cb = alloy.b * baseTerm + spB * totalSpec;

                // Soft filmic tone-map rolloff so chrome highlights gleam smoothly without harsh clipping
                cr = cr / (1f + cr * 0.30f);
                cg = cg / (1f + cg * 0.30f);
                cb = cb / (1f + cb * 0.30f);

                cols[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cr * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cg * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cb * 255f), 0, 255),
                    vertAlpha);
            }

            baked.colors32 = cols;
        }

        private static Camera GetActiveCamera()
        {
            if (Camera.main != null && Camera.main.isActiveAndEnabled)
                return Camera.main;
            if (Camera.current != null)
                return Camera.current;
            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].isActiveAndEnabled)
                    return all[i];
            }
            return null;
        }

        public void RemoveShellForRenderer(Renderer sourceRenderer)
        {
            if (sourceRenderer == null)
                return;
            int id = sourceRenderer.GetInstanceID();
            ChromeShellEntry entry;
            if (_shells.TryGetValue(id, out entry))
            {
                DestroyShellEntry(entry);
                _shells.Remove(id);
            }
        }

        public void DisposeAll()
        {
            foreach (KeyValuePair<int, ChromeShellEntry> kv in _shells)
            {
                DestroyShellEntry(kv.Value);
            }
            _shells.Clear();

            if (_worldShellRoot != null)
            {
                UnityEngine.Object.Destroy(_worldShellRoot);
                _worldShellRoot = null;
            }

            foreach (KeyValuePair<int, DissolveClothCache> kv in _dissolveCache)
            {
                if (kv.Value != null && kv.Value.WorkTex != null)
                {
                    UnityEngine.Object.Destroy(kv.Value.WorkTex);
                }
            }
            _dissolveCache.Clear();
        }

        private static void DestroyShellEntry(ChromeShellEntry entry)
        {
            if (entry == null) return;
            if (entry.ShellObject != null) UnityEngine.Object.Destroy(entry.ShellObject);
            if (entry.BakedMesh != null) UnityEngine.Object.Destroy(entry.BakedMesh);
            if (entry.ShellMaterial != null) UnityEngine.Object.Destroy(entry.ShellMaterial);
            if (entry.MaskTexture != null) UnityEngine.Object.Destroy(entry.MaskTexture);
        }

        /// <summary>
        /// Updates the soft-feathered alpha patch mask texture for an overlay shell.
        /// The source human mesh is NEVER modified during partial transformation!
        /// </summary>
        public void UpdateChromeShell(
            ChaControl chaControl,
            Renderer sourceRenderer,
            MetalloidData data,
            Color alloyColor,
            float metallic,
            float smoothness,
            float ambientFill,
            bool isFace,
            bool isHair,
            bool isClothes)
        {
            if (chaControl == null || sourceRenderer == null || data == null)
                return;

            ChromeShellEntry entry = GetOrCreateShell(chaControl, sourceRenderer, isFace, isHair, isClothes);
            if (entry == null || entry.ShellMaterial == null)
                return;

            entry.AlloyColor = alloyColor;
            entry.Metallic = metallic;
            entry.Smoothness = smoothness;
            entry.AmbientFill = ambientFill;
            entry.ChromeBrightness = data.ReflectionIntensity;
            entry.BrightStudio = (data.ReflectionStyle == MetalloidReflectionStyle.BrightMirrorStudio);

            // For body mesh when wearing clothes (not dissolving), mask out areas covered by clothes via reflection-safe texBodyAlphaMask
            byte[] bodyClothMask = null;
            Texture liveBodyAlphaMask = (sourceRenderer == chaControl.rendBody && !data.DissolveClothesDuringTF)
                ? MetalloidShaderEngine.GetBodyAlphaMaskSafe(chaControl)
                : null;
            if (liveBodyAlphaMask != null)
            {
                bool hasClothes = false;
                if (chaControl.objClothes != null)
                {
                    for (int ci = 0; ci < chaControl.objClothes.Length; ci++)
                    {
                        if (chaControl.objClothes[ci] != null && chaControl.objClothes[ci].activeInHierarchy)
                        {
                            hasClothes = true;
                            break;
                        }
                    }
                }
                if (hasClothes)
                {
                    try
                    {
                        Color32[] bmPx = ReadPixelsViaRT(liveBodyAlphaMask, MapSize, MapSize);
                        if (bmPx != null && bmPx.Length == MapSize * MapSize)
                        {
                            bodyClothMask = new byte[bmPx.Length];
                            for (int bi = 0; bi < bmPx.Length; bi++)
                                bodyClothMask[bi] = bmPx[bi].r;
                        }
                    }
                    catch { }
                }
            }

            float progress = Mathf.Clamp01(data.TransformProgress);
            float softness = Mathf.Clamp(data.TransitionEdgeSoftness, 0.02f, 0.35f);
            MetalloidTransitionDirection dir = data.TransitionDirection;
            bool softFade = data.TransitionSoftFade;
            bool glowEdge = data.GlowingTransitionEdge;
            Color edgeCol = data.EyeGlowColor;

            // Sweep calibrated so Progress=0.0 is 0%, Progress=0.12 is ~12% metal patches, Progress=1.0 is 100%
            float sweep = Mathf.Lerp(-softness * 0.5f, 1.0f + softness * 0.5f, progress);

            int total = MapSize * MapSize;
            byte[] srcA = entry.SourceAlpha;
            float[] spU = entry.SpatialU;
            float[] spY = entry.SpatialY;
            float[] spDist = entry.SpatialDistChest;
            float[] nOrg = entry.NoiseOrganic;
            Color32[] wPx = entry.WorkPixels;

            byte edgeR = (byte)Mathf.Clamp(Mathf.RoundToInt(edgeCol.r * 255f), 0, 255);
            byte edgeG = (byte)Mathf.Clamp(Mathf.RoundToInt(edgeCol.g * 255f), 0, 255);
            byte edgeB = (byte)Mathf.Clamp(Mathf.RoundToInt(edgeCol.b * 255f), 0, 255);

            bool anyVisible = false;

            for (int i = 0; i < total; i++)
            {
                float field = EvaluateField(dir, spU[i], spY[i], spDist[i], nOrg[i], isFace, isHair);
                float t = Mathf.Clamp01((sweep - field) / softness);

                float alphaF;
                if (softFade)
                {
                    // Silky smooth airbrushed feathering (exact Image 2 & 104932034 look!)
                    alphaF = t * t * (3f - 2f * t);
                }
                else
                {
                    alphaF = (t >= 0.5f) ? 1f : 0f;
                }

                byte baseAlpha = srcA[i];
                if (bodyClothMask != null)
                    baseAlpha = (byte)((baseAlpha * bodyClothMask[i]) / 255);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alphaF * baseAlpha), 0, 255);
                if (a > 4) anyVisible = true;

                // Subtle dark penumbra at outer feathered edge (just like Marble_Dragon's 104932034 p30-31!)
                // Or optional glowing cyan edge right on the frontier
                byte r = 255, g = 255, b = 255;
                if (glowEdge && t > 0.15f && t < 0.85f)
                {
                    float band = Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 2.8f);
                    r = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, edgeR, band));
                    g = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, edgeG, band));
                    b = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, edgeB, band));
                }
                else if (softFade && t > 0.05f && t < 0.65f)
                {
                    float penumbra = Mathf.Lerp(0.90f, 1.0f, (t - 0.05f) / 0.60f);
                    byte pv = (byte)Mathf.RoundToInt(penumbra * 255f);
                    r = pv; g = pv; b = pv;
                }

                wPx[i] = new Color32(r, g, b, a);
            }

            entry.HasAnyVisibleMetal = anyVisible;
            if (!anyVisible)
            {
                if (entry.ShellObject != null) entry.ShellObject.SetActive(false);
                return;
            }

            entry.MaskTexture.SetPixels32(wPx);
            entry.MaskTexture.Apply(false, false);

            if (entry.ShellMaterial.HasProperty("_MainTex"))
                entry.ShellMaterial.SetTexture("_MainTex", entry.MaskTexture);
            if (entry.ShellMaterial.HasProperty("_Color"))
                entry.ShellMaterial.SetColor("_Color", Color.white);
        }

        /// <summary>
        /// Dissolves clothing cleanly using Sprites/Default (guaranteed real alpha cutout in Koikatsu!).
        /// </summary>
        public void ApplyClothingDissolve(
            ChaControl chaControl,
            Renderer renderer,
            Material mat,
            Texture origMainTex,
            Texture origAlphaMask,
            Color origTint,
            MetalloidData data)
        {
            if (mat == null || renderer == null || chaControl == null)
                return;

            DissolveClothCache cache = GetOrBuildDissolveCache(chaControl, renderer, mat, origMainTex, origAlphaMask, origTint);
            if (cache == null)
                return;

            float progress = Mathf.Clamp01(data.TransformProgress);
            float softness = Mathf.Clamp(data.TransitionEdgeSoftness, 0.02f, 0.35f);
            float sweep = Mathf.Lerp(-softness * 0.5f, 1.0f + softness * 0.5f, progress);
            bool glowEdge = data.GlowingTransitionEdge;
            Color edgeCol = data.EyeGlowColor;

            float edgeR = edgeCol.r * 255f;
            float edgeG = edgeCol.g * 255f;
            float edgeB = edgeCol.b * 255f;

            int total = MapSize * MapSize;
            for (int i = 0; i < total; i++)
            {
                float field = EvaluateField(data.TransitionDirection, cache.SpatialU[i], cache.SpatialY[i], cache.SpatialDistChest[i], cache.NoiseBlocky[i], false, false);
                float dissolveT = Mathf.Clamp01((sweep - field) / (softness * 0.6f));
                byte a = cache.OrigAlpha[i];
                if (dissolveT > 0.50f)
                    a = 0;

                byte r = cache.OrigAlbedo[i].r;
                byte g = cache.OrigAlbedo[i].g;
                byte b = cache.OrigAlbedo[i].b;

                if (glowEdge && dissolveT > 0.28f && dissolveT <= 0.52f && a > 0)
                {
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(dissolveT - 0.42f) / 0.14f);
                    r = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(r, edgeR, rim)), 0, 255);
                    g = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(g, edgeG, rim)), 0, 255);
                    b = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(b, edgeB, rim)), 0, 255);
                }

                cache.WorkPx[i] = new Color32(r, g, b, a);
            }

            cache.WorkTex.SetPixels32(cache.WorkPx);
            cache.WorkTex.Apply(false, false);

            Shader alphaShader = GetGuaranteedAlphaShader();
            if (alphaShader != null && mat.shader != alphaShader)
                mat.shader = alphaShader;

            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.92f, 0.92f, 0.92f, 1f));
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", cache.WorkTex);
            mat.renderQueue = 3002;
        }

        private static float EvaluateField(
            MetalloidTransitionDirection dir,
            float spU,
            float spY,
            float spDist,
            float noise,
            bool isFace,
            bool isHair)
        {
            switch (dir)
            {
                case MetalloidTransitionDirection.OrganicPatches:
                    return Mathf.Clamp01(noise * 0.82f + (1f - spY) * 0.12f + (spU * 0.5f + 0.5f) * 0.06f);

                case MetalloidTransitionDirection.BottomUp:
                    return Mathf.Clamp01(spY * 0.88f + noise * 0.12f);

                case MetalloidTransitionDirection.TopDown:
                    return Mathf.Clamp01((1.0f - spY) * 0.88f + noise * 0.12f);

                case MetalloidTransitionDirection.CoreOutward:
                    return Mathf.Clamp01(spDist * 0.84f + noise * 0.16f);

                case MetalloidTransitionDirection.Asymmetric107933077:
                default:
                    float asymX = (spU * 0.5f + 0.5f);
                    if (isFace)
                        return Mathf.Clamp01(0.58f + (1.0f - spY) * 0.28f + asymX * 0.10f + (noise - 0.5f) * 0.10f);
                    if (isHair)
                        return Mathf.Clamp01(0.48f + asymX * 0.36f + (1.0f - spY) * 0.10f + (noise - 0.5f) * 0.12f);
                    return Mathf.Clamp01(spY * 0.68f + (noise - 0.5f) * 0.14f);
            }
        }

        private ChromeShellEntry GetOrCreateShell(
            ChaControl chaControl,
            Renderer sourceRenderer,
            bool isFace,
            bool isHair,
            bool isClothes)
        {
            int id = sourceRenderer.GetInstanceID();
            ChromeShellEntry entry;
            if (_shells.TryGetValue(id, out entry) && entry != null && entry.ShellObject != null && entry.ShellMeshRenderer != null)
            {
                return entry;
            }

            if (entry != null)
            {
                DestroyShellEntry(entry);
                _shells.Remove(id);
            }

            SkinnedMeshRenderer srcSmr = sourceRenderer as SkinnedMeshRenderer;
            MeshFilter srcMf = sourceRenderer.GetComponent<MeshFilter>();
            Mesh srcMesh = srcSmr != null ? srcSmr.sharedMesh : (srcMf != null ? srcMf.sharedMesh : null);
            if (srcMesh == null)
                return null;

            GameObject root = EnsureWorldShellRoot(chaControl);
            GameObject shellObj = new GameObject("KK_Metalloid_Shell_" + sourceRenderer.name);
            shellObj.layer = sourceRenderer.gameObject.layer;
            shellObj.transform.SetParent(root.transform, false);

            Mesh bakedMesh = new Mesh();
            bakedMesh.name = "KK_Metalloid_Baked_" + sourceRenderer.name;
            bakedMesh.MarkDynamic();

            Shader alphaShader = GetGuaranteedAlphaShader();
            Material shellMat = new Material(alphaShader);
            shellMat.name = "KK_Metalloid_AlphaMat_" + sourceRenderer.name;
            shellMat.renderQueue = 3001;

            MeshFilter shellMf = shellObj.AddComponent<MeshFilter>();
            shellMf.sharedMesh = bakedMesh;

            MeshRenderer shellMr = shellObj.AddComponent<MeshRenderer>();
            shellMr.shadowCastingMode = ShadowCastingMode.Off;
            shellMr.receiveShadows = false;
            shellMr.lightProbeUsage = LightProbeUsage.Off;
            shellMr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            int subCount = Mathf.Max(1, srcMesh.subMeshCount);
            Material[] mats = new Material[subCount];
            for (int i = 0; i < subCount; i++) mats[i] = shellMat;
            shellMr.sharedMaterials = mats;

            entry = new ChromeShellEntry();
            entry.SourceRendererId = id;
            entry.SourceRenderer = sourceRenderer;
            entry.SourceSkinned = srcSmr;
            entry.SourceMeshFilter = srcMf;
            entry.ShellObject = shellObj;
            entry.ShellMeshFilter = shellMf;
            entry.ShellMeshRenderer = shellMr;
            entry.BakedMesh = bakedMesh;
            entry.ShellMaterial = shellMat;
            entry.IsFace = isFace;
            entry.IsHair = isHair;
            entry.IsClothes = isClothes;

            int total = MapSize * MapSize;
            entry.SourceAlpha = new byte[total];
            entry.SpatialU = new float[total];
            entry.SpatialY = new float[total];
            entry.SpatialDistChest = new float[total];
            entry.NoiseOrganic = new float[total];
            entry.NoiseBlocky = new float[total];
            entry.WorkPixels = new Color32[total];

            ExtractSourceAlpha(sourceRenderer, entry);
            BuildSpatialMapsAndNoise(chaControl, sourceRenderer, srcMesh, id, entry.SpatialU, entry.SpatialY, entry.SpatialDistChest, entry.NoiseOrganic, entry.NoiseBlocky);

            entry.MaskTexture = new Texture2D(MapSize, MapSize, TextureFormat.RGBA32, false);
            entry.MaskTexture.name = "KK_Metalloid_Mask_" + id;
            entry.MaskTexture.wrapMode = TextureWrapMode.Clamp;
            entry.MaskTexture.filterMode = FilterMode.Bilinear;

            _shells[id] = entry;
            return entry;
        }

        private static void ExtractSourceAlpha(Renderer sourceRenderer, ChromeShellEntry entry)
        {
            int total = MapSize * MapSize;
            for (int i = 0; i < total; i++) entry.SourceAlpha[i] = 255;
            entry.HasSourceAlpha = false;

            if (!entry.IsHair && !entry.IsClothes)
                return;

            try
            {
                Material srcMat = sourceRenderer.sharedMaterial;
                if (srcMat == null) return;

                Texture mainTex = srcMat.HasProperty("_MainTex") ? srcMat.GetTexture("_MainTex") : null;
                Texture alphaMask = srcMat.HasProperty("_AlphaMask") ? srcMat.GetTexture("_AlphaMask") : null;
                if (mainTex == null && alphaMask == null) return;

                Color32[] mainPx = mainTex != null ? ReadPixelsViaRT(mainTex, MapSize, MapSize) : null;
                Color32[] maskPx = alphaMask != null ? ReadPixelsViaRT(alphaMask, MapSize, MapSize) : null;

                int lowA = 0, highA = 0;
                byte[] tempA = new byte[total];
                for (int i = 0; i < total; i++)
                {
                    byte a = 255;
                    if (mainPx != null && maskPx != null) a = (byte)((mainPx[i].a * maskPx[i].r) / 255);
                    else if (maskPx != null) a = maskPx[i].r;
                    else if (mainPx != null) a = mainPx[i].a;

                    if (a < 80) lowA++;
                    else if (a > 180) highA++;
                    tempA[i] = a;
                }

                int thresh = Mathf.Max(4, total / 200);
                if (lowA >= thresh && highA >= thresh)
                {
                    entry.HasSourceAlpha = true;
                    entry.SourceAlpha = tempA;
                }
            }
            catch { }
        }

        private DissolveClothCache GetOrBuildDissolveCache(
            ChaControl chaControl,
            Renderer renderer,
            Material mat,
            Texture origMainTex,
            Texture origAlphaMask,
            Color origTint)
        {
            int id = mat.GetInstanceID();
            DissolveClothCache cache;
            if (_dissolveCache.TryGetValue(id, out cache) && cache != null && cache.WorkTex != null)
                return cache;

            cache = new DissolveClothCache();
            cache.MaterialId = id;
            int total = MapSize * MapSize;
            cache.OrigAlbedo = new Color32[total];
            cache.OrigAlpha = new byte[total];
            cache.SpatialU = new float[total];
            cache.SpatialY = new float[total];
            cache.SpatialDistChest = new float[total];
            cache.NoiseBlocky = new float[total];
            cache.WorkPx = new Color32[total];

            Color32[] mainPx = origMainTex != null ? ReadPixelsViaRT(origMainTex, MapSize, MapSize) : null;
            Color32[] maskPx = origAlphaMask != null ? ReadPixelsViaRT(origAlphaMask, MapSize, MapSize) : null;

            int lowA = 0, highA = 0;
            for (int i = 0; i < total; i++)
            {
                if (mainPx != null)
                {
                    cache.OrigAlbedo[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mainPx[i].r * origTint.r), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mainPx[i].g * origTint.g), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mainPx[i].b * origTint.b), 0, 255),
                        255);
                }
                else
                {
                    cache.OrigAlbedo[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(origTint.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(origTint.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(origTint.b * 255f), 0, 255),
                        255);
                }

                byte a = 255;
                if (mainPx != null && maskPx != null) a = (byte)((mainPx[i].a * maskPx[i].r) / 255);
                else if (maskPx != null) a = maskPx[i].r;
                else if (mainPx != null) a = mainPx[i].a;

                if (a < 80) lowA++;
                else if (a > 180) highA++;
                cache.OrigAlpha[i] = a;
            }

            if (lowA < Mathf.Max(4, total / 200) || highA < Mathf.Max(4, total / 200))
            {
                for (int i = 0; i < total; i++) cache.OrigAlpha[i] = 255;
            }

            SkinnedMeshRenderer smr = renderer as SkinnedMeshRenderer;
            MeshFilter mf = renderer.GetComponent<MeshFilter>();
            Mesh mesh = smr != null ? smr.sharedMesh : (mf != null ? mf.sharedMesh : null);
            float[] dummyOrg = new float[total];
            BuildSpatialMapsAndNoise(chaControl, renderer, mesh, id, cache.SpatialU, cache.SpatialY, cache.SpatialDistChest, dummyOrg, cache.NoiseBlocky);

            cache.WorkTex = new Texture2D(MapSize, MapSize, TextureFormat.RGBA32, false);
            cache.WorkTex.name = "KK_Metalloid_ClothDissolve_" + id;
            cache.WorkTex.wrapMode = TextureWrapMode.Clamp;
            cache.WorkTex.filterMode = FilterMode.Bilinear;

            _dissolveCache[id] = cache;
            return cache;
        }

        /// <summary>
        /// Rasterizes 3D character-space coordinates onto the 256x256 UV grid and evaluates
        /// seamless 3D Perlin noise directly from 3D position (x, y, z), followed by 8-pass
        /// seam dilation so UV seams (such as under the breasts) are 100% seamless and butter-smooth!
        /// </summary>
        private static void BuildSpatialMapsAndNoise(
            ChaControl chaControl,
            Renderer renderer,
            Mesh mesh,
            int seedId,
            float[] spatialU,
            float[] spatialY,
            float[] spatialDistChest,
            float[] noiseOrganic,
            float[] noiseBlocky)
        {
            int total = MapSize * MapSize;
            float seedOff = (seedId & 63) * 0.113f;

            // Default UV fallback (used only if mesh is unreadable)
            for (int y = 0; y < MapSize; y++)
            {
                float fy = (float)y / (MapSize - 1);
                int by = y / 6;
                for (int x = 0; x < MapSize; x++)
                {
                    float fx = (float)x / (MapSize - 1);
                    int idx = y * MapSize + x;
                    spatialU[idx] = fx * 2f - 1f;
                    spatialY[idx] = fy;
                    float dx = fx - 0.5f;
                    float dy = fy - 0.68f;
                    spatialDistChest[idx] = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 1.4f);

                    float n1 = Mathf.PerlinNoise(fx * 3.5f + 1.3f + seedOff, fy * 3.5f + 2.7f + seedOff);
                    float n2 = Mathf.PerlinNoise(fx * 7.5f + 5.9f, fy * 7.5f + 4.1f);
                    noiseOrganic[idx] = Mathf.Clamp01(((n1 * 0.65f + n2 * 0.35f) - 0.18f) / 0.64f);

                    int bx = x / 6;
                    float h = Hash2D(bx, by);
                    float bP = Mathf.PerlinNoise(bx * 0.35f + 5.1f, by * 0.35f + 8.3f);
                    noiseBlocky[idx] = Mathf.Clamp01(bP * 0.65f + h * 0.35f);
                }
            }

            if (mesh == null || !mesh.isReadable)
                return;

            try
            {
                Vector3[] verts = mesh.vertices;
                Vector2[] uvs = mesh.uv;
                int[] tris = mesh.triangles;
                if (verts == null || uvs == null || tris == null || verts.Length == 0 || uvs.Length != verts.Length)
                    return;

                Transform root = chaControl.transform;
                Transform renT = renderer.transform;

                float charMinY = 0.0f;
                float charMaxY = 1.58f;
                if (chaControl.rendBody != null)
                {
                    Bounds b = chaControl.rendBody.bounds;
                    float localBot = root.InverseTransformPoint(b.min).y;
                    float localTop = root.InverseTransformPoint(b.max).y;
                    if (localTop - localBot > 0.5f)
                    {
                        charMinY = localBot;
                        charMaxY = localTop + 0.14f;
                    }
                }
                float charSpanY = Mathf.Max(0.8f, charMaxY - charMinY);

                float minX = float.MaxValue, maxX = float.MinValue;
                Vector3[] charPos = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 wp = renT.TransformPoint(verts[i]);
                    Vector3 lp = root.InverseTransformPoint(wp);
                    charPos[i] = lp;
                    if (lp.x < minX) minX = lp.x;
                    if (lp.x > maxX) maxX = lp.x;
                }

                float spanX = Mathf.Max(0.10f, maxX - minX);
                Vector3 chestCenter = new Vector3(0f, charMinY + charSpanY * 0.72f, 0.04f);

                bool[] filled = new bool[total];
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int i0 = tris[t];
                    int i1 = tris[t + 1];
                    int i2 = tris[t + 2];

                    float x0 = Mathf.Repeat(uvs[i0].x, 1f) * (MapSize - 1);
                    float y0 = Mathf.Repeat(uvs[i0].y, 1f) * (MapSize - 1);
                    float x1 = Mathf.Repeat(uvs[i1].x, 1f) * (MapSize - 1);
                    float y1 = Mathf.Repeat(uvs[i1].y, 1f) * (MapSize - 1);
                    float x2 = Mathf.Repeat(uvs[i2].x, 1f) * (MapSize - 1);
                    float y2 = Mathf.Repeat(uvs[i2].y, 1f) * (MapSize - 1);

                    int minPx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2))), 0, MapSize - 1);
                    int maxPx = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2))), 0, MapSize - 1);
                    int minPy = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2))), 0, MapSize - 1);
                    int maxPy = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2))), 0, MapSize - 1);

                    if ((maxPx - minPx) > MapSize / 2 || (maxPy - minPy) > MapSize / 2)
                        continue;

                    float denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
                    if (Mathf.Abs(denom) < 1e-5f)
                        continue;
                    float invDenom = 1f / denom;

                    Vector3 p0 = charPos[i0];
                    Vector3 p1 = charPos[i1];
                    Vector3 p2 = charPos[i2];

                    for (int py = minPy; py <= maxPy; py++)
                    {
                        for (int px = minPx; px <= maxPx; px++)
                        {
                            float w0 = ((y1 - y2) * (px - x2) + (x2 - x1) * (py - y2)) * invDenom;
                            float w1 = ((y2 - y0) * (px - x2) + (x0 - x2) * (py - y2)) * invDenom;
                            float w2 = 1f - w0 - w1;

                            if (w0 >= -0.06f && w1 >= -0.06f && w2 >= -0.06f)
                            {
                                Vector3 p = p0 * w0 + p1 * w1 + p2 * w2;
                                int idx = py * MapSize + px;
                                spatialY[idx] = Mathf.Clamp01((p.y - charMinY) / charSpanY);
                                spatialU[idx] = Mathf.Clamp(((p.x - minX) / spanX) * 2f - 1f, -1f, 1f);
                                spatialDistChest[idx] = Mathf.Clamp01(Vector3.Distance(p, chestCenter) / (charSpanY * 0.72f));

                                // True 3D seamless noise (evaluated from 3D position p so UV seams under breasts have ZERO discontinuity!)
                                float nXY = Mathf.PerlinNoise(p.x * 3.8f + 11.3f, p.y * 3.8f + 4.7f);
                                float nZY = Mathf.PerlinNoise(p.z * 3.8f + 7.1f, p.y * 3.8f + 19.2f);
                                float nXZ = Mathf.PerlinNoise(p.x * 6.5f + 23.4f, p.z * 6.5f + 3.9f);
                                float combined = nXY * 0.45f + nZY * 0.35f + nXZ * 0.20f;
                                noiseOrganic[idx] = Mathf.Clamp01((combined - 0.20f) / 0.60f);

                                // 3D blocky noise for jagged cloth dissolution
                                int qx = Mathf.FloorToInt(p.x * 28f);
                                int qy = Mathf.FloorToInt(p.y * 28f);
                                int qz = Mathf.FloorToInt(p.z * 28f);
                                noiseBlocky[idx] = Hash2D(qx ^ (qz * 31), qy);

                                filled[idx] = true;
                            }
                        }
                    }
                }

                // 8-pass seam dilation so every UV border/gutter texel cleanly matches the adjacent mesh edge (eliminates breast seam steps!)
                bool[] nextFilled = new bool[total];
                Array.Copy(filled, nextFilled, total);
                for (int pass = 0; pass < 8; pass++)
                {
                    bool anyAdded = false;
                    for (int py = 1; py < MapSize - 1; py++)
                    {
                        for (int px = 1; px < MapSize - 1; px++)
                        {
                            int idx = py * MapSize + px;
                            if (filled[idx]) continue;

                            int nIdx = -1;
                            if (filled[idx - 1]) nIdx = idx - 1;
                            else if (filled[idx + 1]) nIdx = idx + 1;
                            else if (filled[idx - MapSize]) nIdx = idx - MapSize;
                            else if (filled[idx + MapSize]) nIdx = idx + MapSize;

                            if (nIdx >= 0)
                            {
                                spatialY[idx] = spatialY[nIdx];
                                spatialU[idx] = spatialU[nIdx];
                                spatialDistChest[idx] = spatialDistChest[nIdx];
                                noiseOrganic[idx] = noiseOrganic[nIdx];
                                noiseBlocky[idx] = noiseBlocky[nIdx];
                                nextFilled[idx] = true;
                                anyAdded = true;
                            }
                        }
                    }
                    Array.Copy(nextFilled, filled, total);
                    if (!anyAdded) break;
                }
            }
            catch (Exception ex)
            {
                MetalloidMakerPlugin.LogWarning("Spatial UV map fallback: " + ex.Message);
            }
        }

        private static float Hash2D(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n = n ^ (n >> 16);
            return (n & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }

        private static Color32[] ReadPixelsViaRT(Texture tex, int w, int h)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;

            Texture2D tmp = new Texture2D(w, h, TextureFormat.ARGB32, false);
            tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            Color32[] pixels = tmp.GetPixels32();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(tmp);
            return pixels;
        }
    }
}
