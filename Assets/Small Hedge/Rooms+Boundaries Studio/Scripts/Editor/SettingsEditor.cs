//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Editor and window for managing global boundary system settings
#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    public class SettingsEditor : EditorExtension
    {
        public static void Inspector()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            int originalIndent = EditorGUI.indentLevel;

            CreateTitle("Global Settings");
            EditorGUIUtility.labelWidth = 125;

            EditorGUILayout.LabelField("Display Settings", GetBold());
            EditorGUI.indentLevel++;
            Settings.Runtime = EditorGUILayout.Toggle(Tooltip("Execute at Runtime", "Should the boundary auto detect changes and adjust automatically at runtime? (Turn off to save if not needed)"), Settings.Runtime);
            Settings.Occlude = EditorGUILayout.Toggle(Tooltip("Occlude Handles", "Should scene objects be displayed behind Settings handles?"), Settings.Occlude);
            Settings.Edges = EditorGUILayout.Toggle(Tooltip("Display Edges", "Show triangle edges?"), Settings.Edges);
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Grid Settings", GetBold());
            EditorGUI.indentLevel++;
            Settings.Snap = EditorGUILayout.Toggle(Tooltip("Snap to Grid", "When holding cntl, all nodes will snap to the grid size"), Settings.Snap);
            if (Settings.Snap)
            {
                EditorGUIUtility.labelWidth = 70;
                Settings.GridSize = Mathf.Max(EditorGUILayout.FloatField("Grid Size", Settings.GridSize), 0);
                Settings.GridOffset = EditorGUILayout.Vector2Field("Grid Offset", Settings.GridOffset);
                EditorGUIUtility.labelWidth = 100;
            }
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Controls", GetBold());
            EditorGUI.indentLevel++;
            Settings.Split = EditorGUILayout.Toggle(Tooltip("Split Nodes", "When press cntl+d on a node, should the new node spawn halfway between the selected and next node?"), Settings.Split);
            Settings.Scroll = (ShiftScroll)EditorGUILayout.EnumPopup(Tooltip("Shift + Scroll", "What should happen when shift+scroll are inputed?"), Settings.Scroll);
            Settings.Layer = EditorGUILayout.MaskField(Tooltip("Layer Mask", "Layermask for prefab generation"), Settings.Layer.value, InternalEditorUtility.layers);
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Colour Settings", GetBold());
            EditorGUI.indentLevel++;
            Settings.WallColour = EditorGUILayout.ColorField(Tooltip("Wall Colour", "The colour of deselected wall handles"), Settings.WallColour);
            Settings.NodeColour = EditorGUILayout.ColorField(Tooltip("Node Colour", "The colour of deselected nodes"), Settings.NodeColour);
            Settings.SelectedColour = EditorGUILayout.ColorField(Tooltip("Selected Colour", "The colour of selected walls and nodes"), Settings.SelectedColour);
            Settings.PreviewColour = EditorGUILayout.ColorField(Tooltip("Preview Colour", "The colour of generation previews"), Settings.PreviewColour);
            Settings.NodeSize = Mathf.Max(EditorGUILayout.FloatField(Tooltip("Node Size", "The maximum node handle size"), Settings.NodeSize), 0);
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();

            CreateButton("Reset to Defaults", "Reset the settings menu values to their defaults", ResetToDefaults);
            EditorGUIUtility.labelWidth = originalLabelWidth;
            EditorGUI.indentLevel = originalIndent;
        }

        private static void ResetToDefaults()
        {
            Settings.Occlude = true;
            Settings.Runtime = false;
            Settings.Edges = true;
            Settings.Split = false;
            Settings.Snap = false;
            Settings.GridSize = 1;
            Settings.GridOffset = Vector2.zero;
            Settings.Layer = -1;
            Settings.Scroll = ShiftScroll.HEIGHT;
            Settings.WallColour = new(1, 1, 0, 0.5f);
            Settings.NodeColour = new(1, 1, 0, 0.5f);
            Settings.SelectedColour = new(1, 0, 0, 0.5f);
            Settings.PreviewColour = new(0, 0, 1, 0.5f);
            Settings.NodeSize = 0.2f;
        }
    }

    public class SettingsWindow : EditorWindow
    {
        [MenuItem("Tools/Rooms+Boundaries/Settings")]
        public static void OpenSettingsWindow()
        {
            SettingsWindow window = GetWindow<SettingsWindow>("Settings");
            window.minSize = new Vector2(300, 300);
            window.Show();
        }

        private void OnGUI()
        {
            SettingsEditor.Inspector();
        }
    }
}
#endif