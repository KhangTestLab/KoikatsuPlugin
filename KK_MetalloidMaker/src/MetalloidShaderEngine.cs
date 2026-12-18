using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KK_MetalloidMaker
{
    public class MetalloidShaderEngine
    {
        private class MaterialSnapshot
        {
            public Material MaterialRef;
            public Shader OriginalShader;
            public int RenderQueue;
            public string RenderTypeTag;

            public bool HasMainTex;
            public Texture MainTex;

            public bool HasAlphaMask;
            public Texture AlphaMask;

            public bool HasColor;
            public Color Color;

            public bool HasColor2;
            public Color Color2;

            public bool HasMetallic;
            public float Metallic;

            public bool HasGlossiness;
            public float Glossiness;

            public bool HasSpecColor;
            public Color SpecColor;

            public bool HasEmissionColor;
            public Color EmissionColor;
            public bool EmissionKeyword;

            public bool HasSpecularColor;
            public Color SpecularColor;

            public bool HasSpecularPower;
            public float SpecularPower;

            public bool HasRimColor;
            public Color RimColor;

            public bool HasRimPower;
            public float RimPower;

            public bool HasLineColor;
            public Color LineColor;

            public bool HasLineWidth;
            public float LineWidth;

            public bool HasCutoff;
            public float Cutoff;

            public bool HasMode;
            public float Mode;

            public bool HasSrcBlend;
            public float SrcBlend;

            public bool HasDstBlend;
            public float DstBlend;

            public bool HasZWrite;
            public float ZWrite;

            public bool AlphaTestKeyword;
            public bool AlphaBlendKeyword;
            public bool AlphaPremultiplyKeyword;
        }

        private class RendererProbeSnapshot
        {
            public Renderer RendererRef;
            public Transform OriginalProbeAnchor;
            public ReflectionProbeUsage OriginalProbeUsage;
        }

        private class RendererVisibilitySnapshot
        {
            public Renderer RendererRef;
            public bool OriginalEnabled;
        }

        private class AnalyzedTexture
        {
            public Texture2D Texture;
            public bool HasMeaningfulAlpha;
        }

        private const string ProbeObjectName = "KK_Metalloid_ChromeProbe";

        private readonly Dictionary<int, MaterialSnapshot> _snapshots = new Dictionary<int, MaterialSnapshot>();
        private readonly Dictionary<int, RendererProbeSnapshot> _probeSnapshots = new Dictionary<int, RendererProbeSnapshot>();
        private readonly Dictionary<int, RendererVisibilitySnapshot> _visibilitySnapshots = new Dictionary<int, RendererVisibilitySnapshot>();
        private readonly MetalloidRingBuilder _ringBuilder = new MetalloidRingBuilder();

        private GameObject _probeObj;
        private ReflectionProbe _probe;

        private static readonly Dictionary<string, AnalyzedTexture> _whiteAlphaTexCache = new Dictionary<string, AnalyzedTexture>();
        private static readonly Dictionary<string, AnalyzedTexture> _cyberEyeTexCache = new Dictionary<string, AnalyzedTexture>();

        private static Shader _standardPbrShader;
        private static Shader _standardSpecShader;

        private static Shader GetStandardPbrShader()
        {
            if (_standardPbrShader == null)
                _standardPbrShader = Shader.Find("Standard");
            return _standardPbrShader;
        }

        private static Shader GetStandardSpecShader()
        {
            if (_standardSpecShader == null)
                _standardSpecShader = Shader.Find("Standard (Specular setup)");
            if (_standardSpecShader == null)
                _standardSpecShader = GetStandardPbrShader();
            return _standardSpecShader;
        }

        public void Apply(ChaControl chaControl, MetalloidData data)
        {
            if (chaControl == null || data == null)
                return;

            CleanupDestroyedSnapshots();

            if (!data.Enabled)
            {
                RestoreAll();
                return;
            }

            // Configure dedicated character-scoped Liquid-Chrome ReflectionProbe
            UpdateChromeProbe(chaControl, data);

            // 1. Face (+ hide flat 2D nose shadow line & eyeshadow decal so the 3D chrome nose and eye sockets stay pure alloy)
            ApplyToRenderer(chaControl.rendFace, data.ApplyToFace, data, false, false);
            SetRendererHidden(chaControl.rendNose, data.ApplyToFace);
            if (chaControl.objHead != null)
            {
                Renderer[] headRenderers = chaControl.objHead.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < headRenderers.Length; i++)
                {
                    Renderer hr = headRenderers[i];
                    if (hr == null || hr == chaControl.rendFace)
                        continue;
                    string hn = hr.name != null ? hr.name.ToLowerInvariant() : string.Empty;
                    if (hn.Contains("eyeshadow") || hn.Contains("noseline") || hn.Contains("nose"))
                    {
                        SetRendererHidden(hr, data.ApplyToFace);
                    }
                }
            }

            // 2. Body (+ fingernails / sub-meshes under objBody)
            ApplyToRenderer(chaControl.rendBody, data.ApplyToBody, data, false, false);
            if (chaControl.objBody != null)
            {
                Renderer[] bodyRenderers = chaControl.objBody.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    Renderer r = bodyRenderers[i];
                    if (r == null || r == chaControl.rendBody)
                        continue;
                    if (r.name != null && r.name.StartsWith("KK_Metalloid_"))
                        continue;
                    string n = r.name != null ? r.name.ToLowerInvariant() : string.Empty;
                    if (n.Contains("nail") || n.Contains("body") || n.Contains("nip") || n.Contains("limb"))
                    {
                        ApplyToRenderer(r, data.ApplyToBody, data, false, false);
                    }
                }
            }

            // 3. Hair (smart alpha check prevents solid sculpted hair from disappearing)
            ApplyToGameObjectArray(chaControl.objHair, data.ApplyToHair, data, true, false);

            // 4. Eyebrows, Eyelashes & Nose line
            ApplyToBrowsAndLashes(chaControl, data);

            // 5. Eyes (Glowing Aqua-Cyan Metalloid Iris + Sclera)
            ApplyToEyes(chaControl, data);

            // 6. Clothes
            ApplyToGameObjectArray(chaControl.objClothes, data.ApplyToClothes, data, true, data.UseAccentForGear);

            // 7. Accessories
            ApplyToGameObjectArray(chaControl.objAccessory, data.ApplyToAccessories, data, true, data.UseAccentForGear);

            // 8. Signature Glowing Cyan Chest Rings
            _ringBuilder.UpdateRings(chaControl, data);
        }

        public void RestoreAll()
        {
            _ringBuilder.DestroyRings();
            DestroyChromeProbe();
            RestoreAllProbeAnchors();
            RestoreAllVisibility();

            List<int> keys = new List<int>(_snapshots.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                MaterialSnapshot snap;
                if (_snapshots.TryGetValue(keys[i], out snap) && snap != null)
                {
                    RestoreMaterial(snap);
                }
            }
            _snapshots.Clear();
        }

        private void SetRendererHidden(Renderer renderer, bool hide)
        {
            if (renderer == null)
                return;

            int id = renderer.GetInstanceID();
            if (hide)
            {
                if (!_visibilitySnapshots.ContainsKey(id))
                {
                    _visibilitySnapshots[id] = new RendererVisibilitySnapshot
                    {
                        RendererRef = renderer,
                        OriginalEnabled = renderer.enabled
                    };
                }
                renderer.enabled = false;
            }
            else
            {
                RendererVisibilitySnapshot vs;
                if (_visibilitySnapshots.TryGetValue(id, out vs) && vs != null)
                {
                    if (vs.RendererRef != null)
                        vs.RendererRef.enabled = vs.OriginalEnabled;
                    _visibilitySnapshots.Remove(id);
                }
            }
        }

        private void RestoreAllVisibility()
        {
            foreach (KeyValuePair<int, RendererVisibilitySnapshot> kv in _visibilitySnapshots)
            {
                if (kv.Value != null && kv.Value.RendererRef != null)
                {
                    kv.Value.RendererRef.enabled = kv.Value.OriginalEnabled;
                }
            }
            _visibilitySnapshots.Clear();
        }

        private void UpdateChromeProbe(ChaControl chaControl, MetalloidData data)
        {
            if (data.ReflectionStyle == MetalloidReflectionStyle.SceneEnvironmentOnly ||
                data.ShaderMode == MetalloidShaderMode.KoikatsuToonMetallic)
            {
                DestroyChromeProbe();
                RestoreAllProbeAnchors();
                return;
            }

            if (_probeObj == null)
            {
                Transform existing = chaControl.transform.Find(ProbeObjectName);
                if (existing != null)
                    UnityEngine.Object.Destroy(existing.gameObject);

                _probeObj = new GameObject(ProbeObjectName);
                _probeObj.transform.SetParent(chaControl.transform, false);
                _probeObj.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                _probeObj.transform.localRotation = Quaternion.identity;

                _probe = _probeObj.AddComponent<ReflectionProbe>();
                _probe.mode = ReflectionProbeMode.Custom;
                _probe.boxProjection = false;
                _probe.size = new Vector3(12f, 12f, 12f);
                _probe.importance = 1000;
                _probe.blendDistance = 0f;
            }

            Cubemap cube = MetalloidCubemapFactory.GetCubemap(data.ReflectionStyle);
            _probe.mode = ReflectionProbeMode.Custom;
            _probe.customBakedTexture = cube;
            _probe.intensity = Mathf.Clamp(data.ReflectionIntensity, 0.2f, 3.5f);
            _probe.enabled = (cube != null);
        }

        private void DestroyChromeProbe()
        {
            if (_probeObj != null)
            {
                UnityEngine.Object.Destroy(_probeObj);
                _probeObj = null;
                _probe = null;
            }
        }

        private void BindRendererToProbe(Renderer renderer, MetalloidData data)
        {
            if (renderer == null)
                return;

            if (_probe == null || !_probe.enabled ||
                data.ReflectionStyle == MetalloidReflectionStyle.SceneEnvironmentOnly ||
                data.ShaderMode == MetalloidShaderMode.KoikatsuToonMetallic)
            {
                RestoreRendererProbeAnchor(renderer);
                return;
            }

            int id = renderer.GetInstanceID();
            if (!_probeSnapshots.ContainsKey(id))
            {
                RendererProbeSnapshot ps = new RendererProbeSnapshot();
                ps.RendererRef = renderer;
                ps.OriginalProbeAnchor = renderer.probeAnchor;
                ps.OriginalProbeUsage = renderer.reflectionProbeUsage;
                _probeSnapshots[id] = ps;
            }

            renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
            renderer.probeAnchor = _probe.transform;
        }

        private void RestoreRendererProbeAnchor(Renderer renderer)
        {
            if (renderer == null)
                return;

            int id = renderer.GetInstanceID();
            RendererProbeSnapshot ps;
            if (_probeSnapshots.TryGetValue(id, out ps) && ps != null)
            {
                if (ps.RendererRef != null)
                {
                    ps.RendererRef.probeAnchor = ps.OriginalProbeAnchor;
                    ps.RendererRef.reflectionProbeUsage = ps.OriginalProbeUsage;
                }
                _probeSnapshots.Remove(id);
            }
        }

        private void RestoreAllProbeAnchors()
        {
            foreach (KeyValuePair<int, RendererProbeSnapshot> kv in _probeSnapshots)
            {
                if (kv.Value != null && kv.Value.RendererRef != null)
                {
                    kv.Value.RendererRef.probeAnchor = kv.Value.OriginalProbeAnchor;
                    kv.Value.RendererRef.reflectionProbeUsage = kv.Value.OriginalProbeUsage;
                }
            }
            _probeSnapshots.Clear();
        }

        private void CleanupDestroyedSnapshots()
        {
            List<int> dead = null;
            foreach (KeyValuePair<int, MaterialSnapshot> kv in _snapshots)
            {
                if (kv.Value == null || kv.Value.MaterialRef == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(kv.Key);
                }
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++)
                    _snapshots.Remove(dead[i]);
            }

            List<int> deadProbes = null;
            foreach (KeyValuePair<int, RendererProbeSnapshot> kv in _probeSnapshots)
            {
                if (kv.Value == null || kv.Value.RendererRef == null)
                {
                    if (deadProbes == null) deadProbes = new List<int>();
                    deadProbes.Add(kv.Key);
                }
            }
            if (deadProbes != null)
            {
                for (int i = 0; i < deadProbes.Count; i++)
                    _probeSnapshots.Remove(deadProbes[i]);
            }

            List<int> deadVis = null;
            foreach (KeyValuePair<int, RendererVisibilitySnapshot> kv in _visibilitySnapshots)
            {
                if (kv.Value == null || kv.Value.RendererRef == null)
                {
                    if (deadVis == null) deadVis = new List<int>();
                    deadVis.Add(kv.Key);
                }
            }
            if (deadVis != null)
            {
                for (int i = 0; i < deadVis.Count; i++)
                    _visibilitySnapshots.Remove(deadVis[i]);
            }
        }

        private void ApplyToGameObjectArray(GameObject[] objs, bool enabled, MetalloidData data, bool checkAlphaCutout, bool useAccent)
        {
            if (objs == null)
                return;

            for (int i = 0; i < objs.Length; i++)
            {
                GameObject go = objs[i];
                if (go == null)
                    continue;

                Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    ApplyToRenderer(renderers[r], enabled, data, checkAlphaCutout, useAccent);
                }
            }
        }

        private void ApplyToBrowsAndLashes(ChaControl chaControl, MetalloidData data)
        {
            // Keep Koikatsu's native transparent shader on eyebrows & eyelashes so their delicate alpha
            // shapes never turn into opaque black quads — tint them directly into a matching metalloid tone.
            Renderer[] browLashRenderers = new Renderer[]
            {
                chaControl.rendEyebrow,
                chaControl.rendEyelineUp,
                chaControl.rendEyelineDown
            };

            for (int i = 0; i < browLashRenderers.Length; i++)
            {
                Renderer r = browLashRenderers[i];
                if (r == null)
                    continue;

                RestoreRendererProbeAnchor(r);

                Material[] mats = r.materials;
                if (mats == null)
                    continue;

                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null)
                        continue;

                    if (!data.ApplyToBrowsLashes)
                    {
                        RestoreByMaterial(mat);
                        continue;
                    }

                    MaterialSnapshot snap = EnsureSnapshot(mat);

                    // Restore original transparent shader if previously changed
                    if (snap.OriginalShader != null && mat.shader != snap.OriginalShader)
                    {
                        mat.shader = snap.OriginalShader;
                    }
                    if (snap.HasMainTex && mat.HasProperty("_MainTex"))
                        mat.SetTexture("_MainTex", snap.MainTex);

                    // Sleek metalloid-matching color (slightly deeper than base alloy so brows/lashes remain readable)
                    float alpha = snap.HasColor ? snap.Color.a : 1f;
                    Color browCol = new Color(
                        data.AlloyColor.r * 0.55f,
                        data.AlloyColor.g * 0.55f,
                        data.AlloyColor.b * 0.55f,
                        alpha);

                    if (mat.HasProperty("_Color"))
                        mat.SetColor("_Color", browCol);
                    if (mat.HasProperty("_Color2"))
                        mat.SetColor("_Color2", browCol);
                    if (mat.HasProperty("_ShadowColor"))
                        mat.SetColor("_ShadowColor", browCol);
                }
            }
        }

        private void ApplyToEyes(ChaControl chaControl, MetalloidData data)
        {
            // 1. Iris renderers (rendEye)
            if (chaControl.rendEye != null)
            {
                for (int i = 0; i < chaControl.rendEye.Length; i++)
                {
                    Renderer r = chaControl.rendEye[i];
                    if (r == null)
                        continue;

                    Material[] mats = r.materials;
                    if (mats == null)
                        continue;

                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null)
                            continue;

                        if (!data.GlowingEyes)
                        {
                            RestoreByMaterial(mat);
                            continue;
                        }

                        MaterialSnapshot snap = EnsureSnapshot(mat);
                        ApplyGlowingEyeMaterial(mat, snap, data);
                    }
                }
            }

            // 2. Sclera / eye whites (rendEyeW)
            if (chaControl.rendEyeW != null)
            {
                for (int i = 0; i < chaControl.rendEyeW.Length; i++)
                {
                    Renderer r = chaControl.rendEyeW[i];
                    if (r == null)
                        continue;

                    Material[] mats = r.materials;
                    if (mats == null)
                        continue;

                    bool modifySclera = (data.GlowingEyes || data.ApplyToFace) && data.EyeScleraMode != ScleraMode.KeepWhite;
                    if (modifySclera)
                        BindRendererToProbe(r, data);
                    else
                        RestoreRendererProbeAnchor(r);

                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null)
                            continue;

                        if (!modifySclera)
                        {
                            RestoreByMaterial(mat);
                            continue;
                        }

                        MaterialSnapshot snap = EnsureSnapshot(mat);
                        if (data.EyeScleraMode == ScleraMode.DarkCyber)
                        {
                            // Deep glossy black sclera matching Cobalt, Lead Beta, Copper Gamma, Gold Delta
                            Color darkMetal = new Color(0.03f, 0.04f, 0.05f, 1f);
                            ApplyMetallicToMaterial(mat, snap, data, darkMetal, 0.85f, 0.88f, 0f, false);
                        }
                        else // MatchAlloy
                        {
                            ApplyMetallicToMaterial(mat, snap, data, data.AlloyColor, data.Metallic, data.Smoothness, data.AmbientFill, false);
                        }
                    }
                }
            }
        }

        private void ApplyToRenderer(Renderer renderer, bool enabled, MetalloidData data, bool checkAlphaCutout, bool useAccent)
        {
            if (renderer == null)
                return;

            if (enabled)
                BindRendererToProbe(renderer, data);
            else
                RestoreRendererProbeAnchor(renderer);

            Material[] mats = renderer.materials;
            if (mats == null)
                return;

            Color color = useAccent ? data.AccentColor : data.AlloyColor;
            float metallic = useAccent ? data.AccentMetallic : data.Metallic;
            float smoothness = useAccent ? data.AccentSmoothness : data.Smoothness;
            float emission = useAccent ? data.AccentEmission : data.AmbientFill;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null)
                    continue;

                if (!enabled)
                {
                    RestoreByMaterial(mat);
                    continue;
                }

                MaterialSnapshot snap = EnsureSnapshot(mat);
                ApplyMetallicToMaterial(mat, snap, data, color, metallic, smoothness, emission, checkAlphaCutout);
            }
        }

        private void ApplyMetallicToMaterial(
            Material mat,
            MaterialSnapshot snap,
            MetalloidData data,
            Color alloyColor,
            float metallic,
            float smoothness,
            float ambientFill,
            bool checkAlphaCutout)
        {
            if (data.ShaderMode == MetalloidShaderMode.KoikatsuToonMetallic)
            {
                if (snap.OriginalShader != null && mat.shader != snap.OriginalShader)
                {
                    mat.shader = snap.OriginalShader;
                }

                bool dummyCutout;
                ApplyStrippedOrOriginalTexture(mat, snap, data.StripOriginalTextures, checkAlphaCutout, out dummyCutout);

                if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", alloyColor);
                if (mat.HasProperty("_Color2"))
                    mat.SetColor("_Color2", alloyColor * 0.55f);

                Color specTint = Color.Lerp(Color.white, alloyColor, 0.30f) * (0.75f + metallic * 0.9f);
                if (mat.HasProperty("_SpecularColor"))
                    mat.SetColor("_SpecularColor", specTint);
                if (mat.HasProperty("_SpecularPower"))
                    mat.SetFloat("_SpecularPower", Mathf.Lerp(0.15f, 1.0f, smoothness));
                if (mat.HasProperty("_RimColor"))
                    mat.SetColor("_RimColor", Color.Lerp(alloyColor, Color.white, 0.55f));
                if (mat.HasProperty("_RimPower"))
                    mat.SetFloat("_RimPower", Mathf.Lerp(0.35f, 1.0f, metallic));
                if (mat.HasProperty("_LineColor"))
                    mat.SetColor("_LineColor", data.PreserveOutline ? data.OutlineColor : alloyColor * 0.2f);
                if (mat.HasProperty("_LineWidth"))
                    mat.SetFloat("_LineWidth", data.PreserveOutline ? Mathf.Max(snap.LineWidth, 0.5f) : 0.08f);
                return;
            }

            // Unity Standard PBR or Standard Specular metallic shader
            Shader targetShader = (data.ShaderMode == MetalloidShaderMode.UnityStandardSpecular)
                ? GetStandardSpecShader()
                : GetStandardPbrShader();

            if (targetShader != null && mat.shader != targetShader)
            {
                mat.shader = targetShader;
            }

            bool needsCutout = false;
            ApplyStrippedOrOriginalTexture(mat, snap, data.StripOriginalTextures, checkAlphaCutout, out needsCutout);

            if (mat.HasProperty("_Color"))
            {
                Color baseCol = alloyColor;
                baseCol.a = 1f;
                mat.SetColor("_Color", baseCol);
            }

            if (data.ShaderMode == MetalloidShaderMode.UnityStandardSpecular)
            {
                if (mat.HasProperty("_SpecColor"))
                {
                    Color spec = Color.Lerp(new Color(0.30f, 0.30f, 0.30f, 1f), alloyColor, metallic);
                    mat.SetColor("_SpecColor", spec);
                }
            }
            else
            {
                if (mat.HasProperty("_Metallic"))
                    mat.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            }

            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", Mathf.Clamp01(smoothness));

            if (ambientFill > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", alloyColor * ambientFill);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", Color.black);
            }

            ConfigureStandardRenderMode(mat, needsCutout, 0.40f);
        }

        private void ApplyGlowingEyeMaterial(Material mat, MaterialSnapshot snap, MetalloidData data)
        {
            Shader std = GetStandardPbrShader();
            if (std != null && mat.shader != std)
            {
                mat.shader = std;
            }

            bool useCutout = false;
            if (data.EyeStyle == MetalloidEyeStyle.KeepOriginalPattern)
            {
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", snap.MainTex);
                AnalyzedTexture check = GetAnalyzedWhiteTexture(snap.MainTex, snap.AlphaMask);
                useCutout = check != null && check.HasMeaningfulAlpha;
            }
            else if (data.EyeStyle == MetalloidEyeStyle.GlowingCyberRing)
            {
                AnalyzedTexture cyberTex = GetAnalyzedCyberEyeTexture(snap.MainTex, snap.AlphaMask);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", cyberTex != null ? cyberTex.Texture : Texture2D.whiteTexture);
                useCutout = cyberTex != null && cyberTex.HasMeaningfulAlpha;
            }
            else // SolidGlowingIris
            {
                AnalyzedTexture solidTex = GetAnalyzedWhiteTexture(snap.MainTex, snap.AlphaMask);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", solidTex != null ? solidTex.Texture : Texture2D.whiteTexture);
                useCutout = solidTex != null && solidTex.HasMeaningfulAlpha;
            }

            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", data.EyeGlowColor);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", 0.35f);

            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
            {
                Color hdrGlow = data.EyeGlowColor * Mathf.Max(0.2f, data.EyeGlowIntensity);
                hdrGlow.a = 1f;
                mat.SetColor("_EmissionColor", hdrGlow);
            }

            // Use emissive map equal to main texture so CyberRing inner detail also shows in emission!
            if (mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null);
            }

            ConfigureStandardRenderMode(mat, useCutout, 0.25f);
        }

        private void ApplyStrippedOrOriginalTexture(
            Material mat,
            MaterialSnapshot snap,
            bool strip,
            bool checkAlphaCutout,
            out bool needsCutout)
        {
            needsCutout = false;
            if (!mat.HasProperty("_MainTex"))
                return;

            if (!strip)
            {
                mat.SetTexture("_MainTex", snap.MainTex);
                if (checkAlphaCutout && snap.MainTex != null)
                {
                    AnalyzedTexture check = GetAnalyzedWhiteTexture(snap.MainTex, snap.AlphaMask);
                    needsCutout = check != null && check.HasMeaningfulAlpha;
                }
                return;
            }

            if (checkAlphaCutout && (snap.MainTex != null || snap.AlphaMask != null))
            {
                AnalyzedTexture analyzed = GetAnalyzedWhiteTexture(snap.MainTex, snap.AlphaMask);
                if (analyzed != null && analyzed.HasMeaningfulAlpha)
                {
                    mat.SetTexture("_MainTex", analyzed.Texture);
                    needsCutout = true;
                    return;
                }
            }

            // Solid opaque liquid-chrome surface (zero alpha holes!)
            mat.SetTexture("_MainTex", Texture2D.whiteTexture);
            needsCutout = false;
        }

        private static void ConfigureStandardRenderMode(Material mat, bool cutout, float cutoffValue)
        {
            if (cutout)
            {
                if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 1f);
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.One);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 1);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoffValue);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 2450;
            }
            else
            {
                if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 0f);
                mat.SetOverrideTag("RenderType", "");
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.One);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = -1;
            }
        }

        private MaterialSnapshot EnsureSnapshot(Material mat)
        {
            int id = mat.GetInstanceID();
            MaterialSnapshot snap;
            if (_snapshots.TryGetValue(id, out snap) && snap != null && snap.MaterialRef == mat)
            {
                return snap;
            }

            snap = new MaterialSnapshot();
            snap.MaterialRef = mat;
            snap.OriginalShader = mat.shader;
            snap.RenderQueue = mat.renderQueue;
            snap.RenderTypeTag = mat.GetTag("RenderType", false, "");

            if (mat.HasProperty("_MainTex")) { snap.HasMainTex = true; snap.MainTex = mat.GetTexture("_MainTex"); }
            if (mat.HasProperty("_AlphaMask")) { snap.HasAlphaMask = true; snap.AlphaMask = mat.GetTexture("_AlphaMask"); }
            if (mat.HasProperty("_Color")) { snap.HasColor = true; snap.Color = mat.GetColor("_Color"); }
            if (mat.HasProperty("_Color2")) { snap.HasColor2 = true; snap.Color2 = mat.GetColor("_Color2"); }
            if (mat.HasProperty("_Metallic")) { snap.HasMetallic = true; snap.Metallic = mat.GetFloat("_Metallic"); }
            if (mat.HasProperty("_Glossiness")) { snap.HasGlossiness = true; snap.Glossiness = mat.GetFloat("_Glossiness"); }
            if (mat.HasProperty("_SpecColor")) { snap.HasSpecColor = true; snap.SpecColor = mat.GetColor("_SpecColor"); }
            if (mat.HasProperty("_EmissionColor")) { snap.HasEmissionColor = true; snap.EmissionColor = mat.GetColor("_EmissionColor"); }
            snap.EmissionKeyword = mat.IsKeywordEnabled("_EMISSION");

            if (mat.HasProperty("_SpecularColor")) { snap.HasSpecularColor = true; snap.SpecularColor = mat.GetColor("_SpecularColor"); }
            if (mat.HasProperty("_SpecularPower")) { snap.HasSpecularPower = true; snap.SpecularPower = mat.GetFloat("_SpecularPower"); }
            if (mat.HasProperty("_RimColor")) { snap.HasRimColor = true; snap.RimColor = mat.GetColor("_RimColor"); }
            if (mat.HasProperty("_RimPower")) { snap.HasRimPower = true; snap.RimPower = mat.GetFloat("_RimPower"); }
            if (mat.HasProperty("_LineColor")) { snap.HasLineColor = true; snap.LineColor = mat.GetColor("_LineColor"); }
            if (mat.HasProperty("_LineWidth")) { snap.HasLineWidth = true; snap.LineWidth = mat.GetFloat("_LineWidth"); }

            if (mat.HasProperty("_Cutoff")) { snap.HasCutoff = true; snap.Cutoff = mat.GetFloat("_Cutoff"); }
            if (mat.HasProperty("_Mode")) { snap.HasMode = true; snap.Mode = mat.GetFloat("_Mode"); }
            if (mat.HasProperty("_SrcBlend")) { snap.HasSrcBlend = true; snap.SrcBlend = mat.GetFloat("_SrcBlend"); }
            if (mat.HasProperty("_DstBlend")) { snap.HasDstBlend = true; snap.DstBlend = mat.GetFloat("_DstBlend"); }
            if (mat.HasProperty("_ZWrite")) { snap.HasZWrite = true; snap.ZWrite = mat.GetFloat("_ZWrite"); }

            snap.AlphaTestKeyword = mat.IsKeywordEnabled("_ALPHATEST_ON");
            snap.AlphaBlendKeyword = mat.IsKeywordEnabled("_ALPHABLEND_ON");
            snap.AlphaPremultiplyKeyword = mat.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON");

            _snapshots[id] = snap;
            return snap;
        }

        private void RestoreByMaterial(Material mat)
        {
            if (mat == null)
                return;

            int id = mat.GetInstanceID();
            MaterialSnapshot snap;
            if (_snapshots.TryGetValue(id, out snap) && snap != null)
            {
                RestoreMaterial(snap);
                _snapshots.Remove(id);
            }
        }

        private static void RestoreMaterial(MaterialSnapshot snap)
        {
            Material mat = snap.MaterialRef;
            if (mat == null)
                return;

            if (snap.OriginalShader != null && mat.shader != snap.OriginalShader)
            {
                mat.shader = snap.OriginalShader;
            }

            if (snap.HasMainTex && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", snap.MainTex);
            if (snap.HasAlphaMask && mat.HasProperty("_AlphaMask")) mat.SetTexture("_AlphaMask", snap.AlphaMask);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
            if (snap.HasColor && mat.HasProperty("_Color")) mat.SetColor("_Color", snap.Color);
            if (snap.HasColor2 && mat.HasProperty("_Color2")) mat.SetColor("_Color2", snap.Color2);
            if (snap.HasMetallic && mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", snap.Metallic);
            if (snap.HasGlossiness && mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", snap.Glossiness);
            if (snap.HasSpecColor && mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", snap.SpecColor);
            if (snap.HasEmissionColor && mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", snap.EmissionColor);

            if (snap.EmissionKeyword) mat.EnableKeyword("_EMISSION");
            else mat.DisableKeyword("_EMISSION");

            if (snap.HasSpecularColor && mat.HasProperty("_SpecularColor")) mat.SetColor("_SpecularColor", snap.SpecularColor);
            if (snap.HasSpecularPower && mat.HasProperty("_SpecularPower")) mat.SetFloat("_SpecularPower", snap.SpecularPower);
            if (snap.HasRimColor && mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", snap.RimColor);
            if (snap.HasRimPower && mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", snap.RimPower);
            if (snap.HasLineColor && mat.HasProperty("_LineColor")) mat.SetColor("_LineColor", snap.LineColor);
            if (snap.HasLineWidth && mat.HasProperty("_LineWidth")) mat.SetFloat("_LineWidth", snap.LineWidth);

            if (snap.HasCutoff && mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", snap.Cutoff);
            if (snap.HasMode && mat.HasProperty("_Mode")) mat.SetFloat("_Mode", snap.Mode);
            if (snap.HasSrcBlend && mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", snap.SrcBlend);
            if (snap.HasDstBlend && mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", snap.DstBlend);
            if (snap.HasZWrite && mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", snap.ZWrite);

            if (snap.AlphaTestKeyword) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
            if (snap.AlphaBlendKeyword) mat.EnableKeyword("_ALPHABLEND_ON"); else mat.DisableKeyword("_ALPHABLEND_ON");
            if (snap.AlphaPremultiplyKeyword) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON"); else mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            mat.SetOverrideTag("RenderType", snap.RenderTypeTag ?? "");
            mat.renderQueue = snap.RenderQueue;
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

        /// <summary>
        /// Reads _MainTex (and optional _AlphaMask), detects whether meaningful cutout alpha exists
        /// (both transparent and opaque regions present), and builds a cached white-RGB texture.
        /// Prevents solid hair meshes with unused alpha=0 from turning invisible.
        /// </summary>
        private static AnalyzedTexture GetAnalyzedWhiteTexture(Texture mainTex, Texture alphaMask)
        {
            int id1 = mainTex != null ? mainTex.GetInstanceID() : 0;
            int id2 = alphaMask != null ? alphaMask.GetInstanceID() : 0;
            string key = id1 + "_" + id2;

            AnalyzedTexture cached;
            if (_whiteAlphaTexCache.TryGetValue(key, out cached) && cached != null && cached.Texture != null)
            {
                return cached;
            }

            Texture primary = mainTex != null ? mainTex : alphaMask;
            if (primary == null)
            {
                return new AnalyzedTexture { Texture = Texture2D.whiteTexture, HasMeaningfulAlpha = false };
            }

            try
            {
                int w = Mathf.Clamp(primary.width, 4, 512);
                int h = Mathf.Clamp(primary.height, 4, 512);

                Color32[] mainPx = mainTex != null ? ReadPixelsViaRT(mainTex, w, h) : null;
                Color32[] maskPx = alphaMask != null ? ReadPixelsViaRT(alphaMask, w, h) : null;

                int total = w * h;
                int lowCount = 0;
                int highCount = 0;
                Color32[] outPx = new Color32[total];

                for (int i = 0; i < total; i++)
                {
                    byte a = 255;
                    if (mainPx != null && maskPx != null)
                    {
                        // Combine main alpha and alphaMask red channel cleanly
                        int ma = mainPx[i].a;
                        int mk = maskPx[i].r;
                        a = (byte)((ma * mk) / 255);
                    }
                    else if (maskPx != null)
                    {
                        a = maskPx[i].r;
                    }
                    else if (mainPx != null)
                    {
                        a = mainPx[i].a;
                    }

                    if (a < 80) lowCount++;
                    else if (a > 180) highCount++;

                    outPx[i] = new Color32(255, 255, 255, a);
                }

                // Only treat as cutout if BOTH transparent AND opaque areas genuinely exist
                int threshold = Mathf.Max(4, total / 200); // 0.5%
                bool hasMeaningfulAlpha = (lowCount >= threshold) && (highCount >= threshold);

                Texture2D finalTex;
                if (hasMeaningfulAlpha)
                {
                    finalTex = new Texture2D(w, h, TextureFormat.ARGB32, false);
                    finalTex.SetPixels32(outPx);
                    finalTex.Apply(false, true);
                }
                else
                {
                    finalTex = Texture2D.whiteTexture;
                }

                AnalyzedTexture res = new AnalyzedTexture
                {
                    Texture = finalTex,
                    HasMeaningfulAlpha = hasMeaningfulAlpha
                };
                _whiteAlphaTexCache[key] = res;
                return res;
            }
            catch (Exception ex)
            {
                MetalloidMakerPlugin.LogWarning("Texture alpha analysis fallback: " + ex.Message);
                return new AnalyzedTexture { Texture = Texture2D.whiteTexture, HasMeaningfulAlpha = false };
            }
        }

        /// <summary>
        /// Generates a crisp glowing optical-sensor iris texture (bright glowing outer iris ring +
        /// deeper glowing inner core) while preserving Koikatsu's exact iris alpha silhouette.
        /// Matches Cobalt Omega & Lead Beta's optical sensor eyes.
        /// </summary>
        private static AnalyzedTexture GetAnalyzedCyberEyeTexture(Texture mainTex, Texture alphaMask)
        {
            int id1 = mainTex != null ? mainTex.GetInstanceID() : 0;
            int id2 = alphaMask != null ? alphaMask.GetInstanceID() : 0;
            string key = "cyber_" + id1 + "_" + id2;

            AnalyzedTexture cached;
            if (_cyberEyeTexCache.TryGetValue(key, out cached) && cached != null && cached.Texture != null)
            {
                return cached;
            }

            AnalyzedTexture baseAlpha = GetAnalyzedWhiteTexture(mainTex, alphaMask);
            int size = 128;

            try
            {
                Color32[] alphaSrc = null;
                if (baseAlpha.HasMeaningfulAlpha && baseAlpha.Texture != null && baseAlpha.Texture != Texture2D.whiteTexture)
                {
                    alphaSrc = ReadPixelsViaRT(baseAlpha.Texture, size, size);
                }

                // Compute bounding center of visible iris pixels so the optical ring centers accurately
                float cx = 0.5f;
                float cy = 0.5f;
                float maxR = 0.42f;
                if (alphaSrc != null)
                {
                    float sumX = 0f, sumY = 0f;
                    int cnt = 0;
                    float minX = 1f, maxX = 0f, minY = 1f, maxY = 0f;
                    for (int y = 0; y < size; y++)
                    {
                        float fy = (y + 0.5f) / size;
                        for (int x = 0; x < size; x++)
                        {
                            if (alphaSrc[y * size + x].a > 128)
                            {
                                float fx = (x + 0.5f) / size;
                                sumX += fx;
                                sumY += fy;
                                cnt++;
                                if (fx < minX) minX = fx;
                                if (fx > maxX) maxX = fx;
                                if (fy < minY) minY = fy;
                                if (fy > maxY) maxY = fy;
                            }
                        }
                    }
                    if (cnt > 16)
                    {
                        cx = sumX / cnt;
                        cy = sumY / cnt;
                        maxR = Mathf.Max(0.15f, Mathf.Min(maxX - minX, maxY - minY) * 0.5f);
                    }
                }

                Color32[] outPx = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float fy = (y + 0.5f) / size;
                    for (int x = 0; x < size; x++)
                    {
                        float fx = (x + 0.5f) / size;
                        int idx = y * size + x;
                        byte a = (alphaSrc != null) ? alphaSrc[idx].a : (byte)255;

                        float dx = (fx - cx) / maxR;
                        float dy = (fy - cy) / maxR;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);

                        // Bright outer ring (r ~ 0.42..0.92), crisp subtle optical-sensor pupil dip (r < 0.36), soft edge rim
                        float shade = 1.0f;
                        if (r < 0.28f)
                            shade = 0.42f;
                        else if (r < 0.38f)
                            shade = Mathf.Lerp(0.42f, 1.0f, (r - 0.28f) / 0.10f);
                        else if (r > 0.88f)
                            shade = Mathf.Lerp(1.0f, 0.55f, Mathf.Clamp01((r - 0.88f) / 0.16f));

                        byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(shade * 255f), 0, 255);
                        outPx[idx] = new Color32(v, v, v, a);
                    }
                }

                Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
                tex.SetPixels32(outPx);
                tex.Apply(false, true);

                AnalyzedTexture res = new AnalyzedTexture
                {
                    Texture = tex,
                    HasMeaningfulAlpha = baseAlpha.HasMeaningfulAlpha
                };
                _cyberEyeTexCache[key] = res;
                return res;
            }
            catch (Exception ex)
            {
                MetalloidMakerPlugin.LogWarning("Cyber eye texture fallback: " + ex.Message);
                return baseAlpha;
            }
        }
    }
}
