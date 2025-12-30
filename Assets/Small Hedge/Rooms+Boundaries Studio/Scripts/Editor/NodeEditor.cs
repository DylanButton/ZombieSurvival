//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Custom editor for individual boundary node components
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    [CustomEditor(typeof(Node))]
    public class NodeEditor : EditorExtension
    {
        private Node node;
        private Node temp;

        private void OnEnable()
        {
            if (target)
                node = (Node)target;
        }

        public override void OnInspectorGUI()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            Boundary boundary = node.GetBoundary;

            CreateTitle("Node");

            EditorGUIUtility.labelWidth = 40;
            GUILayout.BeginHorizontal();
            node.Active = EditorGUILayout.Toggle(Tooltip("Active", "Will remove all colliders if deactivated and reattach them when activated"), node.Active);
            if (node.GetBoundary.UsingRooms)
            {
                EditorGUIUtility.labelWidth = 90;
                node.RemoveSides = EditorGUILayout.Toggle(Tooltip("Remove Sides", "Remove the sides of the wall (useful if sides poke out)"), node.RemoveSides);
            }
            EditorGUIUtility.labelWidth = 120;
            node.DisableHandles = EditorGUILayout.Toggle(Tooltip("Performance Mode", "Only leaves the core scene handles visible for performance"), node.DisableHandles);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = 80;

            node.Height = EditorGUILayout.FloatField(Tooltip("Height", "Height of the node"), node.Height);
            node.Thickness = EditorGUILayout.FloatField(Tooltip("Thickness", "Depth of the node"), node.Thickness);

            if (!node.WallMaterial)
                node.WallMaterial = boundary.WallMat;

            if (!node.HoleMaterial)
                node.HoleMaterial = node.WallMaterial;

            IReadOnlyList<Hole2D> holes = node.Holes;

            node.WallMaterial = (Material)EditorGUILayout.ObjectField(Tooltip("Wall Material", "Main material on the wall"), node.WallMaterial, typeof(Material), false);

            if (holes.Count > 0)
                node.HoleMaterial = (Material)EditorGUILayout.ObjectField(Tooltip("Hole Material", "Default material in the inside of holes"), node.HoleMaterial, typeof(Material), false);

            if (Selection.gameObjects.Length == 1 && Selection.activeGameObject == node.gameObject)
            {
                EditorGUILayout.BeginHorizontal();
                CreateButton("Extrude", "Extrude this wall away from the boundary", node.Extrude);
                CreateButton("Intrude", "Intrude this wall towards the boundary", node.Intrude);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            CreateButton("Clamp", "Clamp node to the collider underneith it", node.ClampDown);
            CreateButton("Snap", "Snap node to the grid size", node.Snap);
            EditorGUIUtility.labelWidth = 70;
            EditorGUILayout.EndHorizontal();

            GUI.changed = false;
            node.interpolatedValue = EditorGUILayout.Slider(Tooltip("Interpolate", "Sets the position of this node to the interpolated value between the neighbouring nodes"), node.interpolatedValue, 0, 1);
            if (GUI.changed)
                node.InterpolatePosition();

            EditorGUIUtility.labelWidth = 80;
            node.HoleVerts = EditorGUILayout.IntField(Tooltip("Hole Vertices", "When adding a new hole (cntl+drag), this is the amount of nodes the new hole will have"), node.HoleVerts);

            EditorGUILayout.BeginHorizontal();
            CreateButton("Add Hole", "Add a new window/door hole", node.AddNewHole);
            Settings.GlobalHoleType = (HoleType)EditorGUILayout.EnumPopup(Settings.GlobalHoleType);

            EditorGUIUtility.labelWidth = 40;
            Settings.GlobalHoleRadius = EditorGUILayout.FloatField("Radius", Settings.GlobalHoleRadius);

            if (Settings.GlobalHoleType != HoleType.CENTERED_SQUARE && Settings.GlobalHoleType != HoleType.REGULAR_SQUARE)
                Settings.GlobalHoleVertices = EditorGUILayout.IntField("Verts", Settings.GlobalHoleVertices);

            if (Settings.GlobalHoleType == HoleType.CENTERED_SQUARE || Settings.GlobalHoleType == HoleType.CENTERED_CIRCLE)
                Settings.GlobalHoleRadius = Mathf.Clamp(Settings.GlobalHoleRadius, 0.001f, 0.499f);
            else
                Settings.GlobalHoleRadius = Mathf.Max(Settings.GlobalHoleRadius, 0.001f);

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();

            if (node.ShowHoleDropdown.Length != holes.Count)
                Array.Resize(ref node.ShowHoleDropdown, holes.Count);

            for (int i = 0; i < holes.Count; ++i)
            {
                Hole2D hole = holes[i];

                if (node.ShowHoleDropdown[i])
                {
                    EditorGUILayout.BeginHorizontal();

                    if (EditorGUILayout.DropdownButton(new GUIContent("Hide Hole: " + i), FocusType.Keyboard))
                        node.ShowHoleDropdown[i] = false;

                    if (GUILayout.Button("Remove Hole: " + i))
                        node.RemoveHole(i);

                    EditorGUILayout.EndHorizontal();

                    if (!hole.Material)
                        node.SetHoleMaterial(i, node.HoleMaterial);

                    EditorGUIUtility.labelWidth = 80;
                    node.SetHoleMaterial(i, (Material)EditorGUILayout.ObjectField("Hole Material", hole.Material, typeof(Material), false));

                    EditorGUIUtility.labelWidth = 65;
                    node.SetHoleOffset(i, EditorGUILayout.Vector2Field("Offset", hole.Offset));

                    for (int k = 0; k < hole.Points.Count; ++k)
                        node.SetHolePoint(i, k, EditorGUILayout.Vector2Field("Vertex " + k, hole.Points[k]));
                }
                else
                {
                    EditorGUILayout.BeginHorizontal();

                    if (EditorGUILayout.DropdownButton(new GUIContent("Show Hole: " + i), FocusType.Keyboard))
                        node.ShowHoleDropdown[i] = true;

                    if (GUILayout.Button("Remove Hole: " + i))
                        node.RemoveHole(i);

                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUIUtility.labelWidth = 70;
            GUILayout.BeginHorizontal();
            temp = (Node)EditorGUILayout.ObjectField(Tooltip("Sync Data", "Drag in a scriptable object to clone its data to this game object"), temp, typeof(Node), true);
            if (temp != null && GUILayout.Button("Confirm Sync"))
            {
                node.Copy(temp);
                boundary.CompleteReset();
                temp = null;
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("Add Window: Ctrl+Drag \nDelete Window: Double Click Square \nAdd vertice: Click Small Sphere \nDelete vertice: Double Click Sphere", MessageType.Info);
            EditorGUILayout.HelpBox("Merge: Select two nodes and press Ctrl+M", MessageType.Info);
            EditorGUIUtility.labelWidth = originalLabelWidth;
        }
    }
}
#endif