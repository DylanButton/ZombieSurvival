//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Manages wall nodes, their position, collider, mesh, and hole configurations
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Experimental.GraphView;

#endif
using UnityEngine;
using UnityEngine.Serialization;
using static SmallHedge.Boundaries.MeshHelper;

namespace SmallHedge.Boundaries
{
    [ExecuteInEditMode, AddComponentMenu("/")]
    public class Node : MonoBehaviour, IgnoreRaycast
    {
        //Public Fields
        public bool Selected = false;
        public bool DisableHandles = false;
        public bool[] ShowHoleDropdown = new bool[0];
        public List<Vector2> HolePositionChanges = new();
        public float interpolatedValue = 0.5f;

        //Private Fields
        [SerializeField] private float prevY = 0;
        [SerializeField, FormerlySerializedAs("Height")] private float height = 1;
        [SerializeField, FormerlySerializedAs("Thickness")] private float thickness = 0;
        [SerializeField, FormerlySerializedAs("Active")] private bool active = true;
        [SerializeField, FormerlySerializedAs("RemoveSides")] private bool removeSides = false;
        [SerializeField] private List<Hole2D> holes = new();
        [SerializeField] private Material wallMaterial = null;
        [SerializeField] private Material holeMaterial = null;
        [SerializeField] private int prevInstanceID;

        private bool allowSplit = true;
        private int _holeVerts = 4;
        private bool _holeCountChanged = false;
        private bool _heightChanged = false;
        private bool _thicknessChanged = false;
        private bool _positionChanged = false;
        private bool _sidesChanged = false;
        private bool _wallsToTopChanged = false;
        private bool _wallsToBottomChanged = false;
        private Node next, previous;
        private Boundary boundary;
        private MeshCollider meshCol;
        private MeshRenderer meshRenderer;
        private MeshFilter meshFilter;
        private Vector3 prevPos;

        //Properties
        public int HoleVerts
        {
            get => _holeVerts;
            set => _holeVerts = Mathf.Max(value, 3);
        }

        public float PrevY
        {
            get => prevY;
            set => PrevY = value;
        }

        public float Height
        {
            get => height;
            set
            {
                if (value == height) return;
                height = value;
                HeightChanged = true;
            }
        }

        public float Thickness
        {
            get => thickness;
            set
            {
                if (value == thickness) return;
                thickness = value;
                ThicknessChanged = true;
            }
        }

        public bool Active
        {
            get => active;
            set
            {
                if (value == active) return;
                active = value;
                UpdateActive();
            }
        }

        public bool RemoveSides
        {
            get => removeSides;
            set
            {
                if (value == removeSides) return;
                removeSides = value;
                SidesChanged = true;
            }
        }

        public IReadOnlyList<Hole2D> Holes => holes;

        public Material WallMaterial
        {
            get
            {
                if (wallMaterial && DefaultMaterial && wallMaterial.shader != DefaultMaterial.shader)
                    return wallMaterial;

                wallMaterial = GetBoundary.WallMat;
                return wallMaterial;
            }
            set
            {
                if (value == wallMaterial) return;
                wallMaterial = value;
                UpdateMaterials();
            }
        }

        public Material HoleMaterial
        {
            get
            {
                if (holeMaterial && DefaultMaterial && holeMaterial.shader != DefaultMaterial.shader)
                    return holeMaterial;

                holeMaterial = WallMaterial;
                return holeMaterial;
            }
            set => holeMaterial = value;
        }

        //Reference Properties
        public Boundary GetBoundary
        {
            get
            {
                if (boundary != null)
                    return boundary;

                if (transform.parent && transform.parent.parent)
                    transform.parent.parent.TryGetComponent(out boundary);

                return boundary;
            }
        }

        public MeshCollider GetMeshCol
        {
            get
            {
                if (meshCol)
                    return meshCol;

                if (TryGetComponent(out meshCol))
                    return meshCol;

                meshCol = gameObject.AddComponent<MeshCollider>();
#if UNITY_EDITOR
                UnityEditorInternal.ComponentUtility.MoveComponentDown(meshCol);
#endif
                return meshCol;
            }
        }

        private MeshRenderer GetMeshRenderer
        {
            get
            {
                if (meshRenderer)
                    return meshRenderer;

                if (TryGetComponent(out meshRenderer))
                    return meshRenderer;

                meshRenderer = gameObject.AddComponent<MeshRenderer>();
#if UNITY_EDITOR
                UnityEditorInternal.ComponentUtility.MoveComponentDown(meshRenderer);
#endif
                return meshRenderer;
            }
        }

        private MeshFilter GetMeshFilter
        {
            get
            {
                if (meshFilter)
                    return meshFilter;

                if (TryGetComponent(out meshFilter))
                    return meshFilter;

                meshFilter = gameObject.AddComponent<MeshFilter>();
#if UNITY_EDITOR
                UnityEditorInternal.ComponentUtility.MoveComponentDown(meshFilter);
#endif
                return meshFilter;
            }
        }

        //Change State Properties
        public bool HoleCountChanged
        {
            get => _holeCountChanged;
            private set
            {
                _holeCountChanged = value;
                if (value)
                    ToDoMeshUpdate.Add(this);
            }
        }

        public bool HeightChanged
        {
            get => _heightChanged;
            set
            {
                _heightChanged = value;
                if (value)
                {
                    ToDoMeshUpdate.Add(this);
                    UpdateIncludedBoundaries(true);
                    GetPrevious().SetHeightChangedWithoutPropagation();
                }
            }
        }

        public void SetHeightChangedWithoutPropagation()
        {
            _heightChanged = true;
            ToDoMeshUpdate.Add(this);
        }

        public bool ThicknessChanged
        {
            get => _thicknessChanged;
            private set
            {
                _thicknessChanged = value;
                if (value)
                {
                    ToDoMeshUpdate.Add(this);
                    if (GetBoundary.UsingCorners)
                        GetNext().SetThicknessChangedWithoutPropagation();
                }
            }
        }

        public void SetThicknessChangedWithoutPropagation()
        {
            _thicknessChanged = true;
            ToDoMeshUpdate.Add(this);
        }

        public bool PositionChanged
        {
            get => _positionChanged;
            private set
            {
                _positionChanged = value;
                if (value)
                {
                    ToDoMeshUpdate.Add(this);
                    GetPrevious().SetPositionChangedWithoutPropagation();
                    if (GetBoundary.UsingCorners)
                        GetNext().SetPositionChangedWithoutPropagation();
                }
            }
        }

        public void SetPositionChangedWithoutPropagation()
        {
            _positionChanged = true;
            ToDoMeshUpdate.Add(this);
        }

        public bool SidesChanged
        {
            get => _sidesChanged;
            private set
            {
                _sidesChanged = value;
                if (value)
                    ToDoMeshUpdate.Add(this);
            }
        }

        public bool WallsToTopChanged
        {
            get => _wallsToTopChanged;
            private set
            {
                _wallsToTopChanged = value;
                if (value)
                    ToDoMeshUpdate.Add(this);
            }
        }

        public bool WallsToBottomChanged
        {
            get => _wallsToBottomChanged;
            private set
            {
                _wallsToBottomChanged = value;
                if (value)
                    ToDoMeshUpdate.Add(this);
            }
        }

        //Unity Lifecycle
        private void OnEnable()
        {
            prevPos = transform.localPosition;
        }
        private void Start()
        {
            if (Settings.Split && allowSplit && prevInstanceID != GetInstanceID())
                transform.position = 0.5f * (transform.position + GetNext().transform.position);

            allowSplit = true;
            prevInstanceID = GetInstanceID();

#if UNITY_EDITOR
            UnityEditorInternal.ComponentUtility.MoveComponentUp(this);
            UnityEditorInternal.ComponentUtility.MoveComponentUp(this);
            UnityEditorInternal.ComponentUtility.MoveComponentUp(this);
#endif

            UpdateNeighbours();
            if(GetBoundary.UsingRooms)
                UpdateMaterials();
            boundary.RenameNodes();
        }

        private void OnDestroy()
        {
            if (!gameObject.scene.isLoaded)
                return;

            if (GetBoundary.Killing)
                return;

            PositionChanged = true;
            GetNext();
            GetPrevious();

            next.previous = previous;
            previous.next = next;

            UpdateIncludedBoundaries();
            boundary.RenameNodes();

#if UNITY_EDITOR
            boundary.ValidateNodeCount(this);
#endif
        }

        //Public Methods
        public void OnUpdate()
        {
            if (!Active)
                return;

            if (transform.localPosition != prevPos)
            {
                UpdateIncludedBoundaries();
                PositionChanged = true;
                prevPos = transform.localPosition;
            }
        }

        public void SetHolePoint(int hole, int index, Vector2 point)
        {
            if (Holes[hole].Points[index] != point)
            {
                Holes[hole].SetPoint(index, point);
                HolePositionChanges.Add(new(hole, index));
                ToDoMeshUpdate.Add(this);
            }
        }

        public void SetHoleOffset(int hole, Vector2 offset)
        {
            if (Holes[hole].Offset != offset)
            {
                Holes[hole].SetOffset(offset);
                for (int i = 0; i < Holes[hole].Points.Count; ++i)
                    HolePositionChanges.Add(new(hole, i));

                ToDoMeshUpdate.Add(this);
            }
        }

        public void AddHole(Hole2D hole)
        {
            holes.Add(hole);
            HoleCountChanged = true;
        }

        public void RemoveHole(int index)
        {
            holes.RemoveAt(index);
            HoleCountChanged = true;
        }

        public void RemoveHolePoint(int hole, int index)
        {
            Holes[hole].RemovePoint(index);
            HoleCountChanged = true;
        }

        public void AddHolePoint(int hole, int index, Vector2 point)
        {
            Holes[hole].AddPoint(index, point);
            HoleCountChanged = true;
        }

        public void SetHoleMaterial(int hole, Material material)
        {
            if (Holes[hole].Material != material)
            {
                Holes[hole].SetMaterial(material);
                UpdateMaterials();
            }
        }

        public bool ParentCheck(Boundary boundary) => GetBoundary == boundary;

        public void ResetReferences()
        {
            meshCol = null;
            meshRenderer = null;
            meshFilter = null;
            boundary = null;
            next = null;
            previous = null;
        }

        public void UpdateActive()
        {
            if (Active)
            {
                UpdateCollider();
                UpdateUsingRooms();
            }
            else
            {
                if (meshCol || TryGetComponent(out meshCol))
                    DestroyImmediate(meshCol);

                if (meshFilter || TryGetComponent(out meshFilter))
                    DestroyImmediate(meshFilter);

                if (meshRenderer || TryGetComponent(out meshRenderer))
                    DestroyImmediate(meshRenderer);
            }
        }

        public void Extrude() => GetBoundary.ExtrudeNode(this, -1);
        public void Intrude() => GetBoundary.ExtrudeNode(this, 1);

        public void UpdateUsingRooms()
        {
            if (!Active)
                return;

            if (!GetBoundary.UsingRooms)
            {
                if (meshFilter || TryGetComponent(out meshFilter))
                    DestroyImmediate(meshFilter);

                if (meshRenderer || TryGetComponent(out meshRenderer))
                    DestroyImmediate(meshRenderer);
            }
            else
            {
                _ = GetMeshRenderer;
                UpdateMesh();
                UpdateMaterials();
                UpdateMaterialScale();
            }
        }

        public void UpdateWall()
        {
            if (!Active)
                return;

            UpdateCollider();

            if (GetBoundary.UsingRooms)
                UpdateMesh();
        }

        public void DisallowSplit() => allowSplit = false;
        public void Reconfigure()
        {
            UpdateNext();
            UpdatePrevious();
        }

        public void ResetChangeStates()
        {
            HolePositionChanges.Clear();
            HoleCountChanged = false;
            HeightChanged = false;
            ThicknessChanged = false;
            PositionChanged = false;
            SidesChanged = false;
            WallsToTopChanged = false;
            WallsToBottomChanged = false;
        }

        public Node GetPrevious()
        {
            if (!previous)
                UpdatePrevious();

            return previous;
        }

        public Node GetNext()
        {
            if (!next)
                UpdateNext();

            return next;
        }

        public void UpdateMaterials(bool overrideMaterials = false)
        {
            if (!Active)
                return;

            _ = GetMeshRenderer;

            if (overrideMaterials)
            {
                wallMaterial = null;
                holeMaterial = null;
            }

            List<Material> materials = new() { WallMaterial };

            for (int i = 0; i < Holes.Count; ++i)
            {
                if(overrideMaterials)
                    Holes[i].SetMaterial(null);

                if (!Holes[i].Material || DefaultMaterial && Holes[i].Material.shader == DefaultMaterial.shader)
                    Holes[i].SetMaterial(HoleMaterial);

                materials.Add(Holes[i].Material);
            }

            meshRenderer.sharedMaterials = materials.ToArray();
        }

        public void UpdateMaterialScale()
        {
            if (!Active)
                return;

            foreach (var material in GetMeshRenderer.sharedMaterials)
                if (material && material.HasProperty(_MAINTEXPROPERTY))
                    material.mainTextureScale = GetBoundary.WallScale;
        }

        public void ClampDown() => BoundaryHelper.ClampDown(this);
        public void Snap() => BoundaryHelper.SnapNode(this);

        public void InterpolatePosition()
        {
            Vector3 nextPos = GetNext().transform.position;
            Vector3 prevPos = GetPrevious().transform.position;
            transform.position = Vector3.Lerp(nextPos, prevPos, interpolatedValue);
        }

        public void AddNewHole()
        {
            List<Vector2> holeCorners = new();

            if (Settings.GlobalHoleType == HoleType.CENTERED_SQUARE)
            {
                float upper = 0.5f + Settings.GlobalHoleRadius;
                float lower = 0.5f - Settings.GlobalHoleRadius;

                holeCorners.Add(BoundaryHelper.GetHolePositionFromRatio(new Vector2(lower, lower), this));
                holeCorners.Add(BoundaryHelper.GetHolePositionFromRatio(new Vector2(lower, upper), this));
                holeCorners.Add(BoundaryHelper.GetHolePositionFromRatio(new Vector2(upper, upper), this));
                holeCorners.Add(BoundaryHelper.GetHolePositionFromRatio(new Vector2(upper, lower), this));
            }
            else if (Settings.GlobalHoleType == HoleType.CENTERED_CIRCLE)
            {
                Vector2 center = new(0.5f, 0.5f);

                for (int i = Settings.GlobalHoleVertices - 1; i >= 0; --i)
                {
                    float angle = (float)(2 * Mathf.PI * i / Settings.GlobalHoleVertices);
                    float x = center.x + Settings.GlobalHoleRadius * Mathf.Cos(angle);
                    float y = center.y + Settings.GlobalHoleRadius * Mathf.Sin(angle);

                    Vector2 circlePoint = new(x, y);
                    holeCorners.Add(BoundaryHelper.GetHolePositionFromRatio(circlePoint, this));
                }
            }
            else if (Settings.GlobalHoleType == HoleType.REGULAR_SQUARE)
            {
                BoundaryHelper.GetNodeBounds(this, out Vector3 bottomRight, out Vector3 bottomLeft, out Vector3 topRight, out Vector3 topLeft);
                Vector2 center = BoundaryHelper.GetHolePositionFromRatio(new Vector2(0.5f, 0.5f), this);

                Vector2 rightEdge = topRight - bottomRight;
                Vector2 leftEdge = topLeft - bottomLeft;
                Vector2 planeNormal = Vector2.Scale(rightEdge, leftEdge).normalized;

                Vector2 worldRight = Vector2.right;
                Vector2 squareRight = (worldRight - Vector2.Dot(worldRight, planeNormal) * planeNormal).normalized;

                Vector2 squareBottomLeft = center - squareRight * Settings.GlobalHoleRadius + Settings.GlobalHoleRadius * Vector2.down;
                Vector2 squareBottomRight = center + squareRight * Settings.GlobalHoleRadius + Settings.GlobalHoleRadius * Vector2.down;
                Vector2 squareTopLeft = center - squareRight * Settings.GlobalHoleRadius + Settings.GlobalHoleRadius * Vector2.up;
                Vector2 squareTopRight = center + squareRight * Settings.GlobalHoleRadius + Settings.GlobalHoleRadius * Vector2.up;

                holeCorners.Add(squareTopRight);
                holeCorners.Add(squareTopLeft);
                holeCorners.Add(squareBottomLeft);
                holeCorners.Add(squareBottomRight);
            }
            else if (Settings.GlobalHoleType == HoleType.REGULAR_CIRCLE)
            {
                Vector2 center = BoundaryHelper.GetHolePositionFromRatio(new Vector2(0.5f, 0.5f), this);

                for (int i = 0; i < Settings.GlobalHoleVertices; ++i)
                {
                    float angle = (float)(2 * Mathf.PI * i / Settings.GlobalHoleVertices);
                    float x = center.x + Settings.GlobalHoleRadius * Mathf.Cos(angle);
                    float y = center.y + Settings.GlobalHoleRadius * Mathf.Sin(angle);
                    holeCorners.Add(new Vector2(x, y));
                }
            }

            PlaceHole(holeCorners);
        }

        public void PlaceHole(List<Vector2> holeCorners)
        {
            holes.Add(new Hole2D(holeCorners));
            HoleCountChanged = true;
        }

        public Mesh GetMesh()
        {
            return GetMeshCol.sharedMesh;
        }
        public void Copy(Node Original)
        {
            PrevY = Original.PrevY;
            Height = Original.Height;
            Thickness = Original.Thickness;
            Active = Original.Active;
            RemoveSides = Original.RemoveSides;
            WallMaterial = Original.WallMaterial;
            HoleMaterial = Original.HoleMaterial;
            ClearHoles();
        }

        //Private Methods
        private void UpdateIncludedBoundaries(bool onlyCeiling = false)
        {
            foreach (var boundary in BoundaryHelper.GetIncludedBoundaries(GetBoundary))
            {
                if (boundary.UsingCeiling)
                    ToDoCoverUpdate.Add(boundary.GetCeiling);

                if (!onlyCeiling && boundary.UsingFloor)
                    ToDoCoverUpdate.Add(boundary.GetFloor);
            }
        }

        private void UpdateCollider()
        {
            if (!Active)
                return;

            if (Height == 0)
                Height = 0.01f;

            if (Thickness == 0)
                Thickness = 0.01f;

            GetMeshCol.sharedMesh = GetWallMesh(this, RemoveSides);
            meshCol.convex = false;
        }

        private void UpdateMesh()
        {
            if (!Active)
                return;

            GetMeshFilter.sharedMesh = GetMeshCol.sharedMesh;

            if (GetMeshRenderer.sharedMaterials.Length != Holes.Count + 1)
                UpdateMaterials();
        }

        private void UpdateNeighbours()
        {
            Reconfigure();
            if (next) next.UpdatePrevious();
            if (previous) previous.UpdateNext();
        }

        private void UpdatePrevious()
        {
            Transform nodeManager = GetBoundary.GetNodeManager;
            int previousIndex = transform.GetSiblingIndex() - 1;
            ValidateIndex(ref previousIndex);

            for (int i = 0; i < nodeManager.childCount; i++)
            {
                if (nodeManager.GetChild(previousIndex--).TryGetComponent(out Node node))
                {
                    previous = node;
                    break;
                }
                ValidateIndex(ref previousIndex);
            }

            void ValidateIndex(ref int index)
            {
                if (index < 0)
                    index = nodeManager.childCount - 1;
            }
        }

        private void UpdateNext()
        {
            Transform nodeManager = GetBoundary.GetNodeManager;
            int nextIndex = transform.GetSiblingIndex() + 1;
            ValidateIndex(ref nextIndex);

            for (int i = 0; i < nodeManager.childCount; i++)
            {
                if (nodeManager.GetChild(nextIndex++).TryGetComponent(out Node node))
                {
                    next = node;
                    break;
                }
                ValidateIndex(ref nextIndex);
            }

            void ValidateIndex(ref int index)
            {
                if (index > nodeManager.childCount - 1)
                    index = 0;
            }
        }
        private void ClearHoles()
        {
            if(holes.Count > 0)
            {
                _holeCountChanged = true;
                holes.Clear();
            }
        }
    }
}
