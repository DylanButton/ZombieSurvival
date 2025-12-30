//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Main boundary component that manages nodes, covers, and user input from the inspector
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using System.Collections;
using static UnityEngine.Rendering.DebugUI;




#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SmallHedge.Boundaries
{
    [ExecuteInEditMode, AddComponentMenu("/")]
    public class Boundary : MonoBehaviour
    {
        // Public Fields
        public int BoundaryID { get; private set; } = 0;
        public BoundaryMenu menu = BoundaryMenu.GENERAL;
        public List<IncludedBoundariesData> IncludedBoundaries = new();
        public bool ScaleLock = true;
        public Transform PrefabParent;
        public Transform ConnectorParent;
        public IReadOnlyList<PrefabData> PrefabPreview => prefabPreview;
        public bool Killing { get; private set; } = false;

        // Private Fields
        //GENERAL
        [SerializeField, FormerlySerializedAs("Height")] private float height = 1;
        [SerializeField, FormerlySerializedAs("Thickness")] private float thickness = 0;
        [SerializeField, FormerlySerializedAs("Visible")] private bool visible = true;
        [SerializeField, FormerlySerializedAs("UsingCeiling")] private bool usingCeiling = false;
        [SerializeField, FormerlySerializedAs("UsingFloor")] private bool usingFloor = false;
        [SerializeField, FormerlySerializedAs("UsingCorners")] private bool usingCorners = false;
        [SerializeField] private bool wallsToTop = false;
        [SerializeField] private bool wallsToBottom = false;

        //ROOMS
        [SerializeField, FormerlySerializedAs("UsingRooms")] private bool usingRooms = false;
        [SerializeField, FormerlySerializedAs("WallMat")] private Material wallMat = null;
        [SerializeField, FormerlySerializedAs("FloorMat")] private Material floorMat = null;
        [SerializeField, FormerlySerializedAs("CeilingMat")] private Material ceilingMat = null;
        [SerializeField, FormerlySerializedAs("PitMat")] private Material holeMat = null;
        [SerializeField, FormerlySerializedAs("WallScale")] private Vector2 wallScale = Vector2.one;
        [SerializeField, FormerlySerializedAs("FloorScale")] private Vector2 floorScale = Vector2.one;
        [SerializeField, FormerlySerializedAs("CeilingScale")] private Vector2 ceilingScale = Vector2.one;

        //PREFABS
        [SerializeField, FormerlySerializedAs("Prefabs")] private PrefabSO prefabs;
        [SerializeField, FormerlySerializedAs("UsingRaycasts")] private bool usingRaycasts = true;
        [SerializeField, FormerlySerializedAs("SpawnAtNodes")] private bool spawnAtNodes = false;
        [SerializeField, FormerlySerializedAs("PrefabSpawn")] private Spawn prefabSpawn = Spawn.BOTTOM;
        [SerializeField, FormerlySerializedAs("MinDistance")] private float minDistance = 1;
        [SerializeField, FormerlySerializedAs("MaxDistance")] private float maxDistance = 1;
        [SerializeField, FormerlySerializedAs("MinHeight")] private float minHeight = 1;
        [SerializeField, FormerlySerializedAs("MaxHeight")] private float maxHeight = 1;
        [SerializeField, FormerlySerializedAs("ScaleMulitplier")] private Vector3 scaleMulitplier = new(0, 0, 1);
        [SerializeField, FormerlySerializedAs("RaycastDistanceMultiplier")] private float raycastDistanceMultiplier = 1;
        [SerializeField, FormerlySerializedAs("StartingOffset")] private float raycastOffset = 0;

        private List<Node> _NodeCache = null;
        private List<PrefabData> prefabPreview = new();
        private Transform nodeManager;
        private Cover ceiling;
        private Cover floor;
        private Vector3 prevPos;
        private bool _positionChanged = false;
        public bool PositionChanged
        {
            get => _positionChanged;
            private set
            {
                _positionChanged = value;
                if (value)
                {
                    foreach (var boundary in BoundaryHelper.GetIncludedBoundaries(this))
                    {
                        if (boundary.UsingCeiling)
                            MeshHelper.ToDoCoverUpdate.Add(boundary.GetCeiling);

                        if (boundary.UsingFloor)
                            MeshHelper.ToDoCoverUpdate.Add(boundary.GetFloor);
                    }
                }
            }
        }

        // General Properties
        public float Height
        {
            get => height;
            set
            {
                if (value == height)
                    return;

                if (value == 0)
                    value = 0.01f;

                height = value;
            }
        }

        public float Thickness
        {
            get => thickness;
            set
            {
                if (value == 0)
                    value = 0.01f;

                thickness = value;
            }
        }

        public bool Visible
        {
            get => visible;
            set => visible = value;
        }

        public bool UsingCeiling
        {
            get => usingCeiling;
            set
            {
                if (value == usingCeiling)
                    return;

                usingCeiling = value;
                ResetFloorCeiling();

                if (value)
                    MeshHelper.ToDoCoverUpdate.Add(GetCeiling);
                else
                    WallsToTop = false;
            }
        }

        public bool UsingFloor
        {
            get => usingFloor;
            set
            {
                if (value == usingFloor)
                    return;

                usingFloor = value;
                ResetFloorCeiling();

                if (value)
                    MeshHelper.ToDoCoverUpdate.Add(GetFloor);
                else
                    WallsToBottom = false;
            }
        }

        public bool UsingCorners
        {
            get => usingCorners;
            set
            {
                if (value == usingCorners)
                    return;

                usingCorners = value;
                UpdateWalls();
            }
        }

        public bool WallsToTop
        {
            get => wallsToTop;
            set
            {
                if (value == wallsToTop)
                    return;

                wallsToTop = value;

                foreach (var node in Nodes)
                    MeshHelper.ToDoMeshUpdate.Add(node);
            }
        }

        public bool WallsToBottom
        {
            get => wallsToBottom;
            set
            {
                if (value == wallsToBottom)
                    return;

                wallsToBottom = value;

                foreach (var node in Nodes)
                    MeshHelper.ToDoMeshUpdate.Add(node);
            }
        }

        // Room Properties
        public bool UsingRooms
        {
            get => usingRooms;
            set
            {
                if (value == usingRooms)
                    return;

                usingRooms = value;
                UpdateUsingRooms();
            }
        }

        public Material WallMat
        {
            get
            {
                if (!wallMat)
                    wallMat = MeshHelper.DefaultMaterial;
                return wallMat;
            }
            set => wallMat = value;
        }

        public Material FloorMat
        {
            get
            {
                if (!floorMat)
                    floorMat = MeshHelper.DefaultMaterial;
                return floorMat;
            }
            set => floorMat= value;
        }

        public Material CeilingMat
        {
            get
            {
                if (!ceilingMat)
                    ceilingMat = MeshHelper.DefaultMaterial;
                return ceilingMat;
            }
            set => ceilingMat = value;
        }

        public Material HoleMat
        {
            get
            {
                if (!holeMat)
                    holeMat = MeshHelper.DefaultMaterial;
                return holeMat;
            }
            set => holeMat = value;
        }

        public Vector2 WallScale
        {
            get => wallScale;
            set
            {
                if (value == wallScale)
                    return;

                if (ScaleLock)
                    value = SetScale(wallScale, value);

                wallScale = value;

                foreach (var node in Nodes)
                    node.UpdateMaterialScale();
            }
        }

        public Vector2 FloorScale
        {
            get => floorScale;
            set
            {
                if (value == floorScale)
                    return;

                if (ScaleLock)
                    value = SetScale(floorScale, value);

                floorScale = value;

                if (UsingFloor)
                    GetFloor.UpdateMaterialScale();
            }
        }

        public Vector2 CeilingScale
        {
            get => ceilingScale;
            set
            {
                if (value == ceilingScale)
                    return;

                if (ScaleLock)
                    value = SetScale(ceilingScale, value);

                ceilingScale = value;

                if (UsingCeiling)
                    GetCeiling.UpdateMaterialScale();
            }
        }

        // Prefab Properties
        public PrefabSO Prefabs
        {
            get => prefabs;
            set => prefabs = value;
        }

        public bool UsingRaycasts
        {
            get => usingRaycasts;
            set => usingRaycasts = value;
        }

        public bool SpawnAtNodes
        {
            get => spawnAtNodes;
            set => spawnAtNodes = value;
        }

        public Spawn PrefabSpawn
        {
            get => prefabSpawn;
            set => prefabSpawn = value;
        }

        public float MinDistance
        {
            get => minDistance;
            set => minDistance = value;
        }

        public float MaxDistance
        {
            get => maxDistance;
            set => maxDistance = value;
        }

        public GameObject[] Connectors;

        public float MinHeight
        {
            get => minHeight;
            set => minHeight = value;
        }

        public float MaxHeight
        {
            get => maxHeight;
            set => maxHeight = value;
        }

        public Vector3 ScaleMulitplier
        {
            get => scaleMulitplier;
            set => scaleMulitplier = value;
        }

        public float RaycastDistanceMultiplier
        {
            get => raycastDistanceMultiplier;
            set => raycastDistanceMultiplier = value;
        }

        public float RaycastOffset
        {
            get => raycastOffset;
            set => raycastOffset = value;
        }

        // Reference Properties
        public List<Node> Nodes
        {
            get
            {
                if (_NodeCache != null)
                    return _NodeCache;


                _NodeCache = GetNodeManager.GetComponentsInChildren<Node>().ToList();
                return _NodeCache;
            }
        }

        public Transform GetNodeManager
        {
            get
            {
                if (nodeManager)
                    return nodeManager;

                nodeManager = transform.Find("Node Manager");

                if (nodeManager)
                    return nodeManager;

                for (int i = 0; i < transform.childCount; ++i)
                    if (transform.GetChild(i).gameObject.GetComponents<Component>().Length == 1)
                        nodeManager = transform.GetChild(i);

                if (nodeManager)
                    return nodeManager;

                nodeManager = new GameObject("Node Manager").transform;
                nodeManager.parent = transform;
                nodeManager.SetSiblingIndex(0);
                nodeManager.localPosition = Vector3.zero;
                return nodeManager;
            }
        }

        public Cover GetFloor
        {
            get
            {
                if (floor)
                    return floor;

                for (int i = 0; i < transform.childCount; ++i)
                {
                    transform.GetChild(i).TryGetComponent(out floor);

                    if (floor && !floor.Ceiling)
                        return floor;
                }

                GameObject floorObj = new("Floor");
                floorObj.SetActive(false);
                floor = floorObj.AddComponent<Cover>();
                floor.Ceiling = false;
                floorObj.transform.parent = transform;
                floorObj.transform.SetSiblingIndex(1);
                floorObj.SetActive(true);

                if (UsingRooms)
                {
                    floor.UpdateMaterials();
                    floor.UpdateMaterialScale();
                }

                return floor;
            }
        }

        public Cover GetCeiling
        {
            get
            {
                if (ceiling)
                    return ceiling;

                for (int i = 0; i < transform.childCount; ++i)
                {
                    transform.GetChild(i).TryGetComponent(out ceiling);

                    if (ceiling && ceiling.Ceiling)
                        return ceiling;
                }

                GameObject ceilingObj = new("Ceiling");
                ceilingObj.SetActive(false);
                ceiling = ceilingObj.AddComponent<Cover>();
                ceiling.Ceiling = true;
                ceilingObj.transform.parent = transform;
                ceilingObj.transform.SetSiblingIndex(1);
                ceilingObj.SetActive(true);

                if (UsingRooms)
                {
                    ceiling.UpdateMaterials();
                    ceiling.UpdateMaterialScale();
                }

                return ceiling;
            }
        }

        // Unity Lifecycle Methods
        private void Start()
        {
            menu = BoundaryMenu.GENERAL;
        }

        private void OnEnable()
        {
            prevPos = transform.localPosition;
            _NodeCache = null;

#if UNITY_EDITOR
            EditorApplication.delayCall += () =>
            {
                if (!this)
                    return;

                GlobalSceneViewHandler.AddBoundary(this);
                UpdateIncludedBoundaries();
                ValidateNodeCount();
            };


#else
            StartCoroutine(Delay());
            IEnumerator Delay()
            {
                yield return null;
                GlobalSceneViewHandler.AddBoundary(this);
                UpdateIncludedBoundaries();
            }
#endif
        }

        private void OnDestroy()
        {
            foreach (var boundary in GlobalSceneViewHandler.GetBoundaries())
            {
                bool changed = false;

                List<IncludedBoundariesData> includedBoundary = boundary.IncludedBoundaries;
                for (int i = 0; i < includedBoundary.Count; ++i)
                {
                    if (includedBoundary[i].Boundary == this)
                    {
                        changed = true;
                        includedBoundary.RemoveAt(i--);
                        boundary.UpdateMaterials();
                    }
                }

                if (changed)
                {
                    if (boundary.UsingFloor)
                        MeshHelper.ToDoCoverUpdate.Add(boundary.GetFloor);
                    if (boundary.ceiling)
                        MeshHelper.ToDoCoverUpdate.Add(boundary.GetCeiling);
                }
            }
        }

        // Update Methods
        public void OnUpdate()
        {
            if (GetNodeManager.childCount == 0)
                return;

            _NodeCache = null;
            foreach (var node in Nodes)
                node.OnUpdate();
            if(transform.localPosition != prevPos)
            {
                prevPos = transform.localPosition;
                PositionChanged = true;
            }
        }

        public void OnScene(int boundaryID)
        {
#if UNITY_EDITOR
            BoundaryID = boundaryID;
            if (GetNodeManager.childCount == 0)
                return;

            List<Node> allNodes = Nodes;
            LinkedList<Node> selectedNodes = EditorHelper.GetSelectedNodes(this);

            SetSelectedNodes();
            DrawCovers();
            DisplayWalls();
            PrefabChecks();

            void SetSelectedNodes()
            {
                foreach (var node in allNodes)
                    node.Selected = selectedNodes.Contains(node);
            }

            void DisplayWalls()
            {
                if (!Visible)
                    return;

                foreach (var node in allNodes)
                {
                    if(node.Active)
                    {
                        EditorHelper.DisplayWall(node);
                        EditorHelper.DisplayInteractables(node);
                        DisplayHoles(node);
                    }
                }

                void DisplayHoles(Node node)
                {
                    if (Selection.objects.Length == 1 && node.Selected)
                    {
                        if (Event.current.control)
                        {
                            if (InputHelper.MouseReleased)
                            {
                                List<Vector2> hole = EditorHelper.GenerateHole(node);
                                if (hole != null)
                                    node.PlaceHole(hole);
                            }

                            if (InputHelper.MouseHeld)
                                EditorHelper.PreviewHole(node);
                        }

                        if (node.Holes.Count > 0)
                            EditorHelper.DisplayHole(node);
                    }
                }
            }

            void DrawCovers()
            {
                if (!Visible)
                    return;

                if (UsingFloor)
                {
                    EditorHelper.DisplayCover(GetFloor, UsingRooms);
                    DisplayHoles(floor);
                }

                if (UsingCeiling)
                {
                    EditorHelper.DisplayCover(GetCeiling, UsingRooms);
                    DisplayHoles(ceiling);
                }

                void DisplayHoles(Cover cover)
                {
                    if (Selection.objects.Length == 1 && Selection.activeGameObject == cover.gameObject)
                    {
                        if (Event.current.control)
                        {
                            if (InputHelper.MouseReleased)
                                EditorHelper.GenerateHole(cover);

                            if (InputHelper.MouseHeld)
                                EditorHelper.PreviewHole(cover);
                        }
                    }
                }
            }

            void PrefabChecks()
            {
                if (menu == BoundaryMenu.PREFABS && Selection.activeGameObject == gameObject)
                    EditorHelper.DisplayPrefabPositions(this);
            }
#endif
        }

        // Configuration Methods
        public void ResetToSquare()
        {
            Thickness = 0;
            UsingCorners = false;
            BoundaryHelper.DestroyAllOfType<Node>(this, GetNodeManager);

            Vector3[] positions = { new(1, 0, 1), new(-1, 0, 1), new(-1, 0, -1), new(1, 0, -1) };

            for (int i = 0; i < 4; ++i)
            {
                GameObject nodeObj = new();
                nodeObj.transform.parent = nodeManager;
                Node node = nodeObj.AddComponent<Node>();
                node.Thickness = 0;
                node.Height = 1;
                nodeObj.transform.localPosition = positions[i];
            }

            RenameNodes();
            IncludedBoundaries.Clear();
        }

        public void CompleteReset()
        {
            GlobalSceneViewHandler.AddBoundary(this);
            ResetReferences();
            RenameNodes();
            ResetFloorCeiling();
            UpdateUsingRooms();
            UpdateWalls();
            UpdateCovers();
        }

        public void ResetReferences()
        {
            nodeManager = null;
            ceiling = null;
            floor = null;
            ResetNodeReferences();
        }

        public void ResetNodeReferences()
        {
            foreach (var node in Nodes)
                node.ResetReferences();
        }

        public void ResetFloorCeiling()
        {
            floor = null;
            ceiling = null;
            List<GameObject> toDelete = new();

            foreach (var cover in GetComponentsInChildren<Cover>())
            {
                bool kill = true;

                if (UsingFloor && !floor && !cover.Ceiling)
                {
                    kill = false;
                    floor = cover;
                }

                if (UsingCeiling && !ceiling && cover.Ceiling)
                {
                    kill = false;
                    ceiling = cover;
                }

                if (kill)
                    toDelete.Add(cover.gameObject);
            }

            foreach (GameObject child in toDelete)
                DestroyImmediate(child);

            if (UsingFloor && !floor)
                MeshHelper.ToDoCoverUpdate.Add(floor);

            if (UsingCeiling && !ceiling)
                MeshHelper.ToDoCoverUpdate.Add(ceiling);
        }
        public void Copy(Boundary Original)
        {
            // GENERAL
            Height = Original.Height;
            Thickness = Original.Thickness;
            Visible = Original.Visible;
            UsingCeiling = Original.UsingCeiling;
            UsingFloor = Original.UsingFloor;
            UsingCorners = Original.UsingCorners;
            WallsToTop = Original.WallsToTop;
            WallsToBottom = Original.WallsToBottom;

            // ROOMS
            UsingRooms = Original.UsingRooms;
            WallMat = Original.WallMat;
            FloorMat = Original.FloorMat;
            CeilingMat = Original.CeilingMat;
            HoleMat = Original.HoleMat;
            WallScale = Original.WallScale;
            FloorScale = Original.FloorScale;
            CeilingScale = Original.CeilingScale;
            IncludedBoundaries.Clear();
        }

        // Node Management Methods
        public bool ValidateNodeCount(Node ignore = null)
        {
            for (int i = 0; i < GetNodeManager.childCount; ++i)
            {
                if (nodeManager.GetChild(i).TryGetComponent(out Node node) && node != ignore)
                    return true;
            }

            ResetToSquare();
            return false;
        }

        public void RenameNodes()
        {
            _NodeCache = null;
            List<Node> nodes = Nodes;

            for (int i = 0; i < nodes.Count; ++i)
                nodes[i].name = "Node " + i;
        }


        public void ExtrudeNode(Node node, int direction)
        {
            BoundaryHelper.ExtrudeNode(node, direction);
        }

        public void Invert()
        {
            BoundaryHelper.Invert(this);
        }

        // Update Methods
        public void UpdateMaterials(bool overrideMaterials = false)
        {
            if (UsingFloor)
                GetFloor.UpdateMaterials(overrideMaterials);

            if (UsingCeiling)
                GetCeiling.UpdateMaterials(overrideMaterials);

            foreach (var node in Nodes)
                node.UpdateMaterials(overrideMaterials);
        }

        public void UpdateUsingRooms()
        {
            foreach (var node in Nodes)
                node.UpdateUsingRooms();

            if (UsingFloor)
                GetFloor.UpdateUsingRooms();

            if (UsingCeiling)
                GetCeiling.UpdateUsingRooms();
        }

        public void UpdateWalls()
        {
            foreach (var node in Nodes)
                MeshHelper.ToDoMeshUpdate.Add(node);
        }

        public void UpdateCovers()
        {
            if (UsingFloor)
                MeshHelper.ToDoCoverUpdate.Add(GetFloor);

            if (UsingCeiling)
                MeshHelper.ToDoCoverUpdate.Add(GetCeiling);
        }

        public void UpdateIncludedBoundaries()
        {
            bool blankFound = false;

            for (int i = 0; i < IncludedBoundaries.Count; ++i)
            {
                IncludedBoundariesData data = IncludedBoundaries[i];

                if(data.Boundary)
                    data.InstanceID = data.Boundary.GetInstanceID();
                else
                {
                    bool found = false;

                    foreach (var boundary in GlobalSceneViewHandler.GetBoundaries())
                    {
                        if (boundary.GetInstanceID() == data.InstanceID)
                        {
                            data.Boundary = boundary;
                            data.InstanceID = boundary.GetInstanceID();
                            found = true;
                            break;
                        }
                    }

                    if (!found && RemoveBoundary(ref i))
                        continue;
                }

                IncludedBoundaries[i] = data;
            }
            
            bool RemoveBoundary(ref int i)
            {
                if (blankFound)
                {
                    IncludedBoundaries.RemoveAt(i--);
                    return true;
                }
                else
                {
                    blankFound = true;
                    return false;
                }
            }
        }

        // Height and Thickness Methods
        public void ResetHeights()
        {
            foreach (var node in Nodes)
                node.Height = Height;
        }

        public void AddHeights()
        {
            foreach (var node in Nodes)
                node.Height += Height;
        }

        public void ResetThickness()
        {
            foreach (var node in Nodes)
                node.Thickness = Thickness;
        }

        // Utility Methods
        public void SetBoundaryActive(bool active)
        {
            if (UsingCeiling)
                GetCeiling.Active = active;

            if (UsingFloor)
                GetFloor.Active = active;

            foreach (Node node in Nodes)
                node.Active = active;
        }

        public void SetBoundary(IncludedBoundariesData includedBoundary, int index)
        {
            if ((includedBoundary.HoleMaterial == null || MeshHelper.DefaultMaterial && includedBoundary.HoleMaterial.shader == MeshHelper.DefaultMaterial.shader) && includedBoundary.Boundary)
                includedBoundary.HoleMaterial = new(includedBoundary.Boundary.WallMat);

            IncludedBoundaries[index] = includedBoundary;

            if (TryUpdateMaterials())
                UpdateMaterials();

            if (!includedBoundary.Boundary)
                UpdateIncludedBoundaries();

            bool TryUpdateMaterials()
            {
                if (UsingRooms || IncludedBoundaries[index].HoleMaterial != includedBoundary.HoleMaterial)
                    return true;

                    Boundary boundary = includedBoundary.Boundary;
                if (boundary.usingFloor && boundary.GetFloor.NumMaterials != IncludedBoundaries.Count)
                    return true;
                if (boundary.usingCeiling && boundary.GetCeiling.NumMaterials != IncludedBoundaries.Count)
                    return true;
                return false;
            }
        }

        public void ClampAll()
        {
            foreach (var node in Nodes)
                node.ClampDown();
        }

        public void SnapAll()
        {
            foreach (var node in Nodes)
                node.Snap();
        }
        public void SetKilling(bool killing)
        {
            Killing = killing;
        }

        // Prefab Methods
        public void UpdatePrefabPositions()
        {
            prefabPreview = PrefabHelper.GetPrefabPositions(this);
#if UNITY_EDITOR
            SceneView.RepaintAll();
#endif
        }

        public void ClearPrefabs()
        {
            prefabPreview.Clear();

            while (PrefabParent.childCount > 0)
                DestroyImmediate(PrefabParent.GetChild(0).gameObject);
        }

        public void PlacePrefabs()
        {
            PrefabHelper.SpawnPrefabs(this);
        }

        public void PlaceConnectors()
        {
            PrefabHelper.SpawnConnectors(this);
        }
        private Vector2 SetScale(Vector2 oldScale, Vector2 newScale)
        {
            if (newScale.x != oldScale.x)
            {
                if (oldScale.x == 0)
                    newScale = new Vector2(0.01f, 0.01f);
                else
                    newScale.y *= newScale.x / oldScale.x;
            }
            else
            {
                if (oldScale.y == 0)
                    newScale = new Vector2(0.01f, 0.01f);

                newScale.x *= newScale.y / ceilingScale.y;
            }

            return newScale;
        }
    }
}