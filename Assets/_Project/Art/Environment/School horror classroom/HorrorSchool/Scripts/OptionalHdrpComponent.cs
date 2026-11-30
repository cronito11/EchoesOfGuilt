using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroStyleGames.HorrorSchool.Rendering
{
    /// <summary>Stores HDRP settings without a serialized dependency on HDRP component scripts.</summary>
    [ExecuteAlways, DefaultExecutionOrder(-10000), DisallowMultipleComponent]
    public sealed class OptionalHdrpComponent : MonoBehaviour
    {
        [SerializeField, HideInInspector] string componentType;
        [SerializeField, HideInInspector] string settingsJson;
        [SerializeField, HideInInspector] float sunIntensity;
        [NonSerialized] Component instance;
        [NonSerialized] Type resolvedType;

        public string ComponentType => componentType;
        public string SettingsJson => settingsJson;
        public Component InstalledComponent => instance;

        public void SetSettings(string typeName, string json, float intensity)
        {
            componentType = typeName; settingsJson = json; sunIntensity = intensity;
            resolvedType = null;
        }

        void OnEnable() { EnsureComponent(); }
        void Update() { if (!instance) EnsureComponent(); }

        public void EnsureComponent()
        {
            if (instance || string.IsNullOrEmpty(componentType) || string.IsNullOrEmpty(settingsJson)) return;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (!pipeline || !pipeline.GetType().FullName.Contains("HighDefinition")) return;
            if (resolvedType == null)
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    if ((resolvedType = assembly.GetType(componentType)) != null) break;
            if (resolvedType == null) return;

            instance = GetComponent(resolvedType);
            if (!instance) instance = gameObject.AddComponent(resolvedType);
            // The scene serializes this bridge and its settings, never a missing optional MonoScript.
            instance.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            JsonUtility.FromJsonOverwrite(settingsJson, instance);
            var light = GetComponent<Light>();
            if (light && componentType.EndsWith("HDAdditionalLightData"))
            {
                var refresh = resolvedType.GetMethod("UpdateAllLightValues", Type.EmptyTypes);
                if (refresh != null) refresh.Invoke(instance, null);
                light.intensity = sunIntensity;
            }
        }

        public void CaptureCurrentSettings()
        {
            if (!instance) return;
            settingsJson = JsonUtility.ToJson(instance);
            var light = GetComponent<Light>();
            if (light) sunIntensity = light.intensity;
        }
    }
}
