using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace VoidRaid.EditorTools
{
    /// <summary>
    /// Turns on the Windows OpenXR loader for Quest Link / SteamVR the first time the project opens.
    /// Does not enable the Android Meta Quest feature group. Standalone Quest is a later port.
    /// </summary>
    [InitializeOnLoad]
    static class OpenXrWindowsSetup
    {
        const string LoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";
        const string SessionKey = "VoidRaid.OpenXrWindowsSetup.Done";
        static int _tries;

        static OpenXrWindowsSetup()
        {
            EditorApplication.delayCall += TryRun;
        }

        [MenuItem("Void Raid/Enable OpenXR For Windows")]
        static void Menu()
        {
            SessionState.EraseBool(SessionKey);
            Run(forceLog: true);
        }

        static void TryRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryRun;
                return;
            }
            if (SessionState.GetBool(SessionKey, false))
                return;
            bool ready = Run(forceLog: false);
            if (!ready && _tries++ < 8)
                EditorApplication.delayCall += TryRun;
            else
                SessionState.SetBool(SessionKey, true);
        }

        static bool Run(bool forceLog)
        {
            bool changed = false;
            changed |= EnsurePlayer();
            changed |= EnsureScene();
            changed |= EnsureShaders();
            bool ready = EnsureOpenXr(forceLog);
            if (changed || ready)
                AssetDatabase.SaveAssets();
            return ready;
        }

        static bool EnsurePlayer()
        {
            bool changed = false;
            if (PlayerSettings.productName != "Void Raid")
            {
                PlayerSettings.productName = "Void Raid";
                changed = true;
            }
            if (PlayerSettings.companyName != "Tony Pitcher")
            {
                PlayerSettings.companyName = "Tony Pitcher";
                changed = true;
            }
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                changed = true;
            }
            if (!PlayerSettings.runInBackground)
            {
                PlayerSettings.runInBackground = true;
                changed = true;
            }
            if (!PlayerSettings.visibleInBackground)
            {
                PlayerSettings.visibleInBackground = true;
                changed = true;
            }
            if (PlayerSettings.activeInputHandler != PlayerSettings.ActiveInputHandling.Both)
            {
                PlayerSettings.activeInputHandler = PlayerSettings.ActiveInputHandling.Both;
                changed = true;
            }
            if (PlayerSettings.fullScreenMode != FullScreenMode.Windowed)
            {
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                changed = true;
            }
            return changed;
        }

        static bool EnsureScene()
        {
            const string scene = "Assets/VoidRaid/Scenes/VoidRaid.unity";
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scene && scenes[i].enabled)
                    return false;
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            return true;
        }

        static bool EnsureShaders()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0)
                return false;
            var so = new SerializedObject(assets[0]);
            var array = so.FindProperty("m_AlwaysIncludedShaders");
            if (array == null || !array.isArray)
                return false;

            bool changed = false;
            changed |= Include(array, "VoidRaid/Unlit");
            changed |= Include(array, "VoidRaid/Particle");
            changed |= Include(array, "Unlit/Color");
            changed |= Include(array, "Legacy Shaders/Particles/Additive");
            if (changed)
                so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        static bool Include(SerializedProperty array, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
                return false;
            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return false;
            }
            int index = array.arraySize;
            array.InsertArrayElementAtIndex(index);
            array.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            return true;
        }

        static bool EnsureOpenXr(bool forceLog)
        {
            var perTarget = GetOrCreateSettings();
            if (perTarget == null)
            {
                Debug.LogWarning("Void Raid: could not create XR general settings. Enable OpenXR by hand under Project Settings > XR Plug-in Management > Windows.");
                return false;
            }

            var group = BuildTargetGroup.Standalone;
            if (!perTarget.HasSettingsForBuildTarget(group))
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var settings = perTarget.SettingsForBuildTarget(group);
            var manager = perTarget.ManagerSettingsForBuildTarget(group);
            if (settings == null || manager == null)
                return false;

            if (!settings.InitManagerOnStart)
            {
                settings.InitManagerOnStart = true;
                EditorUtility.SetDirty(settings);
            }

            bool assigned = false;
            var loaders = manager.activeLoaders;
            for (int i = 0; i < loaders.Count; i++)
            {
                if (loaders[i] != null && loaders[i].GetType().FullName == LoaderType)
                    assigned = true;
            }
            if (!assigned)
            {
                try
                {
                    XRPackageMetadataStore.AssignLoader(manager, LoaderType, group);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Void Raid: OpenXR loader was not assigned yet. " + ex.Message);
                    return false;
                }
            }

            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXr == null)
            {
                if (forceLog)
                    Debug.LogWarning("Void Raid: OpenXR settings asset is not ready yet. Open Project Settings > XR Plug-in Management > OpenXR once, then run Void Raid/Enable OpenXR For Windows.");
                return false;
            }

            EnableFeature(openXr, typeof(OculusTouchControllerProfile));
            EnableFeature(openXr, typeof(PalmPoseInteraction));
            if (openXr.renderMode != OpenXRSettings.RenderMode.SinglePassInstanced)
            {
                openXr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                EditorUtility.SetDirty(openXr);
            }

            if (forceLog)
                Debug.Log("Void Raid: OpenXR is enabled for Windows with the Oculus Touch profile (Quest 3 over Link).");
            return true;
        }

        static void EnableFeature(OpenXRSettings settings, Type featureType)
        {
            var feature = settings.GetFeature(featureType);
            if (feature == null)
            {
                Debug.LogWarning("Void Raid: OpenXR feature not found yet: " + featureType.Name + ". Add it under XR Plug-in Management > OpenXR > Interaction Profiles.");
                return;
            }
            if (!feature.enabled)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
        }

        static XRGeneralSettingsPerBuildTarget GetOrCreateSettings()
        {
            var method = typeof(XRGeneralSettingsPerBuildTarget).GetMethod(
                "GetOrCreate",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null)
                return null;
            return method.Invoke(null, null) as XRGeneralSettingsPerBuildTarget;
        }
    }
}
