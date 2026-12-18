using System;
using System.Collections.Generic;
using KKAPI.Studio;
using KKAPI.Studio.UI;
using Studio;
using UniRx;
using UnityEngine;

namespace KK_MetalloidMaker
{
    public static class MetalloidStudioUI
    {
        public static bool ShowEditorWindow;
        private static Rect _windowRect = new Rect(320f, 80f, 370f, 680f);
        private static Vector2 _scrollPos = Vector2.zero;
        private static Texture2D _swatchTex;
        private static bool _registered;

        public static void Register()
        {
            if (_registered)
                return;
            _registered = true;

            CurrentStateCategory cat = StudioAPI.GetOrCreateCurrentStateCategory("Metalloid");

            cat.AddControl(new CurrentStateCategorySwitch(
                "Enable Metalloid",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null && ctrl.Data.Enabled;
                })).Value.Subscribe(delegate(bool v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (ctrl.Data.Enabled == v) return;
                        ctrl.Data.Enabled = v;
                        if (v) ctrl.ApplyNow();
                        else ctrl.RestoreOriginal();
                    });
                });

            cat.AddControl(new CurrentStateCategoryDropdown(
                "Metal Preset",
                MetalloidData.PresetNames,
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? (int)ctrl.Data.Preset : 0;
                })).Value.Subscribe(delegate(int idx)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if ((int)ctrl.Data.Preset == idx) return;
                        MetalloidPreset preset = (MetalloidPreset)idx;
                        ctrl.Data.ApplyPreset(preset);
                        if (preset != MetalloidPreset.Custom && !ctrl.Data.Enabled)
                            ctrl.Data.Enabled = true;
                        ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySlider(
                "Transform Progress",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? ctrl.Data.TransformProgress : 1.0f;
                },
                0f, 1f)).Value.Subscribe(delegate(float v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (Mathf.Abs(ctrl.Data.TransformProgress - v) < 0.0005f) return;
                        ctrl.StopTransition();
                        ctrl.Data.TransformProgress = v;
                        if (v > 0.001f && !ctrl.Data.Enabled)
                            ctrl.Data.Enabled = true;
                        ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategoryDropdown(
                "Chrome Reflection",
                MetalloidData.ReflectionStyleNames,
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? (int)ctrl.Data.ReflectionStyle : 0;
                })).Value.Subscribe(delegate(int idx)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if ((int)ctrl.Data.ReflectionStyle == idx) return;
                        ctrl.Data.ReflectionStyle = (MetalloidReflectionStyle)idx;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySlider(
                "Chrome Brightness",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? ctrl.Data.ReflectionIntensity : 2.05f;
                },
                0.2f, 3.5f)).Value.Subscribe(delegate(float v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (Mathf.Abs(ctrl.Data.ReflectionIntensity - v) < 0.0005f) return;
                        ctrl.Data.ReflectionIntensity = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySlider(
                "Metallic",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? ctrl.Data.Metallic : 0.94f;
                },
                0f, 1f)).Value.Subscribe(delegate(float v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (Mathf.Abs(ctrl.Data.Metallic - v) < 0.0005f) return;
                        ctrl.Data.Metallic = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySlider(
                "Smoothness",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? ctrl.Data.Smoothness : 0.93f;
                },
                0f, 1f)).Value.Subscribe(delegate(float v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (Mathf.Abs(ctrl.Data.Smoothness - v) < 0.0005f) return;
                        ctrl.Data.Smoothness = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySwitch(
                "Glowing Eyes",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null && ctrl.Data.GlowingEyes;
                })).Value.Subscribe(delegate(bool v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (ctrl.Data.GlowingEyes == v) return;
                        ctrl.Data.GlowingEyes = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySwitch(
                "Use Original Eye Color",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null && ctrl.Data.UseOriginalEyeColor;
                })).Value.Subscribe(delegate(bool v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (ctrl.Data.UseOriginalEyeColor == v) return;
                        ctrl.Data.UseOriginalEyeColor = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySwitch(
                "Glowing Cyan Rings",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null && ctrl.Data.GlowingChestRings;
                })).Value.Subscribe(delegate(bool v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (ctrl.Data.GlowingChestRings == v) return;
                        ctrl.Data.GlowingChestRings = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySlider(
                "Eye Glow",
                delegate(OCIChar c)
                {
                    MetalloidCharaController ctrl = GetController(c);
                    return ctrl != null ? ctrl.Data.EyeGlowIntensity : 2.00f;
                },
                0.2f, 4.0f)).Value.Subscribe(delegate(float v)
                {
                    ForEachSelected(delegate(MetalloidCharaController ctrl)
                    {
                        if (Mathf.Abs(ctrl.Data.EyeGlowIntensity - v) < 0.0005f) return;
                        ctrl.Data.EyeGlowIntensity = v;
                        if (ctrl.Data.Enabled) ctrl.ApplyNow();
                    });
                });

            cat.AddControl(new CurrentStateCategorySwitch(
                "Color & Region Window",
                delegate(OCIChar c) { return ShowEditorWindow; }))
                .Value.Subscribe(delegate(bool v) { ShowEditorWindow = v; });
        }

        public static void DrawStudioWindow()
        {
            if (!ShowEditorWindow || !StudioAPI.InsideStudio)
                return;

            _windowRect = GUILayout.Window(
                984721,
                _windowRect,
                DrawWindowContents,
                "Metalloid Maker v2.3 Studio Editor");

            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));
        }

        private static void DrawWindowContents(int id)
        {
            List<MetalloidCharaController> selected = new List<MetalloidCharaController>(
                StudioAPI.GetSelectedControllers<MetalloidCharaController>());

            if (selected.Count == 0)
            {
                GUILayout.Label("Select one or more characters in Studio Workspace to edit Metalloid properties.");
                GUILayout.Space(8f);
                if (GUILayout.Button("Close"))
                    ShowEditorWindow = false;
                GUI.DragWindow();
                return;
            }

            MetalloidCharaController primary = selected[0];
            MetalloidData d = primary.Data;
            bool changed = false;

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("Selected Characters: " + selected.Count);

            bool newEnabled = GUILayout.Toggle(d.Enabled, " Enable Metalloid");
            if (newEnabled != d.Enabled)
            {
                d.Enabled = newEnabled;
                changed = true;
            }

            GUILayout.Space(6f);
            GUILayout.Label("--- 5 Metal Sun Presets ---");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cobalt")) { ApplyPresetToAll(selected, MetalloidPreset.Cobalt); }
            if (GUILayout.Button("Silver")) { ApplyPresetToAll(selected, MetalloidPreset.Silver); }
            if (GUILayout.Button("Lead")) { ApplyPresetToAll(selected, MetalloidPreset.Lead); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copper")) { ApplyPresetToAll(selected, MetalloidPreset.Copper); }
            if (GUILayout.Button("Gold")) { ApplyPresetToAll(selected, MetalloidPreset.Gold); }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("--- Gradual Transformation (0% -> 100%) ---");
            float nextProg = DrawSlider("TF Progress", d.TransformProgress, 0f, 1f, ref changed);
            if (Mathf.Abs(nextProg - d.TransformProgress) > 0.0005f)
            {
                primary.StopTransition();
                d.TransformProgress = nextProg;
                if (nextProg > 0.001f) d.Enabled = true;
            }
            GUILayout.BeginHorizontal();
            string playLabel = primary.IsPlayingTransition ? "Pause TF" : "Play TF";
            if (GUILayout.Button(playLabel))
            {
                for (int i = 0; i < selected.Count; i++) selected[i].TogglePlayTransition();
            }
            if (GUILayout.Button("Reverse TF"))
            {
                for (int i = 0; i < selected.Count; i++) selected[i].StartPlayTransition(true);
            }
            if (GUILayout.Button("Mid 65%"))
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    selected[i].StopTransition();
                    selected[i].Data.ApplyStageBodyOnlyMidTF();
                    selected[i].ApplyNow();
                }
            }
            GUILayout.EndHorizontal();

            int tfDir = GUILayout.SelectionGrid((int)d.TransitionDirection, new string[] { "Patches", "Asym 1079", "Bottom-Up", "Top-Down", "Core-Out" }, 3);
            if (tfDir != (int)d.TransitionDirection)
            {
                d.TransitionDirection = (MetalloidTransitionDirection)tfDir;
                changed = true;
            }
            d.TransformPlaySpeed = DrawSlider("Play Speed", d.TransformPlaySpeed, 0.05f, 1.0f, ref changed);
            d.TransitionEdgeSoftness = DrawSlider("Edge Softness", d.TransitionEdgeSoftness, 0.02f, 0.35f, ref changed);
            d.TransitionSoftFade = DrawToggle("Soft Feathered Edge (Fade)", d.TransitionSoftFade, ref changed);
            d.DissolveClothesDuringTF = DrawToggle("Dissolve Clothes During TF (Jagged)", d.DissolveClothesDuringTF, ref changed);
            d.GlowingTransitionEdge = DrawToggle("Glowing Nano-Edge on Frontier", d.GlowingTransitionEdge, ref changed);

            GUILayout.Space(6f);
            GUILayout.Label("--- Quick Stage ---");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Full Metal"))
            {
                for (int i = 0; i < selected.Count; i++) { selected[i].StopTransition(); selected[i].Data.ApplyStageFullMetalloid(); selected[i].ApplyNow(); }
            }
            if (GUILayout.Button("Eyes Only"))
            {
                for (int i = 0; i < selected.Count; i++) { selected[i].StopTransition(); selected[i].Data.ApplyStageGlowingEyesOnly(); selected[i].ApplyNow(); }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("--- Liquid Chrome Reflection ---");
            int reflStyle = GUILayout.SelectionGrid((int)d.ReflectionStyle, new string[] { "Liquid Mercury", "Bright Mirror", "Scene Only" }, 3);
            if (reflStyle != (int)d.ReflectionStyle)
            {
                d.ReflectionStyle = (MetalloidReflectionStyle)reflStyle;
                changed = true;
            }
            d.ReflectionIntensity = DrawSlider("Chrome Brightness", d.ReflectionIntensity, 0.2f, 3.5f, ref changed);

            GUILayout.Space(6f);
            GUILayout.Label("--- Shader Mode ---");
            int shaderMode = GUILayout.SelectionGrid((int)d.ShaderMode, new string[] { "Chrome PBR", "Specular", "KK Toon" }, 3);
            if (shaderMode != (int)d.ShaderMode)
            {
                d.ShaderMode = (MetalloidShaderMode)shaderMode;
                changed = true;
            }

            GUILayout.Space(6f);
            GUILayout.Label("--- Alloy Surface ---");
            Color newAlloy = DrawColorEditor("Alloy Color", d.AlloyColor, ref changed);
            if (newAlloy != d.AlloyColor)
            {
                d.AlloyColor = newAlloy;
                d.Preset = MetalloidPreset.Custom;
            }

            d.Metallic = DrawSlider("Metallic", d.Metallic, 0f, 1f, ref changed);
            d.Smoothness = DrawSlider("Smoothness", d.Smoothness, 0f, 1f, ref changed);
            d.AmbientFill = DrawSlider("Shadow Lift", d.AmbientFill, 0f, 0.5f, ref changed);
            d.StripOriginalTextures = DrawToggle("Strip Skin/Hair Textures", d.StripOriginalTextures, ref changed);

            GUILayout.Space(6f);
            GUILayout.Label("--- Glowing Eyes & Cyan Rings ---");
            d.GlowingEyes = DrawToggle("Glowing Eyes", d.GlowingEyes, ref changed);
            d.UseOriginalEyeColor = DrawToggle("Use Original Character Eye Color (Glow)", d.UseOriginalEyeColor, ref changed);
            int eyeStyle = GUILayout.SelectionGrid((int)d.EyeStyle, new string[] { "Solid Glow", "Cyber Ring", "Original" }, 3);
            if (eyeStyle != (int)d.EyeStyle)
            {
                d.EyeStyle = (MetalloidEyeStyle)eyeStyle;
                changed = true;
            }
            d.EyeGlowColor = DrawColorEditor("Eye & Ring Color", d.EyeGlowColor, ref changed);
            d.EyeGlowIntensity = DrawSlider("Glow Intensity", d.EyeGlowIntensity, 0.2f, 4.0f, ref changed);

            GUILayout.Label("Eye Sclera:");
            int sclera = GUILayout.SelectionGrid((int)d.EyeScleraMode, new string[] { "White", "Alloy", "Dark" }, 3);
            if (sclera != (int)d.EyeScleraMode)
            {
                d.EyeScleraMode = (ScleraMode)sclera;
                changed = true;
            }

            d.GlowingChestRings = DrawToggle("Glowing Cyan Chest Rings", d.GlowingChestRings, ref changed);
            if (d.GlowingChestRings)
            {
                d.ChestRingScale = DrawSlider("Ring Scale", d.ChestRingScale, 0.4f, 2.0f, ref changed);
                d.ChestRingOffsetZ = DrawSlider("Ring Depth Z", d.ChestRingOffsetZ, -0.02f, 0.02f, ref changed);
            }

            GUILayout.Space(6f);
            GUILayout.Label("--- Apply Regions ---");
            GUILayout.BeginHorizontal();
            d.ApplyToFace = DrawToggle("Face", d.ApplyToFace, ref changed);
            d.ApplyToBody = DrawToggle("Body", d.ApplyToBody, ref changed);
            d.ApplyToHair = DrawToggle("Hair", d.ApplyToHair, ref changed);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            d.ApplyToBrowsLashes = DrawToggle("Brows/Lash", d.ApplyToBrowsLashes, ref changed);
            d.ApplyToClothes = DrawToggle("Clothes", d.ApplyToClothes, ref changed);
            d.ApplyToAccessories = DrawToggle("Accessory", d.ApplyToAccessories, ref changed);
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("--- Gear Accent Alloy (2.0 Armor/Emblems) ---");
            d.UseAccentForGear = DrawToggle("Separate Color for Clothes/Accessories", d.UseAccentForGear, ref changed);
            if (d.UseAccentForGear)
            {
                d.AccentColor = DrawColorEditor("Accent Color", d.AccentColor, ref changed);
                d.AccentMetallic = DrawSlider("Accent Metallic", d.AccentMetallic, 0f, 1f, ref changed);
                d.AccentSmoothness = DrawSlider("Accent Smoothness", d.AccentSmoothness, 0f, 1f, ref changed);
                d.AccentEmission = DrawSlider("Accent Glow", d.AccentEmission, 0f, 2.5f, ref changed);
            }

            GUILayout.EndScrollView();

            if (changed)
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    if (i > 0)
                        selected[i].Data = d.Clone();

                    if (selected[i].Data.Enabled)
                        selected[i].ApplyNow();
                    else
                        selected[i].RestoreOriginal();
                }
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Re-apply"))
            {
                for (int i = 0; i < selected.Count; i++)
                    selected[i].ApplyNow();
            }
            if (GUILayout.Button("Reset"))
            {
                for (int i = 0; i < selected.Count; i++)
                    selected[i].ResetAndRestore();
            }
            if (GUILayout.Button("Close"))
            {
                ShowEditorWindow = false;
            }
            GUILayout.EndHorizontal();

            GUI.DragWindow();
        }

        private static void ApplyPresetToAll(List<MetalloidCharaController> controllers, MetalloidPreset preset)
        {
            for (int i = 0; i < controllers.Count; i++)
            {
                controllers[i].Data.ApplyPreset(preset);
                controllers[i].Data.Enabled = true;
                controllers[i].ApplyNow();
            }
        }

        private static bool DrawToggle(string label, bool current, ref bool changed)
        {
            bool next = GUILayout.Toggle(current, " " + label);
            if (next != current) changed = true;
            return next;
        }

        private static float DrawSlider(string label, float current, float min, float max, ref bool changed)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label + ": " + current.ToString("0.00"), GUILayout.Width(145f));
            float next = GUILayout.HorizontalSlider(current, min, max);
            GUILayout.EndHorizontal();
            if (Mathf.Abs(next - current) > 0.0005f) changed = true;
            return next;
        }

        private static Color DrawColorEditor(string label, Color current, ref bool changed)
        {
            if (_swatchTex == null)
            {
                _swatchTex = new Texture2D(1, 1);
                _swatchTex.SetPixel(0, 0, Color.white);
                _swatchTex.Apply();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(145f));
            Color prevBg = GUI.color;
            GUI.color = new Color(current.r, current.g, current.b, 1f);
            GUILayout.Box(_swatchTex, GUILayout.Width(50f), GUILayout.Height(18f));
            GUI.color = prevBg;
            GUILayout.EndHorizontal();

            float r = DrawSlider("  R", current.r, 0f, 1f, ref changed);
            float g = DrawSlider("  G", current.g, 0f, 1f, ref changed);
            float b = DrawSlider("  B", current.b, 0f, 1f, ref changed);
            return new Color(r, g, b, 1f);
        }

        private static MetalloidCharaController GetController(OCIChar ociChar)
        {
            if (ociChar == null || ociChar.charInfo == null)
                return null;
            return ociChar.charInfo.GetComponent<MetalloidCharaController>();
        }

        private static void ForEachSelected(Action<MetalloidCharaController> action)
        {
            foreach (MetalloidCharaController ctrl in StudioAPI.GetSelectedControllers<MetalloidCharaController>())
            {
                if (ctrl != null)
                    action(ctrl);
            }
        }
    }
}
