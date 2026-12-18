using System.Collections;
using ExtensibleSaveFormat;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Maker;
using UnityEngine;

namespace KK_MetalloidMaker
{
    public class MetalloidCharaController : CharaCustomFunctionController
    {
        public MetalloidData Data = new MetalloidData();

        private readonly MetalloidShaderEngine _engine = new MetalloidShaderEngine();
        private bool _reapplyScheduled;

        // Live real-time gradual transformation playback state
        public bool IsPlayingTransition { get; private set; }
        public bool IsReversingTransition { get; private set; }
        private float _playTickAccum;
        private const float PlayUpdateInterval = 0.045f; // ~22 FPS texture updates for silky smooth TF
        private float _clothesPollAccum;
        private int _lastClothesSignature = -1;

        protected override void OnCardBeingSaved(GameMode currentGameMode)
        {
            SetExtendedData(Data.ToPluginData());
        }

        protected override void OnReload(GameMode currentGameMode, bool maintainState)
        {
            IsPlayingTransition = false;

            if (!maintainState)
            {
                bool shouldLoad = true;
                if (currentGameMode == GameMode.Maker && MakerAPI.InsideAndLoaded)
                {
                    shouldLoad = MetalloidMakerUI.ShouldLoadOnCardLoad();
                }

                if (shouldLoad)
                {
                    PluginData pd = GetExtendedData();
                    Data = MetalloidData.FromPluginData(pd);
                }
            }

            if (currentGameMode == GameMode.Maker && MakerAPI.InsideMaker)
            {
                MetalloidMakerUI.SyncFromController(this);
            }

            ScheduleReapply();
        }

        protected override void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
        {
            base.OnCoordinateBeingLoaded(coordinate, maintainState);
            if (Data != null && Data.Enabled)
            {
                ScheduleReapply();
            }
        }

        protected override void Update()
        {
            base.Update();

            if (Data == null || ChaControl == null)
                return;

            // Lightweight poll (every 0.35s) to detect Clothed/Underwear/Naked toggles safely without risky Harmony hooks
            if (Data.Enabled && !IsPlayingTransition)
            {
                _clothesPollAccum += Time.deltaTime;
                if (_clothesPollAccum >= 0.35f)
                {
                    _clothesPollAccum = 0f;
                    int sig = ComputeClothesSignature();
                    if (_lastClothesSignature != -1 && sig != _lastClothesSignature)
                    {
                        _lastClothesSignature = sig;
                        ScheduleReapply();
                    }
                    else if (_lastClothesSignature == -1)
                    {
                        _lastClothesSignature = sig;
                    }
                }
            }

            if (!IsPlayingTransition)
                return;

            float speed = Mathf.Clamp(Data.TransformPlaySpeed, 0.05f, 1.0f);
            float delta = Time.deltaTime * speed * (IsReversingTransition ? -1f : 1f);
            float next = Data.TransformProgress + delta;

            bool finished = false;
            if (!IsReversingTransition && next >= 1.0f)
            {
                next = 1.0f;
                finished = true;
            }
            else if (IsReversingTransition && next <= 0.0f)
            {
                next = 0.0f;
                finished = true;
            }

            Data.TransformProgress = next;
            _playTickAccum += Time.deltaTime;

            if (finished || _playTickAccum >= PlayUpdateInterval)
            {
                _playTickAccum = 0f;
                ApplyNow();
                if (MakerAPI.InsideMaker)
                {
                    MetalloidMakerUI.SyncProgressOnly(Data.TransformProgress);
                }
            }

            if (finished)
            {
                IsPlayingTransition = false;
            }
        }

        private void LateUpdate()
        {
            if (Data != null && Data.Enabled && Data.TransformProgress > 0.001f && Data.TransformProgress < 0.999f)
            {
                _engine.SyncOverlayShells();
            }
        }

        protected override void OnDestroy()
        {
            IsPlayingTransition = false;
            _engine.RestoreAll();
            base.OnDestroy();
        }

        public void StartPlayTransition(bool reverse)
        {
            if (Data == null)
                return;

            Data.Enabled = true;
            IsReversingTransition = reverse;

            if (!reverse && Data.TransformProgress >= 0.99f)
                Data.TransformProgress = 0.0f;
            else if (reverse && Data.TransformProgress <= 0.01f)
                Data.TransformProgress = 1.0f;

            _playTickAccum = PlayUpdateInterval;
            IsPlayingTransition = true;
            ApplyNow();
        }

        public void TogglePlayTransition()
        {
            if (IsPlayingTransition)
            {
                IsPlayingTransition = false;
            }
            else
            {
                StartPlayTransition(false);
            }
        }

        public void StopTransition()
        {
            IsPlayingTransition = false;
        }

        public void ApplyNow()
        {
            if (ChaControl == null)
                return;
            try
            {
                _lastClothesSignature = ComputeClothesSignature();
                _engine.Apply(ChaControl, Data);
            }
            catch (System.Exception ex)
            {
                MetalloidMakerPlugin.LogWarning("ApplyNow error: " + ex);
            }
        }

        public void RestoreOriginal()
        {
            IsPlayingTransition = false;
            try
            {
                _engine.RestoreAll();
            }
            catch (System.Exception ex)
            {
                MetalloidMakerPlugin.LogWarning("RestoreOriginal error: " + ex);
            }
        }

        private int ComputeClothesSignature()
        {
            if (ChaControl == null)
                return 0;
            int sig = 17;
            if (ChaControl.objClothes != null)
            {
                for (int i = 0; i < ChaControl.objClothes.Length; i++)
                {
                    bool act = ChaControl.objClothes[i] != null && ChaControl.objClothes[i].activeInHierarchy;
                    sig = sig * 31 + (act ? 1 : 0);
                }
            }
            if (ChaControl.fileStatus != null && ChaControl.fileStatus.clothesState != null)
            {
                byte[] st = ChaControl.fileStatus.clothesState;
                for (int i = 0; i < st.Length; i++)
                {
                    sig = sig * 31 + st[i];
                }
            }
            return sig;
        }

        public void ScheduleReapply()
        {
            if (!gameObject.activeInHierarchy || !enabled)
            {
                ApplyNow();
                return;
            }

            if (!_reapplyScheduled)
            {
                _reapplyScheduled = true;
                StartCoroutine(DelayedReapplyCoroutine());
            }
        }

        private IEnumerator DelayedReapplyCoroutine()
        {
            // Wait 2 frames so Koikatsu finishes async texture/mesh/cloth rebuilding
            yield return null;
            yield return null;
            _reapplyScheduled = false;

            if (this != null && ChaControl != null)
            {
                ApplyNow();
            }
        }

        public void ApplyPresetAndRefresh(MetalloidPreset preset)
        {
            Data.ApplyPreset(preset);
            ApplyNow();
        }

        public void ResetAndRestore()
        {
            IsPlayingTransition = false;
            Data.ResetToDefault();
            _engine.RestoreAll();
        }
    }
}
