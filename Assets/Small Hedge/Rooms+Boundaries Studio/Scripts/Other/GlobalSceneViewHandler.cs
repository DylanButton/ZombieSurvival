//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Runs all the handles and updates
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Rendering;
using static SmallHedge.Boundaries.InputHelper;

namespace SmallHedge.Boundaries
{
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public static class GlobalSceneViewHandler
    {
        [SerializeField] private static readonly HashSet<Boundary> boundaries = new();

#if UNITY_EDITOR
        static GlobalSceneViewHandler()
        {
            SceneView.duringSceneGui += OnScene;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
                boundaries.RemoveWhere(b => b == null);
        }
        private static void OnScene(SceneView sceneview)
        {
            EventChecks();
            BoundaryChecks();
            GenerationDisplay();

            void EventChecks()
            {
                MouseReleased = false;

                if (Event.current.button != 0)
                    return;

                if (Event.current.type == EventType.MouseDown)
                {
                    ClickedAway = NearestHandle == HandleUtility.nearestControl;
                    NearestHandle = HandleUtility.nearestControl;
                    EnterMousePosition = Event.current.mousePosition;
                    ExitMousePosition = Vector2.zero;
                    MouseHeld = true;
                }
                else if (Event.current.type == EventType.MouseUp)
                {
                    ExitMousePosition = Event.current.mousePosition;
                    MouseReleased = true;
                    MouseHeld = false;
                }
            }
            void BoundaryChecks()
            {
                CompareFunction prevZTest = Handles.zTest;

                if (Settings.Occlude)
                    Handles.zTest = CompareFunction.Less;
                else
                    Handles.zTest = CompareFunction.NotEqual;

                int n = 0;
                ScrollChecks();

                boundaries.RemoveWhere(b => b == null);
                foreach (Boundary boundary in boundaries)
                    boundary.OnScene(n++);

                MergeChecks();
                Handles.zTest = prevZTest;

                void ScrollChecks()
                {
                    if (!Event.current.shift || !Event.current.isScrollWheel || (Selection.gameObjects.Length == 0))
                        return;

                    if (Settings.Scroll == ShiftScroll.HEIGHT)
                    {
                        foreach (var obj in Selection.gameObjects)
                            if(obj.TryGetComponent(out Node node))
                                node.Height += Event.current.delta.x * 0.05f;
                    }
                    else
                    {
                        foreach (var obj in Selection.gameObjects)
                            if (obj.TryGetComponent(out Node node))
                                node.Thickness += Event.current.delta.x * 0.05f;
                    }
                }
                void MergeChecks()
                {
                    if (Event.current.control && Event.current.keyCode == KeyCode.M)
                    {
                        List<Node> selectedNodes = new();
                        GameObject[] selection = Selection.gameObjects;
                        foreach (GameObject g in selection)
                            if (g.TryGetComponent(out Node node))
                                selectedNodes.Add(node);

                        if (selectedNodes.Count == 2 && selection.Length == selectedNodes.Count)
                            BoundaryHelper.MergeSelectedNodes(selectedNodes[0], selectedNodes[1]);
                    }
                }
            }
            void GenerationDisplay()
            {
                if(Generate.GenerationPositions.Count > 0)
                    EditorHelper.DisplayGenerationPreview();
            }
        }
        private static void OnEditorUpdate()
        {
            if (Application.isPlaying)
                return;
            OnUpdate();
        }
#endif
        private static void OnUpdate()
        {
            boundaries.RemoveWhere(b => b == null);

            foreach (Boundary boundary in boundaries)
                boundary.OnUpdate();

            foreach (Node node in MeshHelper.ToDoMeshUpdate)
            {
                if (!node)
                    continue;

                Boundary currentBoundary = node.GetBoundary;
                node.UpdateWall();
                if (node.HeightChanged && currentBoundary.UsingCeiling)
                {
                    MeshHelper.ToDoCoverUpdate.Add(currentBoundary.GetCeiling);
                    currentBoundary.GetCeiling.ResetMeshCache();
                }
                if(node.PositionChanged)
                {
                    if(currentBoundary.UsingCeiling)
                    {
                        MeshHelper.ToDoCoverUpdate.Add(currentBoundary.GetCeiling);
                        currentBoundary.GetCeiling.ResetMeshCache();
                    }
                    if (currentBoundary.UsingFloor)
                    {
                        MeshHelper.ToDoCoverUpdate.Add(currentBoundary.GetFloor);
                        currentBoundary.GetFloor.ResetMeshCache();
                    }
                }

                node.ResetChangeStates();
            }

            foreach (Cover cover in MeshHelper.ToDoCoverUpdate)
            {
                if(cover && cover.GetBoundary)
                {
                    cover.UpdateCover();
                    cover.ResetChangeStates();
                }
            }

            MeshHelper.ToDoMeshUpdate.Clear();
            MeshHelper.ToDoCoverUpdate.Clear();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnRuntimeInitialize()
        {
            var go = new GameObject("Boundary Runtime Update")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            go.AddComponent<BoundaryRuntimeUpdate>();
            Object.DontDestroyOnLoad(go);
        }
        public static void AddBoundary(Boundary boundary)
        {
            boundaries.Add(boundary);
        }
        public static IReadOnlyList<Boundary> GetBoundaries()
        {
            return boundaries.ToList();
        }
        private class BoundaryRuntimeUpdate : MonoBehaviour
        {
            private void LateUpdate()
            {
                if(Settings.Runtime)
                    OnUpdate();
            }
        }
    }
}