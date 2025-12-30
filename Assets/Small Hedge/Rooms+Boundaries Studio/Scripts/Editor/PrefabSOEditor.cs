//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Custom editor for PrefabSO scriptable object
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    [CustomEditor(typeof(PrefabSO))]
    public class PrefabSOEditor : Editor
    {
        private PrefabSO prefab;
        private SerializedProperty prefabArray;
        private SerializedProperty defaultSettings;

        private void OnEnable()
        {
            prefab = (PrefabSO)target;
            prefab.DefaultSettings.DoLock = true;
            prefabArray = serializedObject.FindProperty("Prefabs");
            defaultSettings = serializedObject.FindProperty("DefaultSettings");
        }

        public override void OnInspectorGUI()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 140;
            EditorGUILayout.PropertyField(prefabArray);

            if (EditorGUILayout.DropdownButton(new GUIContent("Show Default Settings"), FocusType.Keyboard))
            {
                prefab.ShowSettings = !prefab.ShowSettings;
                serializedObject.Update();
            }

            if (prefab.ShowSettings)
            {
                EditorGUILayout.PropertyField(defaultSettings);

                if (GUILayout.Button("Apply to all"))
                {
                    prefab.ResetToDefaults();
                    serializedObject.Update();
                }

                if (GUILayout.Button("Reset Defaults"))
                {
                    prefab.ResetDefaults();
                    serializedObject.Update();
                }
            }

            serializedObject.ApplyModifiedProperties();
            EditorGUIUtility.labelWidth = originalLabelWidth;
        }
    }
}
#endif