using UnityEditor;
using UnityEngine;
using RetroStyleGames.HorrorSchool.Rendering;
namespace RetroStyleGames.HorrorSchool.Editor
{
    [CustomEditor(typeof(OptionalHdrpComponent))]
    public sealed class OptionalHdrpComponentEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var bridge = (OptionalHdrpComponent)target;
            EditorGUILayout.HelpBox("HDRP settings are stored with this scene. The matching camera or light component is enabled only when HDRP is active.", MessageType.Info);
            if (bridge.InstalledComponent)
            {
                EditorGUILayout.HelpBox("After editing the HDRP component below, capture its settings before saving the scene.", MessageType.None);
                if (GUILayout.Button("Capture current HDRP settings"))
                {
                    Undo.RecordObject(bridge, "Capture HDRP settings");
                    bridge.CaptureCurrentSettings(); EditorUtility.SetDirty(bridge);
                }
            }
        }
    }
}
