#if UNITY_EDITOR
using UnityEditor;

// Exposes the texture/stroke fields as well as inherited Graphic properties.
[CustomEditor(typeof(PathGraphic))]
[CanEditMultipleObjects]
public sealed class PathGraphicEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        if (serializedObject.ApplyModifiedProperties())
            foreach (var item in targets) ((PathGraphic)item).SetAllDirty();
    }
}
#endif
