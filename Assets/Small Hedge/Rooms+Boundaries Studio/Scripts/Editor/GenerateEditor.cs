//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Editor and window for generating boundaries from selected scene objects
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    public class GenerateEditor : EditorExtension
    {
        public static void Inspector()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            CreateTitle("Generate Boundary");

            Generate.TargetBoundary = (Boundary)EditorGUILayout.ObjectField(Generate.TargetBoundary, typeof(Boundary), true);

            bool containsMesh = false;
            GameObject[] selection = Selection.gameObjects;

            foreach (GameObject g in selection)
            {
                if (g.GetComponent<MeshFilter>())
                {
                    containsMesh = true;
                    break;
                }
            }

            if (selection.Length > 1 || containsMesh)
            {
                GUI.changed = false;

                if (containsMesh)
                    Generate.UseMeshBounds = GUILayout.Toggle(Generate.UseMeshBounds, Tooltip("Surround Mesh", "Take the bounds of the selected mesh filters into consideration"));

                EditorGUIUtility.labelWidth = 40;
                Generate.Offset = EditorGUILayout.FloatField(Tooltip("Offset", "Offset all nodes from this distance from the midpoint"), Generate.Offset);

                if (selection.Length == 1)
                    Generate.UseMeshBounds = true;

                GUILayout.Button(Tooltip("Preview", "Update the generated preview"));

                if (GUI.changed)
                {
                    Generate.GenerationPositions = EditorHelper.GetGenerationPreview();
                    EditorHelper.RepaintAll();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Select scene objects", MessageType.Info);
            }

            if (Generate.GenerationPositions.Count > 0)
            {
                if (GUILayout.Button(Tooltip("Generate", "Place nodes at the generation positions")))
                {
                    EditorHelper.PlaceGeneratedBoundary();
                    EditorHelper.RepaintAll();
                }

                if (GUILayout.Button(Tooltip("Clear", "Clear all generated positions")))
                {
                    Generate.GenerationPositions.Clear();
                    EditorHelper.RepaintAll();
                }
            }

            EditorGUIUtility.labelWidth = originalLabelWidth;
        }
    }

    public class GenerateWindow : EditorWindow
    {
        [MenuItem("Tools/Rooms+Boundaries/Generate")]
        public static void OpenGenerateWindow()
        {
            GenerateWindow window = GetWindow<GenerateWindow>("Generate Boundary");
            window.minSize = new Vector2(300, 300);
            window.Show();
        }

        private void OnGUI()
        {
            GenerateEditor.Inspector();
        }
    }
}
#endif