//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Custom editor for floor and ceiling cover components
#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    [CustomEditor(typeof(Cover))]
    public class CoverEditor : EditorExtension
    {
        private Cover cover;
        private Cover temp;
        private ReorderableList includedBoundaries;
        private SerializedObject boundarySerialized;

        private void OnEnable()
        {
            cover = (Cover)target;

            boundarySerialized = new SerializedObject(cover.GetBoundary);
            SerializedProperty boundariesProperty = boundarySerialized.FindProperty("IncludedBoundaries");

            includedBoundaries = new ReorderableList(boundarySerialized, boundariesProperty, false, true, false, false)
            {
                drawHeaderCallback = rect =>
                {
                    EditorGUI.LabelField(rect, "Included Boundaries");
                },
                elementHeightCallback = index =>
                {
                    if (!cover.GetBoundary.IncludedBoundaries[index].Boundary)
                        return 0;

                    return EditorGUIUtility.singleLineHeight * 2;
                },
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    Boundary boundary = cover.GetBoundary;
                    IncludedBoundariesData includedBoundary = boundary.IncludedBoundaries[index];

                    if (!includedBoundary.Boundary)
                        return;

                    rect.y += 1;
                    rect.height = EditorGUIUtility.singleLineHeight;

                    string label = "Boundary " + index;
                    if (includedBoundary.Boundary)
                        label += " (" + boundary.IncludedBoundaries[index].Boundary.name + ")";

                    EditorGUI.LabelField(rect, label);
                    rect.x += 5;
                    rect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUIUtility.labelWidth = 35;

                    if (cover.Ceiling)
                    {
                        includedBoundary.SkipCeiling = EditorGUI.Toggle(rect, Tooltip("| Skip", "Ignores the boundary completely"), includedBoundary.SkipCeiling);

                        if (!includedBoundary.SkipCeiling)
                        {
                            EditorGUIUtility.labelWidth = 30;
                            rect.x += 55;
                            includedBoundary.FillCeiling = EditorGUI.Toggle(rect, Tooltip("| Fill", "Fills up the hole"), includedBoundary.FillCeiling);
                            rect.x += 50;
                        }
                        else
                        {
                            rect.x += 55;
                        }

                        EditorGUI.LabelField(rect, "|");
                    }
                    else
                    {
                        includedBoundary.SkipFloor = EditorGUI.Toggle(rect, Tooltip("| Skip", "Ignores the boundary completely"), includedBoundary.SkipFloor);

                        if (!includedBoundary.SkipFloor)
                        {
                            EditorGUIUtility.labelWidth = 30;
                            rect.x += 55;
                            includedBoundary.FillFloor = EditorGUI.Toggle(rect, Tooltip("| Fill", "Fills up the hole"), includedBoundary.FillFloor);
                            rect.x += 50;
                        }
                        else
                        {
                            rect.x += 55;
                        }

                        EditorGUI.LabelField(rect, "|");
                    }

                    rect.x += 10;
                    rect.width -= 120;

                    if (rect.width > 70)
                    {
                        EditorGUIUtility.labelWidth = 50;
                        includedBoundary.HoleMaterial = (Material)EditorGUI.ObjectField(rect, Tooltip("Material", "The material for the inside of the hole"), includedBoundary.HoleMaterial, typeof(Material), false);
                    }

                    bool materialChanged = boundary.IncludedBoundaries[index].HoleMaterial != includedBoundary.HoleMaterial;

                    bool skipChanged =
                        boundary.IncludedBoundaries[index].SkipCeiling != includedBoundary.SkipCeiling ||
                        boundary.IncludedBoundaries[index].SkipFloor != includedBoundary.SkipFloor;

                    bool changed = skipChanged ||
                        boundary.IncludedBoundaries[index].FillCeiling != includedBoundary.FillCeiling ||
                        boundary.IncludedBoundaries[index].FillFloor != includedBoundary.FillFloor;

                    boundary.SetBoundary(includedBoundary, index);

                    if (changed || materialChanged)
                    {
                        if (skipChanged || materialChanged)
                            cover.UpdateMaterials();

                        boundary.UpdateIncludedBoundaries();

                        if (changed)
                            MeshHelper.ToDoCoverUpdate.Add(cover);
                    }
                }
            };
        }

        public override void OnInspectorGUI()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;

            if (cover.Ceiling)
                CreateTitle("Ceiling");
            else
                CreateTitle("Floor");

            Boundary boundary = cover.GetBoundary;
            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 40;
            cover.Active = EditorGUILayout.Toggle(Tooltip("Active", "Will remove all colliders if deactivated and reattach them when activated"), cover.Active);
            EditorGUIUtility.labelWidth = 60;
            cover.FlatBase = EditorGUILayout.Toggle(Tooltip("Flat Base", "Should the base of the cover be flat?"), cover.FlatBase);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = 100;
            cover.Thickness = EditorGUILayout.FloatField(Tooltip("Thickness", "Height depth of the cover"), cover.Thickness);

            if (!cover.MainMaterial)
                cover.MainMaterial = cover.Ceiling ? boundary.CeilingMat : boundary.FloorMat;

            if (!cover.HoleMaterial)
                cover.HoleMaterial = cover.MainMaterial;

            cover.MainMaterial = (Material)EditorGUILayout.ObjectField(Tooltip("Main Material", "The material for the outside of the cover"), cover.MainMaterial, typeof(Material), false);

            if (boundary.IncludedBoundaries.Count > 0)
            {
                includedBoundaries.DoLayoutList();
                boundarySerialized.ApplyModifiedProperties();
            }

            EditorGUILayout.Space();
            EditorGUIUtility.labelWidth = 100;

            cover.DisableHandles = EditorGUILayout.Toggle(Tooltip("Disable Handles", "Only leaves the core scene handles visible for performance"), cover.DisableHandles);
            cover.UVCorrection = EditorGUILayout.Slider(Tooltip("UV Correction", "Used when boundary his high peaks or low dips, can help even out the uv mapping"), cover.UVCorrection, 0, 10);
            cover.HoleVerts = EditorGUILayout.IntField(Tooltip("Hole Vertices", "When adding a new hole (Ctrl+Drag), this is the amount of nodes the new hole will have"), cover.HoleVerts);

            EditorGUIUtility.labelWidth = 70;
            GUILayout.BeginHorizontal();
            temp = (Cover)EditorGUILayout.ObjectField(Tooltip("Sync Data", "Drag in a scriptable object to clone its data to this game object"), temp, typeof(Cover), true);
            if (temp != null && GUILayout.Button("Confirm Sync"))
            {
                cover.Copy(temp);
                boundary.CompleteReset();
                temp = null;
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("Add Hole: Ctrl+Drag", MessageType.Info);
            EditorGUIUtility.labelWidth = originalLabelWidth;
        }
    }
}
#endif