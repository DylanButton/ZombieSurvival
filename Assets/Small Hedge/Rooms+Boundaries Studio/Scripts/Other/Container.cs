//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Holds all data used by boundaries
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    //What tab is currently selected?
    public enum BoundaryMenu
    {
        GENERAL,
        ROOMS,
        PREFABS,
    }
    //What happens when shift and scroll are activated?
    public enum ShiftScroll
    {
        HEIGHT,
        THICKNESS,
    }
    //The spawn of prefabs when generating a preview
    public enum Spawn
    {
        BOTTOM,
        TOP
    }
    //A node with a position and height
    public struct NodePositionData
    {
        public Vector3 Position;
        public float Height;

        public NodePositionData(Vector3 position, float height)
        {
            Position = position;
            Height = height;
        }
    }
    [Serializable]
    public struct IncludedBoundariesData
    {
        public Boundary Boundary;
        public int InstanceID;
        public Material HoleMaterial;
        public bool SkipFloor;
        public bool FillFloor;
        public bool SkipCeiling;
        public bool FillCeiling;
    }
    //Should a prefab rotate and in what way?
    public enum PrefabRotation
    {
        NONE,
        RANDOM,
        PERPENDICULAR
    }
    //Should a prefab scale and in what way?
    public enum PrefabScale
    {
        NONE,
        UNIFORM,
        NONUNIFORM,
    }
    //Settings for a particular prefab
    [Serializable]
    public struct PrefabInstance
    {
        public GameObject Obj;
        public PrefabRotation RotationType;
        public PrefabScale ScaleType;

        public float HeightOffset;
        public float minDistance;

        public float MinRotation;
        public float MaxRotation;

        public Vector3 MinScale;
        public Vector3 MaxScale;
        public float Volume;
        public bool ConsistantVolume;

        public bool DoLock;
        public bool UnlockObj;
        public bool UnlockRotation;
        public bool UnlockScale;
        public bool UnlockHeightOffset;
        public bool UnlockMinDistance;
    }
    //Data to spawn prefabs later on
    public struct PrefabData
    {
        public Vector3 position;
        public float rotation;
        public int id;
    }
    [Serializable]
    public class Hole2D
    {
        [SerializeField] private List<Vector2> points;
        [SerializeField] private Vector2 offset;
        [SerializeField] private Material material;

        public IReadOnlyList<Vector2> Points => points;
        public Vector2 Offset => offset;
        public Material Material => material;

        public Hole2D(List<Vector2> points)
        {
            this.points = new List<Vector2>(points);
        }

        public void SetOffset(Vector2 newOffset)
        {
            offset = newOffset;
        }

        public void SetMaterial(Material newMaterial)
        {
            material = newMaterial;
        }
        public void AddPoint(int index, Vector2 point)
        {
            points.Insert(index, point);
        }

        public void RemovePoint(int index)
        {
            if (index >= 0 && index < points.Count)
                points.RemoveAt(index);
        }

        public void SetPoint(int index, Vector2 point)
        {
            if (index >= 0 && index < points.Count)
                points[index] = point;
        }
    }
    public struct HoleData
    {
        public int index;
        public int hole;
        public float distance;
    }
    public enum HoleType
    {
        CENTERED_SQUARE,
        CENTERED_CIRCLE,
        REGULAR_SQUARE,
        REGULAR_CIRCLE,
    }

    [Serializable]
    public static class Generate
    {
        public static Boundary TargetBoundary = null;
        public static bool UseMeshBounds = true;
        public static float Offset = 0;
        public static List<NodePositionData> GenerationPositions = new();
    }

    public interface IgnoreRaycast { }
}