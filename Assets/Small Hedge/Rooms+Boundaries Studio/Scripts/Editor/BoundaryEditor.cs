//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Custom editor for the main Boundary component with menu-based inspector
#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    [CustomEditor(typeof(Boundary))]
    public class BoundaryEditor : EditorExtension
    {
        private Boundary boundary;
        private Boundary temp;
        private Texture2D banner;
        private SerializedProperty connectors;
        private ReorderableList includedBoundaries;

        private void OnEnable()
        {
            boundary = (Boundary)target;
            banner = (Texture2D)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Banner l:Boundary t:texture2D")[0]), typeof(Texture2D));
            connectors = serializedObject.FindProperty("Connectors");

            includedBoundaries = new ReorderableList(serializedObject, serializedObject.FindProperty("IncludedBoundaries"), true, true, true, true)
            {
                drawHeaderCallback = rect =>
                {
                    EditorGUI.LabelField(rect, "Included Boundaries");
                },
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    var element = serializedObject.FindProperty("IncludedBoundaries").GetArrayElementAtIndex(index);
                    var boundaryProperty = element.FindPropertyRelative("Boundary");
                    EditorGUI.PropertyField(rect, boundaryProperty, GUIContent.none);
                }
            };
        }

        public override void OnInspectorGUI()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            CreateTexture(banner);

            GUI.changed = false;
            GUILayout.BeginHorizontal();
            CreateMenuButton("General", BoundaryMenu.GENERAL);
            CreateMenuButton("Rooms", BoundaryMenu.ROOMS);
            CreateMenuButton("Prefabs", BoundaryMenu.PREFABS);

            if (GUILayout.Button("Generate"))
            {
                Generate.TargetBoundary = boundary;
                GenerateWindow.OpenGenerateWindow();
            }

            if (GUILayout.Button("Settings"))
                SettingsWindow.OpenSettingsWindow();

            GUILayout.EndHorizontal();
            CheckGUIChanged(SceneView.RepaintAll);

            GUILayout.Space(10);

            switch (boundary.menu)
            {
                case BoundaryMenu.GENERAL:
                    ShowGeneral();
                    break;
                case BoundaryMenu.ROOMS:
                    ShowRooms();
                    break;
                case BoundaryMenu.PREFABS:
                    ShowPrefabs();
                    break;
            }

            EditorGUIUtility.labelWidth = originalLabelWidth;

            void CreateMenuButton(string text, BoundaryMenu menu)
            {
                if (GUILayout.Button(text))
                    boundary.menu = menu;
            }

            void ShowGeneral()
            {
                CreateTitle("General");

                CreateButton("Reconfigure", "Force updates all nodes and covers", boundary.CompleteReset);
                CreateButton("Reset", "Resets boundary to a 2x2 square", boundary.ResetToSquare);

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Tooltip("Enable", "Enables all floors, ceilings, and nodes")))
                    boundary.SetBoundaryActive(true);
                else if (GUILayout.Button(Tooltip("Disable", "Disables all floors, ceilings, and nodes")))
                    boundary.SetBoundaryActive(false);
                GUILayout.EndHorizontal();

                EditorGUIUtility.labelWidth = 60;

                GUILayout.BeginHorizontal();
                boundary.Height = EditorGUILayout.FloatField("Height", boundary.Height);
                CreateButton("Reset", "Sets all their heights to this height", boundary.ResetHeights);
                CreateButton("Add", "Adds this height to the height of all nodes", boundary.AddHeights);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                boundary.Thickness = EditorGUILayout.FloatField("Thickness", boundary.Thickness);
                CreateButton("Reset Thickness", "Sets the thickness of all nodes to this thickness", boundary.ResetThickness);
                GUILayout.EndHorizontal();

                CreateButton("Invert", "Reverses the sibling order of all nodes", boundary.Invert);

                GUILayout.BeginHorizontal();
                CreateButton("Snap All", "Snaps all nodes to the grid size", boundary.SnapAll);
                CreateButton("Clamp All", "Clamps all nodes to the collider beneith them", boundary.ClampAll);
                GUILayout.EndHorizontal();

                EditorGUIUtility.labelWidth = 70;
                GUILayout.BeginHorizontal();
                temp = (Boundary)EditorGUILayout.ObjectField(Tooltip("Sync Data", "Drag in a scriptable object to clone its data to this game object"), temp, typeof(Boundary), true);
                if (temp != null && GUILayout.Button("Confirm Sync"))
                {
                    boundary.Copy(temp);
                    boundary.CompleteReset();
                    temp = null;
                }
                GUILayout.EndHorizontal();

                GUI.changed = false;
                boundary.Visible = GUILayout.Toggle(boundary.Visible, Tooltip("Visible", "The visibility of the viewport handles"));
                CheckGUIChanged(SceneView.RepaintAll);

                boundary.UsingFloor = GUILayout.Toggle(boundary.UsingFloor, Tooltip("Floor", "Should there be a floor collider to the boundary?"));

                if (boundary.UsingFloor)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(15);
                    boundary.WallsToBottom = GUILayout.Toggle(boundary.WallsToBottom, Tooltip("Walls to Bottom", "Should the walls extend to the bottom?"));
                    GUILayout.EndHorizontal();
                }

                boundary.UsingCeiling = GUILayout.Toggle(boundary.UsingCeiling, Tooltip("Ceiling", "Should there be a ceiling collider to the boundary?"));

                if (boundary.UsingCeiling)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(15);
                    boundary.WallsToTop = GUILayout.Toggle(boundary.WallsToTop, Tooltip("Walls to Top", "Should the walls extend to the top?"));
                    GUILayout.EndHorizontal();
                }

                boundary.UsingCorners = GUILayout.Toggle(boundary.UsingCorners, Tooltip("Corners", "Should the exterior of the boundary have corners?"));
            }

            void ShowRooms()
            {
                CreateTitle("Rooms");

                boundary.UsingRooms = GUILayout.Toggle(boundary.UsingRooms, Tooltip("Rooms", "Add mesh renderer and mesh filter components to all nodes and update their meshes/materials"));
                boundary.WallMat = (Material)EditorGUILayout.ObjectField(Tooltip("Wall Material", "Material placed on all node and corner mesh renderers"), boundary.WallMat, typeof(Material), false);

                if (boundary.UsingRooms)
                {
                    boundary.FloorMat = (Material)EditorGUILayout.ObjectField(Tooltip("Floor Material", "Material placed on the floor"), boundary.FloorMat, typeof(Material), false);
                    boundary.CeilingMat = (Material)EditorGUILayout.ObjectField(Tooltip("Ceiling Material", "Material placed on the ceiling"), boundary.CeilingMat, typeof(Material), false);

                    bool hasScale = false;

                    if (boundary.WallMat && boundary.WallMat.HasProperty(MeshHelper._MAINTEXPROPERTY))
                    {
                        hasScale = true;
                        boundary.WallScale = EditorGUILayout.Vector2Field(Tooltip("Wall Scale", "Scale of the wall material"), boundary.WallScale);
                    }

                    if (boundary.FloorMat && boundary.FloorMat.HasProperty(MeshHelper._MAINTEXPROPERTY))
                    {
                        hasScale = true;
                        boundary.FloorScale = EditorGUILayout.Vector2Field(Tooltip("Floor Scale", "Scale of the floor material"), boundary.FloorScale);
                    }

                    if (boundary.CeilingMat && boundary.CeilingMat.HasProperty(MeshHelper._MAINTEXPROPERTY))
                    {
                        hasScale = true;
                        boundary.CeilingScale = EditorGUILayout.Vector2Field(Tooltip("Ceiling Scale", "Scale of the ceiling material"), boundary.CeilingScale);
                    }

                    if (hasScale)
                    {
                        if (boundary.ScaleLock && GUILayout.Button("Unlock Scale"))
                            boundary.ScaleLock = false;

                        if (!boundary.ScaleLock && GUILayout.Button("Lock Scale"))
                            boundary.ScaleLock = true;
                    }

                    if (GUILayout.Button("Override Materials"))
                        boundary.UpdateMaterials(true);

                }

                GUI.changed = false;
                includedBoundaries.DoLayoutList();
                serializedObject.ApplyModifiedProperties();
                CheckGUIChanged(boundary.UpdateIncludedBoundaries);
            }

            void ShowPrefabs()
            {
                CreateTitle("Prefabs");

                GUI.changed = false;
                boundary.PrefabParent = (Transform)EditorGUILayout.ObjectField(Tooltip("Prefab Parent", "Where should the instantiated prefabs spawn?"), boundary.PrefabParent, typeof(Transform), true);

                if (GUI.changed == true && boundary.PrefabParent && boundary.PrefabParent.gameObject.scene.name == null)
                    boundary.PrefabParent = null;

                if (boundary.PrefabParent)
                {
                    boundary.Prefabs = (PrefabSO)EditorGUILayout.ObjectField(Tooltip("Prefabs", "The list of prefabs to randomly spawn"), boundary.Prefabs, typeof(PrefabSO), false);

                    if (boundary.Prefabs && boundary.Prefabs.Prefabs != null && boundary.Prefabs.Prefabs.Length > 0)
                    {
                        GUI.changed = false;
                        EditorGUIUtility.labelWidth = 110;
                        EditorGUIUtility.fieldWidth = 30;

                        boundary.UsingRaycasts = GUILayout.Toggle(boundary.UsingRaycasts, Tooltip("Enable Raycasts", "Should prefabs spawn on the surface of colliders?"));

                        if (boundary.UsingRaycasts)
                        {
                            boundary.RaycastDistanceMultiplier = Mathf.Max(0, EditorGUILayout.FloatField(Tooltip("Raycast Multiplier", "Extends the max distance of the raycasts"), boundary.RaycastDistanceMultiplier));
                            boundary.RaycastOffset = EditorGUILayout.FloatField(Tooltip("Raycast Offset", "Starting y offset"), boundary.RaycastOffset);
                        }

                        boundary.SpawnAtNodes = GUILayout.Toggle(boundary.SpawnAtNodes, Tooltip("Spawn at Nodes", "Spawn a prefab at each node"));

                        if (!boundary.SpawnAtNodes)
                        {
                            EditorGUILayout.BeginHorizontal();
                            boundary.MinDistance = Mathf.Max(EditorGUILayout.FloatField("Spawn Distance", boundary.MinDistance), 0.01f);

                            float minDistance = boundary.MinDistance;
                            float maxDistance = boundary.MaxDistance;
                            EditorGUILayout.MinMaxSlider(Tooltip("", "Minimum and maximum spacing of the prefabs"), ref minDistance, ref maxDistance, 0, Mathf.Ceil(boundary.MaxDistance * 1.6f) * 0.7f, GUILayout.Width(100));

                            if (GUI.changed)
                            {
                                boundary.MinDistance = minDistance;
                                boundary.MaxDistance = maxDistance;
                            }

                            boundary.MaxDistance = Mathf.Max(EditorGUILayout.FloatField(boundary.MaxDistance), boundary.MinDistance);
                            EditorGUILayout.EndHorizontal();
                        }

                        boundary.PrefabSpawn = (Spawn)EditorGUILayout.EnumPopup(Tooltip("Prefab Spawn", "Should the prefabs spawn on the top or bottom of the boundary?"), boundary.PrefabSpawn);

                        GUILayout.Button(Tooltip("Preview Prefabs", "Display where the prefabs would spawn"));
                        CheckGUIChanged(boundary.UpdatePrefabPositions);

                        if (boundary.PrefabPreview.Count != 0)
                        {
                            CreateButton("Spawn Prefabs", "Place the selected prefabs at the preview positions", boundary.PlacePrefabs);
                            CreateButton("Clear Prefabs", "Clear all previews and deletes all children under the prefab parent", boundary.ClearPrefabs);
                        }

                        if (boundary.PrefabParent.childCount > 0)
                        {
                            GUILayout.Space(10);
                            GUI.changed = false;
                            boundary.ConnectorParent = (Transform)EditorGUILayout.ObjectField(Tooltip("Connector Parent", "Where should the instantiated connectors spawn?"), boundary.ConnectorParent, typeof(Transform), true);

                            if (GUI.changed == true && boundary.ConnectorParent && boundary.ConnectorParent.gameObject.scene.name == null)
                                boundary.ConnectorParent = null;

                            if (boundary.ConnectorParent)
                            {
                                EditorGUILayout.PropertyField(connectors, Tooltip("Connectors", "The mesh filter to connect to the prefabs"));
                                serializedObject.ApplyModifiedProperties();

                                if (boundary.Connectors != null && boundary.Connectors.Length > 0)
                                {
                                    bool proceed = true;

                                    for (int i = 0; i < boundary.Connectors.Length; i++)
                                    {
                                        if (!boundary.Connectors[i])
                                            proceed = false;
                                    }

                                    if (proceed)
                                    {
                                        EditorGUILayout.BeginHorizontal();
                                        boundary.MinHeight = EditorGUILayout.FloatField("Height", boundary.MinHeight);

                                        float minHeight = boundary.MinHeight;
                                        float maxHeight = boundary.MaxHeight;
                                        GUI.changed = false;
                                        EditorGUILayout.MinMaxSlider(Tooltip("", "Minimum and maximum height of connectors"), ref minHeight, ref maxHeight, 0, Mathf.Ceil(boundary.MaxHeight * 1.6f) * 0.7f, GUILayout.Width(100));

                                        if (GUI.changed)
                                        {
                                            boundary.MinHeight = minHeight;
                                            boundary.MaxHeight = maxHeight;
                                        }

                                        boundary.MaxHeight = Mathf.Max(EditorGUILayout.FloatField(boundary.MaxHeight), boundary.MinHeight);
                                        EditorGUILayout.EndHorizontal();

                                        boundary.ScaleMulitplier = EditorGUILayout.Vector3Field(Tooltip("Scale Multiplier", "Which components should be affected by scaling?"), boundary.ScaleMulitplier);

                                        CreateButton("Connect Prefabs", "Instantiate the connectors", boundary.PlaceConnectors);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Input the scriptable object located in the project tab at Create->Rooms+Boundaries->Prefabs. Make sure there is at least one object in the array", MessageType.Info);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("Input the Transform where the prefabs spawn", MessageType.Info);
                }
            }
        }

        private void CreateTexture(Texture2D texture)
        {
            float imageWidth = EditorGUIUtility.currentViewWidth - 40;
            float imageHeight = imageWidth * texture.height / texture.width;
            Rect rect = GUILayoutUtility.GetRect(imageWidth, imageHeight);
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
        }

        [MenuItem("GameObject/3D Object/Boundary")]
        public static void Create()
        {
            Selection.activeGameObject = new GameObject("Boundary", typeof(Boundary));
            if (SceneView.lastActiveSceneView == null)
                return;

            Rect dimentions = SceneView.lastActiveSceneView.position;
            Vector2 center = new(dimentions.width * 0.5f, dimentions.height * 0.5f);

            Ray ray = HandleUtility.GUIPointToWorldRay(center);
            if (Physics.Raycast(ray, out RaycastHit hit, 100))
                Selection.activeGameObject.transform.position = hit.point;
            else
                Selection.activeGameObject.transform.position = ray.GetPoint(10);
        }
    }
}
#endif