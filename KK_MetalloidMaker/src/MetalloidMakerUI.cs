using System;
using BepInEx;
using KKAPI.Maker;
using KKAPI.Maker.UI;
using UniRx;
using UnityEngine;

namespace KK_MetalloidMaker
{
    public static class MetalloidMakerUI
    {
        private static bool _isSyncing;

        private static MakerLoadToggle _loadToggle;

        private static MakerToggle _enableToggle;
        private static MakerDropdown _presetDropdown;
        private static MakerDropdown _shaderModeDropdown;
        private static MakerDropdown _reflectionStyleDropdown;
        private static MakerSlider _reflectionIntensitySlider;

        private static MakerColor _alloyColor;
        private static MakerSlider _metallicSlider;
        private static MakerSlider _smoothnessSlider;
        private static MakerSlider _ambientFillSlider;
        private static MakerToggle _stripTexToggle;
        private static MakerToggle _preserveOutlineToggle;
        private static MakerColor _outlineColor;

        private static MakerToggle _glowingEyesToggle;
        private static MakerToggle _useOrigEyeColorToggle;
        private static MakerDropdown _eyeStyleDropdown;
        private static MakerColor _eyeGlowColor;
        private static MakerSlider _eyeGlowIntensitySlider;
        private static MakerDropdown _scleraDropdown;

        private static MakerToggle _chestRingsToggle;
        private static MakerSlider _chestRingScaleSlider;
        private static MakerSlider _chestRingOffsetZSlider;

        private static MakerSlider _tfProgressSlider;
        private static MakerDropdown _tfDirectionDropdown;
        private static MakerSlider _tfSoftnessSlider;
        private static MakerToggle _tfSoftFadeToggle;
        private static MakerSlider _tfSpeedSlider;
        private static MakerToggle _tfDissolveClothesToggle;
        private static MakerToggle _tfGlowEdgeToggle;

        private static MakerToggle _faceToggle;
        private static MakerToggle _bodyToggle;
        private static MakerToggle _hairToggle;
        private static MakerToggle _browsLashesToggle;
        private static MakerToggle _clothesToggle;
        private static MakerToggle _accessoriesToggle;

        private static MakerToggle _useAccentToggle;
        private static MakerColor _accentColor;
        private static MakerSlider _accentMetallicSlider;
        private static MakerSlider _accentSmoothnessSlider;
        private static MakerSlider _accentEmissionSlider;

        public static void Register(BaseUnityPlugin owner)
        {
            MakerAPI.RegisterCustomSubCategories += delegate(object sender, RegisterSubCategoriesEvent e)
            {
                BuildMakerUI(owner, e);
            };

            MakerAPI.MakerFinishedLoading += delegate(object sender, EventArgs e)
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    SyncFromController(ctrl);
                    if (ctrl.Data.Enabled)
                        ctrl.ScheduleReapply();
                }
            };

            MakerAPI.ReloadCustomInterface += delegate(object sender, EventArgs e)
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    SyncFromController(ctrl);
                }
            };

            MakerAPI.MakerExiting += delegate(object sender, EventArgs e)
            {
                ClearReferences();
            };
        }

        public static bool ShouldLoadOnCardLoad()
        {
            return _loadToggle == null || _loadToggle.Value;
        }

        private static MetalloidCharaController GetMakerController()
        {
            ChaControl cha = MakerAPI.GetCharacterControl();
            return cha != null ? cha.GetComponent<MetalloidCharaController>() : null;
        }

        private static void BuildMakerUI(BaseUnityPlugin owner, RegisterSubCategoriesEvent e)
        {
            // Guard against UniRx BehaviorSubject subscriptions firing synchronously while controls are still being created!
            _isSyncing = true;
            try
            {
                BuildMakerUIInternal(owner, e);
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private static void BuildMakerUIInternal(BaseUnityPlugin owner, RegisterSubCategoriesEvent e)
        {
            // Place under Body -> Metalloid
            MakerCategory category = new MakerCategory(
                MakerConstants.Body.All.CategoryName,
                "Metalloid",
                MakerConstants.Body.Paint.Position + 5,
                "Metalloid");
            e.AddSubCategory(category);

            _loadToggle = e.AddLoadToggle(new MakerLoadToggle("Metalloid"));

            MetalloidData defaults = new MetalloidData();

            e.AddControl(new MakerText("Metalloid Transformation v2.3 (Real-Time Alpha Chrome Overlay)", category, owner));

            _enableToggle = e.AddControl(new MakerToggle(category, "Enable Metalloid", defaults.Enabled, owner));
            _enableToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.Enabled = v;
                    if (v) c.ApplyNow();
                    else c.RestoreOriginal();
                });
            });

            _presetDropdown = e.AddControl(new MakerDropdown("Metal Preset", MetalloidData.PresetNames, category, (int)defaults.Preset, owner));
            _presetDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    MetalloidPreset preset = (MetalloidPreset)idx;
                    c.Data.ApplyPreset(preset);
                    if (preset != MetalloidPreset.Custom && !c.Data.Enabled)
                    {
                        c.Data.Enabled = true;
                    }
                    SyncFromController(c);
                    c.ApplyNow();
                });
            });

            _shaderModeDropdown = e.AddControl(new MakerDropdown("Shader Mode", MetalloidData.ShaderModeNames, category, (int)defaults.ShaderMode, owner));
            _shaderModeDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.ShaderMode = (MetalloidShaderMode)idx;
                    c.ApplyNow();
                });
            });

            _reflectionStyleDropdown = e.AddControl(new MakerDropdown("Chrome Reflection", MetalloidData.ReflectionStyleNames, category, (int)defaults.ReflectionStyle, owner));
            _reflectionStyleDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.ReflectionStyle = (MetalloidReflectionStyle)idx;
                    c.ApplyNow();
                });
            });

            _reflectionIntensitySlider = e.AddControl(new MakerSlider(category, "Chrome Brightness", 0.2f, 3.5f, defaults.ReflectionIntensity, owner));
            _reflectionIntensitySlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.ReflectionIntensity = v;
                    c.ApplyNow();
                });
            });

            // --- Gradual / Progressive Transformation (107933077 Style) ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Gradual Transformation (0% Human -> 100% Metalloid)", category, owner));

            _tfProgressSlider = e.AddControl(new MakerSlider(category, "Transform Progress", 0f, 1f, defaults.TransformProgress, owner));
            _tfProgressSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.StopTransition();
                    c.Data.TransformProgress = v;
                    if (v > 0.001f && !c.Data.Enabled)
                    {
                        c.Data.Enabled = true;
                        SyncFromController(c);
                    }
                    c.ApplyNow();
                });
            });

            MakerButton playTfBtn = e.AddControl(new MakerButton("Play / Pause Transformation (0% -> 100%)", category, owner));
            playTfBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.TogglePlayTransition();
                    SyncFromController(ctrl);
                }
            });

            MakerButton reverseTfBtn = e.AddControl(new MakerButton("Reverse Transformation (100% -> 0%)", category, owner));
            reverseTfBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.StartPlayTransition(true);
                    SyncFromController(ctrl);
                }
            });

            _tfDirectionDropdown = e.AddControl(new MakerDropdown("TF Direction", MetalloidData.TransitionDirectionNames, category, (int)defaults.TransitionDirection, owner));
            _tfDirectionDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.TransitionDirection = (MetalloidTransitionDirection)idx;
                    c.ApplyNow();
                });
            });

            _tfSpeedSlider = e.AddControl(new MakerSlider(category, "TF Play Speed", 0.05f, 1.0f, defaults.TransformPlaySpeed, owner));
            _tfSpeedSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.TransformPlaySpeed = v;
                });
            });

            _tfSoftnessSlider = e.AddControl(new MakerSlider(category, "TF Edge Softness", 0.02f, 0.35f, defaults.TransitionEdgeSoftness, owner));
            _tfSoftnessSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.TransitionEdgeSoftness = v;
                    c.ApplyNow();
                });
            });

            _tfSoftFadeToggle = e.AddControl(new MakerToggle(category, "Soft Feathered Edge (Fade)", defaults.TransitionSoftFade, owner));
            _tfSoftFadeToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.TransitionSoftFade = v;
                    c.ApplyNow();
                });
            });

            _tfDissolveClothesToggle = e.AddControl(new MakerToggle(category, "Dissolve Clothes During TF (Jagged Patches)", defaults.DissolveClothesDuringTF, owner));
            _tfDissolveClothesToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.DissolveClothesDuringTF = v;
                    c.ApplyNow();
                });
            });

            _tfGlowEdgeToggle = e.AddControl(new MakerToggle(category, "Glowing Nano-Edge on Frontier", defaults.GlowingTransitionEdge, owner));
            _tfGlowEdgeToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.GlowingTransitionEdge = v;
                    c.ApplyNow();
                });
            });

            // Quick Transformation Stages
            MakerButton stageFullBtn = e.AddControl(new MakerButton("Stage: Full Metalloid (100%)", category, owner));
            stageFullBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.StopTransition();
                    ctrl.Data.ApplyStageFullMetalloid();
                    SyncFromController(ctrl);
                    ctrl.ApplyNow();
                }
            });

            MakerButton stageMidBtn = e.AddControl(new MakerButton("Stage: Mid-TF (107933077 65%)", category, owner));
            stageMidBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.StopTransition();
                    ctrl.Data.ApplyStageBodyOnlyMidTF();
                    SyncFromController(ctrl);
                    ctrl.ApplyNow();
                }
            });

            MakerButton stageEyesBtn = e.AddControl(new MakerButton("Stage: Human + Glowing Eyes", category, owner));
            stageEyesBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.StopTransition();
                    ctrl.Data.ApplyStageGlowingEyesOnly();
                    SyncFromController(ctrl);
                    ctrl.ApplyNow();
                }
            });

            // --- Alloy Surface ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Alloy Surface Properties", category, owner));

            _alloyColor = e.AddControl(new MakerColor("Alloy Color", false, category, defaults.AlloyColor, owner));
            _alloyColor.ValueChanged.Subscribe(delegate(Color col)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.AlloyColor = col;
                    c.Data.Preset = MetalloidPreset.Custom;
                    SetPresetDropdownSilent(MetalloidPreset.Custom);
                    c.ApplyNow();
                });
            });

            _metallicSlider = e.AddControl(new MakerSlider(category, "Metallic", 0f, 1f, defaults.Metallic, owner));
            _metallicSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.Metallic = v;
                    c.ApplyNow();
                });
            });

            _smoothnessSlider = e.AddControl(new MakerSlider(category, "Smoothness (Gloss)", 0f, 1f, defaults.Smoothness, owner));
            _smoothnessSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.Smoothness = v;
                    c.ApplyNow();
                });
            });

            _ambientFillSlider = e.AddControl(new MakerSlider(category, "Ambient Fill (Shadow Lift)", 0f, 0.5f, defaults.AmbientFill, owner));
            _ambientFillSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.AmbientFill = v;
                    c.ApplyNow();
                });
            });

            _stripTexToggle = e.AddControl(new MakerToggle(category, "Strip Skin/Hair Textures (Pure Chrome)", defaults.StripOriginalTextures, owner));
            _stripTexToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.StripOriginalTextures = v;
                    c.ApplyNow();
                });
            });

            _preserveOutlineToggle = e.AddControl(new MakerToggle(category, "Strong Outline (Toon Mode)", defaults.PreserveOutline, owner));
            _preserveOutlineToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.PreserveOutline = v;
                    c.ApplyNow();
                });
            });

            _outlineColor = e.AddControl(new MakerColor("Toon Outline Color", false, category, defaults.OutlineColor, owner));
            _outlineColor.ValueChanged.Subscribe(delegate(Color col)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.OutlineColor = col;
                    c.ApplyNow();
                });
            });

            // --- Glowing Metalloid Eyes ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Glowing Metalloid Eyes (Optical Sensors)", category, owner));

            _glowingEyesToggle = e.AddControl(new MakerToggle(category, "Glowing Eyes", defaults.GlowingEyes, owner));
            _glowingEyesToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.GlowingEyes = v;
                    c.ApplyNow();
                });
            });

            _useOrigEyeColorToggle = e.AddControl(new MakerToggle(category, "Use Original Eye Color (Glow)", defaults.UseOriginalEyeColor, owner));
            _useOrigEyeColorToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.UseOriginalEyeColor = v;
                    c.ApplyNow();
                });
            });

            _eyeStyleDropdown = e.AddControl(new MakerDropdown("Eye Iris Style", MetalloidData.EyeStyleNames, category, (int)defaults.EyeStyle, owner));
            _eyeStyleDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.EyeStyle = (MetalloidEyeStyle)idx;
                    c.ApplyNow();
                });
            });

            _eyeGlowColor = e.AddControl(new MakerColor("Eye & Ring Glow Color", false, category, defaults.EyeGlowColor, owner));
            _eyeGlowColor.ValueChanged.Subscribe(delegate(Color col)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.EyeGlowColor = col;
                    c.ApplyNow();
                });
            });

            _eyeGlowIntensitySlider = e.AddControl(new MakerSlider(category, "Eye Glow Intensity", 0.2f, 4.0f, defaults.EyeGlowIntensity, owner));
            _eyeGlowIntensitySlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.EyeGlowIntensity = v;
                    c.ApplyNow();
                });
            });

            _scleraDropdown = e.AddControl(new MakerDropdown("Eye Sclera (Whites)", MetalloidData.ScleraModeNames, category, (int)defaults.EyeScleraMode, owner));
            _scleraDropdown.ValueChanged.Subscribe(delegate(int idx)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.EyeScleraMode = (ScleraMode)idx;
                    c.ApplyNow();
                });
            });

            // --- Signature Glowing Cyan Chest Rings ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Glowing Cyan Chest Rings (TMSR Signature)", category, owner));

            _chestRingsToggle = e.AddControl(new MakerToggle(category, "Enable Glowing Cyan Rings", defaults.GlowingChestRings, owner));
            _chestRingsToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.GlowingChestRings = v;
                    c.ApplyNow();
                });
            });

            _chestRingScaleSlider = e.AddControl(new MakerSlider(category, "Ring Scale", 0.4f, 2.0f, defaults.ChestRingScale, owner));
            _chestRingScaleSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.ChestRingScale = v;
                    c.ApplyNow();
                });
            });

            _chestRingOffsetZSlider = e.AddControl(new MakerSlider(category, "Ring Depth Offset", -0.02f, 0.02f, defaults.ChestRingOffsetZ, owner));
            _chestRingOffsetZSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c)
                {
                    c.Data.ChestRingOffsetZ = v;
                    c.ApplyNow();
                });
            });

            // --- Region Toggles ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Apply Regions", category, owner));

            _faceToggle = e.AddControl(new MakerToggle(category, "Apply to Face", defaults.ApplyToFace, owner));
            _faceToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToFace = v; c.ApplyNow(); });
            });

            _bodyToggle = e.AddControl(new MakerToggle(category, "Apply to Body", defaults.ApplyToBody, owner));
            _bodyToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToBody = v; c.ApplyNow(); });
            });

            _hairToggle = e.AddControl(new MakerToggle(category, "Apply to Hair", defaults.ApplyToHair, owner));
            _hairToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToHair = v; c.ApplyNow(); });
            });

            _browsLashesToggle = e.AddControl(new MakerToggle(category, "Apply to Eyebrows & Lashes", defaults.ApplyToBrowsLashes, owner));
            _browsLashesToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToBrowsLashes = v; c.ApplyNow(); });
            });

            _clothesToggle = e.AddControl(new MakerToggle(category, "Apply to Clothes", defaults.ApplyToClothes, owner));
            _clothesToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToClothes = v; c.ApplyNow(); });
            });

            _accessoriesToggle = e.AddControl(new MakerToggle(category, "Apply to Accessories", defaults.ApplyToAccessories, owner));
            _accessoriesToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.ApplyToAccessories = v; c.ApplyNow(); });
            });

            // --- Gear / Armor Accent Alloy ---
            e.AddControl(new MakerSeparator(category, owner));
            e.AddControl(new MakerText("Clothes & Accessories Accent (2.0 Armor / Emblems)", category, owner));

            _useAccentToggle = e.AddControl(new MakerToggle(category, "Use Separate Accent Color for Gear", defaults.UseAccentForGear, owner));
            _useAccentToggle.ValueChanged.Subscribe(delegate(bool v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.UseAccentForGear = v; c.ApplyNow(); });
            });

            _accentColor = e.AddControl(new MakerColor("Accent Alloy Color", false, category, defaults.AccentColor, owner));
            _accentColor.ValueChanged.Subscribe(delegate(Color col)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.AccentColor = col; c.ApplyNow(); });
            });

            _accentMetallicSlider = e.AddControl(new MakerSlider(category, "Accent Metallic", 0f, 1f, defaults.AccentMetallic, owner));
            _accentMetallicSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.AccentMetallic = v; c.ApplyNow(); });
            });

            _accentSmoothnessSlider = e.AddControl(new MakerSlider(category, "Accent Smoothness", 0f, 1f, defaults.AccentSmoothness, owner));
            _accentSmoothnessSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.AccentSmoothness = v; c.ApplyNow(); });
            });

            _accentEmissionSlider = e.AddControl(new MakerSlider(category, "Accent Glow (Emblems/Seams)", 0f, 2.5f, defaults.AccentEmission, owner));
            _accentEmissionSlider.ValueChanged.Subscribe(delegate(float v)
            {
                ModifyAndApply(delegate(MetalloidCharaController c) { c.Data.AccentEmission = v; c.ApplyNow(); });
            });

            // --- Actions ---
            e.AddControl(new MakerSeparator(category, owner));

            MakerButton reapplyBtn = e.AddControl(new MakerButton("Re-apply Metalloid Shader", category, owner));
            reapplyBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null) ctrl.ApplyNow();
            });

            MakerButton resetBtn = e.AddControl(new MakerButton("Reset & Restore Original", category, owner));
            resetBtn.OnClick.AddListener(delegate
            {
                MetalloidCharaController ctrl = GetMakerController();
                if (ctrl != null)
                {
                    ctrl.ResetAndRestore();
                    SyncFromController(ctrl);
                }
            });
        }

        private static void ModifyAndApply(Action<MetalloidCharaController> action)
        {
            if (_isSyncing)
                return;

            MetalloidCharaController ctrl = GetMakerController();
            if (ctrl == null)
                return;

            action(ctrl);
        }

        private static void SetPresetDropdownSilent(MetalloidPreset preset)
        {
            if (_presetDropdown == null) return;
            bool prev = _isSyncing;
            _isSyncing = true;
            try { _presetDropdown.SetValue((int)preset, false); }
            finally { _isSyncing = prev; }
        }

        public static void SyncProgressOnly(float progress)
        {
            if (_tfProgressSlider == null) return;
            bool prev = _isSyncing;
            _isSyncing = true;
            try { _tfProgressSlider.SetValue(progress, false); }
            finally { _isSyncing = prev; }
        }

        public static void SyncFromController(MetalloidCharaController ctrl)
        {
            if (ctrl == null || _enableToggle == null)
                return;

            MetalloidData d = ctrl.Data;
            _isSyncing = true;
            try
            {
                if (_enableToggle != null) _enableToggle.SetValue(d.Enabled, false);
                if (_presetDropdown != null) _presetDropdown.SetValue((int)d.Preset, false);
                if (_shaderModeDropdown != null) _shaderModeDropdown.SetValue((int)d.ShaderMode, false);
                if (_reflectionStyleDropdown != null) _reflectionStyleDropdown.SetValue((int)d.ReflectionStyle, false);
                if (_reflectionIntensitySlider != null) _reflectionIntensitySlider.SetValue(d.ReflectionIntensity, false);

                if (_tfProgressSlider != null) _tfProgressSlider.SetValue(d.TransformProgress, false);
                if (_tfDirectionDropdown != null) _tfDirectionDropdown.SetValue((int)d.TransitionDirection, false);
                if (_tfSpeedSlider != null) _tfSpeedSlider.SetValue(d.TransformPlaySpeed, false);
                if (_tfSoftnessSlider != null) _tfSoftnessSlider.SetValue(d.TransitionEdgeSoftness, false);
                if (_tfSoftFadeToggle != null) _tfSoftFadeToggle.SetValue(d.TransitionSoftFade, false);
                if (_tfDissolveClothesToggle != null) _tfDissolveClothesToggle.SetValue(d.DissolveClothesDuringTF, false);
                if (_tfGlowEdgeToggle != null) _tfGlowEdgeToggle.SetValue(d.GlowingTransitionEdge, false);

                if (_alloyColor != null) _alloyColor.SetValue(d.AlloyColor, false);
                if (_metallicSlider != null) _metallicSlider.SetValue(d.Metallic, false);
                if (_smoothnessSlider != null) _smoothnessSlider.SetValue(d.Smoothness, false);
                if (_ambientFillSlider != null) _ambientFillSlider.SetValue(d.AmbientFill, false);
                if (_stripTexToggle != null) _stripTexToggle.SetValue(d.StripOriginalTextures, false);
                if (_preserveOutlineToggle != null) _preserveOutlineToggle.SetValue(d.PreserveOutline, false);
                if (_outlineColor != null) _outlineColor.SetValue(d.OutlineColor, false);

                if (_glowingEyesToggle != null) _glowingEyesToggle.SetValue(d.GlowingEyes, false);
                if (_useOrigEyeColorToggle != null) _useOrigEyeColorToggle.SetValue(d.UseOriginalEyeColor, false);
                if (_eyeStyleDropdown != null) _eyeStyleDropdown.SetValue((int)d.EyeStyle, false);
                if (_eyeGlowColor != null) _eyeGlowColor.SetValue(d.EyeGlowColor, false);
                if (_eyeGlowIntensitySlider != null) _eyeGlowIntensitySlider.SetValue(d.EyeGlowIntensity, false);
                if (_scleraDropdown != null) _scleraDropdown.SetValue((int)d.EyeScleraMode, false);

                if (_chestRingsToggle != null) _chestRingsToggle.SetValue(d.GlowingChestRings, false);
                if (_chestRingScaleSlider != null) _chestRingScaleSlider.SetValue(d.ChestRingScale, false);
                if (_chestRingOffsetZSlider != null) _chestRingOffsetZSlider.SetValue(d.ChestRingOffsetZ, false);

                if (_faceToggle != null) _faceToggle.SetValue(d.ApplyToFace, false);
                if (_bodyToggle != null) _bodyToggle.SetValue(d.ApplyToBody, false);
                if (_hairToggle != null) _hairToggle.SetValue(d.ApplyToHair, false);
                if (_browsLashesToggle != null) _browsLashesToggle.SetValue(d.ApplyToBrowsLashes, false);
                if (_clothesToggle != null) _clothesToggle.SetValue(d.ApplyToClothes, false);
                if (_accessoriesToggle != null) _accessoriesToggle.SetValue(d.ApplyToAccessories, false);

                if (_useAccentToggle != null) _useAccentToggle.SetValue(d.UseAccentForGear, false);
                if (_accentColor != null) _accentColor.SetValue(d.AccentColor, false);
                if (_accentMetallicSlider != null) _accentMetallicSlider.SetValue(d.AccentMetallic, false);
                if (_accentSmoothnessSlider != null) _accentSmoothnessSlider.SetValue(d.AccentSmoothness, false);
                if (_accentEmissionSlider != null) _accentEmissionSlider.SetValue(d.AccentEmission, false);
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private static void ClearReferences()
        {
            _loadToggle = null;
            _enableToggle = null;
            _presetDropdown = null;
            _shaderModeDropdown = null;
            _reflectionStyleDropdown = null;
            _reflectionIntensitySlider = null;
            _alloyColor = null;
            _metallicSlider = null;
            _smoothnessSlider = null;
            _ambientFillSlider = null;
            _stripTexToggle = null;
            _preserveOutlineToggle = null;
            _outlineColor = null;
            _glowingEyesToggle = null;
            _useOrigEyeColorToggle = null;
            _eyeStyleDropdown = null;
            _eyeGlowColor = null;
            _eyeGlowIntensitySlider = null;
            _scleraDropdown = null;
            _chestRingsToggle = null;
            _chestRingScaleSlider = null;
            _chestRingOffsetZSlider = null;
            _tfProgressSlider = null;
            _tfDirectionDropdown = null;
            _tfSoftnessSlider = null;
            _tfSoftFadeToggle = null;
            _tfSpeedSlider = null;
            _tfDissolveClothesToggle = null;
            _tfGlowEdgeToggle = null;
            _faceToggle = null;
            _bodyToggle = null;
            _hairToggle = null;
            _browsLashesToggle = null;
            _clothesToggle = null;
            _accessoriesToggle = null;
            _useAccentToggle = null;
            _accentColor = null;
            _accentMetallicSlider = null;
            _accentSmoothnessSlider = null;
            _accentEmissionSlider = null;
        }
    }
}
