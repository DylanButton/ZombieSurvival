#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
namespace SmallHedge.Boundaries
{
    public class Settings : ScriptableObject
    {
        private static Settings _instance;
        public static Settings Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_EDITOR
                    // In editor, try to load from Resources or create new
                    _instance = Resources.Load<Settings>("BoundarySettings");
                    if (_instance == null)
                    {
                        _instance = CreateInstance<Settings>();

                        // Create Resources folder if it doesn't exist
                        string resourcesPath = "Assets/Resources";
                        if (!UnityEditor.AssetDatabase.IsValidFolder(resourcesPath))
                            UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");

                        UnityEditor.AssetDatabase.CreateAsset(_instance, "Assets/Resources/BoundarySettings.asset");
                        UnityEditor.AssetDatabase.SaveAssets();
                    }
#else
                    // In builds, must load from Resources
                    _instance = Resources.Load<Settings>("BoundarySettings");
                    if (_instance == null)
                    {
                        Debug.LogError("Settings asset not found in Resources folder!");
                        _instance = CreateInstance<Settings>();
                    }
#endif
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
#if UNITY_EDITOR
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(this));
                Debug.LogWarning("Multiple Settings instances detected. Deleting duplicate.");
#else
        DestroyImmediate(this);
#endif
            }
            else
                _instance = this;
        }

        [Header("Display Settings")]
        public bool runtime = false;
        public bool occlude = true;
        public bool edges = true;
        [Header("Grid Settings")]
        public float gridSize = 1f;
        public Vector2 gridOffset = new Vector2(0f, 0f);
        public LayerMask layer = -1;
        [Header("Controls")]
        public ShiftScroll scroll = ShiftScroll.HEIGHT;
        [Header("Colors")]
        public Color wallColour = new Color(1, 1, 0, 0.5f);
        public Color nodeColour = new Color(1, 1, 0, 0.5f);
        public Color selectedColour = new Color(1, 0, 0, 0.5f);
        public Color previewColour = new Color(0, 0, 1, 0.5f);
        [Header("Node Settings")]
        public bool split = false;
        public bool snap = false;
        public float nodeSize = 0.2f;
        [Header("Hole Defaults")]
        public int globalHoleVertices = 4;
        public float globalHoleRadius = 1f;
        public HoleType globalHoleType = 0;

        public static bool Occlude
        {
            get => Instance.occlude;
            set => Instance.occlude = value;
        }

        public static bool Runtime
        {
            get => Instance.runtime;
            set => Instance.runtime = value;
        }

        public static bool Split
        {
            get => Instance.split;
            set => Instance.split = value;
        }

        public static bool Snap
        {
            get => Instance.snap;
            set => Instance.snap = value;
        }

        public static bool Edges
        {
            get => Instance.edges;
            set => Instance.edges = value;
        }

        public static float GridSize
        {
            get => Instance.gridSize;
            set => Instance.gridSize = value;
        }

        public static Vector2 GridOffset
        {
            get => Instance.gridOffset;
            set => Instance.gridOffset = value;
        }

        public static LayerMask Layer
        {
            get => Instance.layer;
            set => Instance.layer = value;
        }

        public static ShiftScroll Scroll
        {
            get => Instance.scroll;
            set => Instance.scroll = value;
        }

        public static Color WallColour
        {
            get => Instance.wallColour;
            set => Instance.wallColour = value;
        }

        public static Color NodeColour
        {
            get => Instance.nodeColour;
            set => Instance.nodeColour = value;
        }

        public static Color SelectedColour
        {
            get => Instance.selectedColour;
            set => Instance.selectedColour = value;
        }

        public static Color PreviewColour
        {
            get => Instance.previewColour;
            set => Instance.previewColour = value;
        }

        public static float NodeSize
        {
            get => Instance.nodeSize;
            set => Instance.nodeSize = value;
        }

        public static int GlobalHoleVertices
        {
            get => Instance.globalHoleVertices;
            set => Instance.globalHoleVertices = value;
        }

        public static float GlobalHoleRadius
        {
            get => Instance.globalHoleRadius;
            set => Instance.globalHoleRadius = value;
        }

        public static HoleType GlobalHoleType
        {
            get => Instance.globalHoleType;
            set => Instance.globalHoleType = value;
        }
    }
}