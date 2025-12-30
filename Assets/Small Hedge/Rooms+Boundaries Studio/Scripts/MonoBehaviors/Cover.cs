//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Manages floor and ceiling components including mesh generation and materials
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using static SmallHedge.Boundaries.MeshHelper;

namespace SmallHedge.Boundaries
{
    [ExecuteInEditMode, AddComponentMenu("/")]
    public class Cover : MonoBehaviour, IgnoreRaycast
    {
        // Public Fields
        public List<Vector2> HolePositionChanges = new();
        public bool[] ShowHoleDropdown = new bool[0];
        public bool DisableHandles = false;

        // Private Fields
        [SerializeField, FormerlySerializedAs("Thickness")] private float thickness = 0;
        [SerializeField] private float uvCorrection = 0;
        [SerializeField] private bool active = true;
        [SerializeField] private bool ceiling = false;
        [SerializeField, FormerlySerializedAs("FlatBase")] private bool flatBase = false;
        [SerializeField] private Material mainMaterial = null;
        [SerializeField] private Material holeMaterial = null;
        [SerializeField] private List<int> _holeSizesCache = null;

        private Boundary boundary;
        private MeshCollider meshCol;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh _meshPlaneCache = null;
        private Mesh _meshPlaneCacheNoHoles = null;
        private int _holeVerts = 4;
        private bool _thicknessChanged = false;
        private bool flatBaseChanged = false;
        private bool _holeCountChanged = false;
        private bool _holeFillChanges = false;
        private bool _holePerimeterChanges = false;

        // Change State Properties
        public bool ThicknessChanged
        {
            get => _thicknessChanged;
            private set
            {
                _thicknessChanged = value;

                if (value)
                {
                    ToDoCoverUpdate.Add(this);

                    if (Ceiling && GetBoundary.WallsToTop || !Ceiling && boundary.WallsToBottom)
                    {
                        foreach (var node in boundary.Nodes)
                            ToDoMeshUpdate.Add(node);
                    }
                }
            }
        }

        public bool FlatBaseChanged
        {
            get => flatBaseChanged;
            private set
            {
                flatBaseChanged = value;

                if (value)
                {
                    ToDoCoverUpdate.Add(this);

                    if (Ceiling && GetBoundary.WallsToTop || !Ceiling && boundary.WallsToBottom)
                    {
                        foreach (var node in boundary.Nodes)
                            ToDoMeshUpdate.Add(node);
                    }
                }
            }
        }

        public bool HoleCountChanged
        {
            get => _holeCountChanged;
            private set
            {
                _holeCountChanged = value;

                if (value)
                {
                    ToDoCoverUpdate.Add(this);
                    _meshPlaneCache = null;
                }
            }
        }

        public bool HoleFillChanges
        {
            get => _holeFillChanges;
            private set
            {
                _holeFillChanges = value;

                if (value)
                {
                    ToDoCoverUpdate.Add(this);
                    _meshPlaneCache = null;
                }
            }
        }

        public bool HolePerimeterChanges
        {
            get => _holePerimeterChanges;
            private set
            {
                _holePerimeterChanges = value;

                if (value)
                {
                    ToDoCoverUpdate.Add(this);
                    _meshPlaneCache = null;
                }
            }
        }

        // Data Properties
        public float Thickness
        {
            get => thickness;
            set
            {
                if (value == 0)
                    value = 0.01f;

                if (value == thickness)
                    return;

                thickness = value;
                ThicknessChanged = true;
            }
        }

        public float UVCorrection
        {
            get => uvCorrection;
            set
            {
                if (value == uvCorrection)
                    return;

                uvCorrection = value;
                ToDoCoverUpdate.Add(this);
            }
        }

        public bool Active
        {
            get => active;
            set
            {
                if (value == active)
                    return;

                active = value;
                UpdateActive();
            }
        }

        public bool Ceiling
        {
            get => ceiling;
            set => ceiling = value;
        }

        public bool FlatBase
        {
            get => flatBase;
            set
            {
                if (value == flatBase)
                    return;

                flatBase = value;
                FlatBaseChanged = true;
            }
        }

        public Material MainMaterial
        {
            get
            {
                if (mainMaterial && DefaultMaterial && mainMaterial.shader != DefaultMaterial.shader)
                    return mainMaterial;

                mainMaterial = Ceiling ? GetBoundary.CeilingMat : GetBoundary.FloorMat;
                return mainMaterial;
            }
            set
            {
                if (value == mainMaterial)
                    return;

                mainMaterial = value;
                UpdateMaterials();
            }
        }

        public Material HoleMaterial
        {
            get
            {
                if (holeMaterial && DefaultMaterial && holeMaterial.shader != DefaultMaterial.shader)
                    return holeMaterial;

                holeMaterial = MainMaterial;
                return holeMaterial;
            }
            set
            {
                if (value == holeMaterial)
                    return;

                holeMaterial = value;
                UpdateMaterials();
            }
        }

        public int HoleVerts
        {
            get => _holeVerts;
            set => _holeVerts = Mathf.Max(value, 3);
        }

        public IReadOnlyList<int> HoleSizesCache
        {
            get
            {
                _holeSizesCache ??= new List<int>();
                return _holeSizesCache;
            }
            set => _holeSizesCache = value.ToList();
        }

        // Reference Properties
        public Boundary GetBoundary
        {
            get
            {
                if (boundary != null)
                    return boundary;

                if (transform.parent)
                    transform.parent.TryGetComponent(out boundary);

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
                return meshCol;
            }
        }
        public int NumMaterials
            {
                get
                {
                    if (!GetBoundary.UsingRooms)
                        return 0;
                    return GetMeshRenderer.sharedMaterials.Length;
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
                return meshFilter;
            }
        }

        public Mesh MeshPlaneCache
        {
            get
            {
                if (_meshPlaneCache == null)
                    _meshPlaneCache = GetPlaneMesh(this, true);

                return _meshPlaneCache;
            }
        }

        public Mesh MeshPlaneCacheNoHoles
        {
            get
            {
                if (_meshPlaneCacheNoHoles == null)
                    _meshPlaneCacheNoHoles = GetPlaneMesh(this, false);

                return _meshPlaneCacheNoHoles;
            }
        }

        // Unity Lifecycle Methods
        private void OnEnable()
        {
            ResetMeshCache();
        }

        // Public Methods
        public Mesh GetMesh()
        {
            if (!Active)
                return null;

            return GetMeshCol.sharedMesh;
        }

        public void UpdateCover()
        {
            if (!Active)
                return;

            transform.localPosition = Vector3.zero;

            if (Thickness == 0)
                Thickness = 0.01f;

            GetMeshCol.sharedMesh = GetCoverCollider(this);

            if (GetBoundary.UsingRooms)
                UpdateMesh();
        }

        public void ResetChangeStates()
        {
            ThicknessChanged = false;
            HoleCountChanged = false;
            HoleFillChanges = false;
            HolePerimeterChanges = false;
            HolePositionChanges.Clear();
        }

        public void ResetMeshCache()
        {
            _meshPlaneCache = null;
            _meshPlaneCacheNoHoles = null;
        }

        public void UpdateMaterials(bool overrideMaterials = false)
        {
            if (!Active)
                return;

            _ = GetMeshRenderer;

            if (overrideMaterials)
            {
                mainMaterial = null;
                holeMaterial = null;
            }

            List<Material> materials = new()
            {
                MainMaterial
            };

            IReadOnlyList<IncludedBoundariesData> includedBoundaries = GetBoundary.IncludedBoundaries;

            for (int i = 0; i < includedBoundaries.Count; ++i)
            {
                if(overrideMaterials)
                {
                    IncludedBoundariesData newData = includedBoundaries[i];
                    newData.HoleMaterial = null;
                    boundary.SetBoundary(newData, i);
                }

                if (Ceiling && !includedBoundaries[i].SkipCeiling || !Ceiling && !includedBoundaries[i].SkipFloor)
                    materials.Add(includedBoundaries[i].HoleMaterial);
            }

            meshRenderer.sharedMaterials = materials.ToArray();
        }

        public void UpdateMaterialScale()
        {
            if (!Active)
                return;

            Vector2 scale;
            if (Ceiling)
                scale = GetBoundary.CeilingScale;
            else
                scale = GetBoundary.FloorScale;

            foreach (var material in GetMeshRenderer.sharedMaterials)
            {
                if (material && material.HasProperty(_MAINTEXPROPERTY))
                    material.mainTextureScale = scale;
            }
        }

        public void UpdateUsingRooms()
        {
            if (!Active)
                return;

            if (!GetBoundary.UsingRooms)
            {
                if (TryGetComponent(out MeshFilter f))
                    DestroyImmediate(f);

                if (TryGetComponent(out MeshRenderer r))
                    DestroyImmediate(r);
            }
            else
            {
                UpdateMesh();
                UpdateMaterials();
                UpdateMaterialScale();
            }
        }

        public void UpdateActive()
        {
            if (Active)
            {
                UpdateUsingRooms();
                ToDoCoverUpdate.Add(this);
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
        public void Copy(Cover Original)
        {
            Thickness = Original.Thickness;
            UVCorrection = Original.uvCorrection;
            Active = Original.active;
            Ceiling = Original.Ceiling;
            FlatBase = Original.FlatBase;
            MainMaterial = Original.MainMaterial;
            HoleMaterial = Original.HoleMaterial;
        }

        // Private Methods
        private void UpdateMesh()
        {
            if (!Active)
                return;

            GetMeshFilter.sharedMesh = GetMeshCol.sharedMesh;
        }
    }
}