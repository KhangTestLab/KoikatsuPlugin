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

        protected override void OnCardBeingSaved(GameMode currentGameMode)
        {
            SetExtendedData(Data.ToPluginData());
        }

        protected override void OnReload(GameMode currentGameMode, bool maintainState)
        {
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

        protected override void OnDestroy()
        {
            _engine.RestoreAll();
            base.OnDestroy();
        }

        public void ApplyNow()
        {
            if (ChaControl == null)
                return;
            _engine.Apply(ChaControl, Data);
        }

        public void RestoreOriginal()
        {
            _engine.RestoreAll();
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
            Data.ResetToDefault();
            _engine.RestoreAll();
        }
    }
}
