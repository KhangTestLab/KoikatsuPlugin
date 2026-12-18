using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ExtensibleSaveFormat;
using HarmonyLib;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Studio;
using UnityEngine;

namespace KK_MetalloidMaker
{
    [BepInPlugin(GUID, PluginName, Version)]
    [BepInDependency(KoikatuAPI.GUID, "1.14")]
    [BepInDependency(ExtendedSave.GUID, "13.0")]
    [BepInProcess("Koikatu")]
    [BepInProcess("Koikatsu Party")]
    [BepInProcess("CharaStudio")]
    [BepInProcess("KoikatuVR")]
    [BepInProcess("Koikatsu Party VR")]
    public class MetalloidMakerPlugin : BaseUnityPlugin
    {
        public const string GUID = "com.metalloidmaker.koikatsu";
        public const string PluginName = "KK Metalloid Maker";
        public const string Version = "2.3.6";

        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyboardShortcut> StudioWindowHotkey;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;

            StudioWindowHotkey = Config.Bind(
                "Studio",
                "Toggle Studio Editor Window",
                new KeyboardShortcut(KeyCode.M, KeyCode.LeftControl, KeyCode.LeftShift),
                "Hotkey to open/close the Metalloid Studio Color & Region Editor window in CharaStudio.");

            CharacterApi.RegisterExtraBehaviour<MetalloidCharaController>(GUID);
            MetalloidMakerUI.Register(this);

            if (StudioAPI.InsideStudio)
            {
                StudioAPI.StudioLoadedChanged += delegate(object sender, EventArgs e)
                {
                    MetalloidStudioUI.Register();
                };
            }

            ApplyHarmonyPatches();

            Log.LogInfo(PluginName + " v" + Version + " loaded.");
        }

        private void Update()
        {
            if (StudioAPI.InsideStudio && StudioWindowHotkey != null && StudioWindowHotkey.Value.IsDown())
            {
                MetalloidStudioUI.ShowEditorWindow = !MetalloidStudioUI.ShowEditorWindow;
            }
        }

        private void OnGUI()
        {
            if (StudioAPI.InsideStudio)
            {
                MetalloidStudioUI.DrawStudioWindow();
            }
        }

        private void OnDestroy()
        {
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
            }
        }

        internal static void LogWarning(string msg)
        {
            if (Log != null)
                Log.LogWarning(msg);
        }

        private void ApplyHarmonyPatches()
        {
            try
            {
                _harmony = new Harmony(GUID);
                MethodInfo postfix = typeof(MetalloidMakerPlugin).GetMethod(
                    "OnChaControlVisualChanged",
                    BindingFlags.Static | BindingFlags.NonPublic);

                if (postfix == null)
                    return;

                string[] targetMethods = new string[]
                {
                    "ChangeHair",
                    "ChangeClothes",
                    "ChangeAccessory",
                    "ChangeCoordinateType",
                    "CreateBodyTexture",
                    "CreateFaceTexture",
                    "ChangeCustomFaceWithoutCustomTexture"
                };

                Type chaType = typeof(ChaControl);
                MethodInfo[] allMethods = chaType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                HarmonyMethod hmPostfix = new HarmonyMethod(postfix);

                for (int i = 0; i < allMethods.Length; i++)
                {
                    MethodInfo m = allMethods[i];
                    if (m.IsGenericMethod || m.IsAbstract)
                        continue;

                    for (int t = 0; t < targetMethods.Length; t++)
                    {
                        if (m.Name == targetMethods[t])
                        {
                            try
                            {
                                _harmony.Patch(m, null, hmPostfix);
                            }
                            catch (Exception ex)
                            {
                                LogWarning("Skipped hook on ChaControl." + m.Name + ": " + ex.Message);
                            }
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogWarning("Harmony setup warning: " + ex.Message);
            }
        }

        private static void OnChaControlVisualChanged(ChaControl __instance)
        {
            if (__instance == null)
                return;

            MetalloidCharaController ctrl = __instance.GetComponent<MetalloidCharaController>();
            if (ctrl != null && ctrl.Data != null && ctrl.Data.Enabled)
            {
                ctrl.ScheduleReapply();
            }
        }
    }
}
