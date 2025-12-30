//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Holds all the helper methods to do with boundary and mesh genertion, generation algorithms, managing interactables (handles), node merging, and prefab spawning
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using static SmallHedge.Boundaries.MathHelper;

namespace SmallHedge.Boundaries
{
    public static class BoundaryHelper
    {
        public static void Add<T>(this List<T> list, params T[] items)
        {
            list.AddRange(items);
        }
        public static bool QuadRayCast(Node node, out Vector3 pos, Vector2 mousePos)
        {
            Node next = node.GetNext();
            float nextHeight = next.Height;
            float thisHeight = node.Height;
#if UNITY_EDITOR
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePos);
#else
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
#endif
            Vector3 bottomRight = node.transform.position;
            Vector3 bottomLeft = next.transform.position;
            Vector3 topRight = bottomRight + thisHeight * Vector3.up;
            Vector3 topLeft = bottomLeft + nextHeight * Vector3.up;

            // Check intersections and get world positions
            if (RayQuadIntersection(ray, out pos))
                return true;

            // If no hit, calculate where the ray would intersect the quad's plane
            pos = GetRayPlaneIntersection(ray, bottomLeft, bottomRight, topRight);
            return false;

            bool RayQuadIntersection(Ray ray, out Vector3 hitPoint)
            {
                // Try intersection with first triangle (p0, p1, p2)
                if (RayTriangleIntersection(ray, bottomLeft, bottomRight, topRight, out hitPoint))
                    return true;
                // Try intersection with second triangle (p0, p2, p3)
                if (RayTriangleIntersection(ray, bottomLeft, topRight, topLeft, out hitPoint))
                    return true;
                hitPoint = Vector3.zero;
                return false;
            }

            Vector3 GetRayPlaneIntersection(Ray ray, Vector3 p1, Vector3 p2, Vector3 p3)
            {
                // Calculate plane normal from three points
                Vector3 edge1 = p2 - p1;
                Vector3 edge2 = p3 - p1;
                Vector3 planeNormal = Vector3.Cross(edge1, edge2).normalized;

                // Calculate plane equation: dot(normal, point - planePoint) = 0
                float denominator = Vector3.Dot(planeNormal, ray.direction);

                // If ray is parallel to plane, return ray origin (fallback)
                if (Mathf.Abs(denominator) < 0.0000001f)
                {
                    return ray.origin;
                }

                // Calculate intersection distance
                float t = Vector3.Dot(planeNormal, p1 - ray.origin) / denominator;

                // Return intersection point
                return ray.origin + ray.direction * t;
            }

            static bool RayTriangleIntersection(Ray ray, Vector3 v0, Vector3 v1, Vector3 v2, out Vector3 hitPoint)
            {
                hitPoint = Vector3.zero;
                const float EPSILON = 0.0000001f;
                Vector3 edge1 = v1 - v0;
                Vector3 edge2 = v2 - v0;
                Vector3 h = Vector3.Cross(ray.direction, edge2);
                float a = Vector3.Dot(edge1, h);
                if (a > -EPSILON && a < EPSILON)
                    return false; // Ray is parallel to triangle
                float f = 1.0f / a;
                Vector3 s = ray.origin - v0;
                float u = f * Vector3.Dot(s, h);
                if (u < 0.0f || u > 1.0f)
                    return false;
                Vector3 q = Vector3.Cross(s, edge1);
                float v = f * Vector3.Dot(ray.direction, q);
                if (v < 0.0f || u + v > 1.0f)
                    return false;
                float t = f * Vector3.Dot(edge2, q);
                if (t > EPSILON) // Ray intersection
                {
                    hitPoint = ray.origin + ray.direction * t;
                    return true;
                }
                return false; // Line intersection but not ray intersection
            }
        }
        public static void GetNodeBounds(Node node, out Vector3 bottomRight, out Vector3 bottomLeft, out Vector3 topRight, out Vector3 topLeft)
        {
            Node next = node.GetNext();
            float nextHeight = next.Height;
            float thisHeight = node.Height;

            bottomRight = node.transform.position;
            bottomLeft = next.transform.position;
            topRight = bottomRight + thisHeight * Vector3.up;
            topLeft = bottomLeft + nextHeight * Vector3.up;
        }
        public static Vector2 GetHoleRatio(Vector3 point, Node node)
        {
            Node next = node.GetNext();
            float nextHeight = next.Height;
            float thisHeight = node.Height;
            Vector3 bottomRight = node.transform.position;
            Vector3 bottomLeft = next.transform.position;
            Vector3 topRight = bottomRight + thisHeight * Vector3.up;
            Vector3 topLeft = bottomLeft + nextHeight * Vector3.up;

            float tolerance = 0.0001f;
            int maxIterations = 20;
            Vector2 upperBound = Vector2.one;
            Vector2 lowerBound = Vector2.zero;
            Vector2 ratio = new(0.5f, 0.5f);

            float bestDistance = float.MaxValue;
            Vector2 bestRatio = ratio;

            for (int i = 0; i < maxIterations; ++i)
            {
                ratio.x = 0.5f * (upperBound.x + lowerBound.x);
                ratio.y = 0.5f * (upperBound.y + lowerBound.y);

                Vector3 intersection = GetHolePositionFromRatio(ratio, bottomLeft, bottomRight, topRight, topLeft);
                
                Vector3 bottomLeftCorner = GetHolePositionFromRatio(lowerBound, bottomLeft, bottomRight, topRight, topLeft);
                Vector3 bottomRightCorner = GetHolePositionFromRatio(new Vector2(upperBound.x, lowerBound.y), bottomLeft, bottomRight, topRight, topLeft);
                Vector3 topRightCorner = GetHolePositionFromRatio(upperBound, bottomLeft, bottomRight, topRight, topLeft);
                Vector3 topLeftCorner = GetHolePositionFromRatio(new Vector2(lowerBound.x, upperBound.y), bottomLeft, bottomRight, topRight, topLeft);

                Vector3 bottomMidpoint = Vector3.Lerp(bottomLeft, bottomRight, ratio.x);
                Vector3 topMidpoint = Vector3.Lerp(topLeft, topRight, ratio.x);
                Vector3 leftMidpoint = Vector3.Lerp(bottomLeft, topLeft, ratio.y);
                Vector3 rightMidpoint = Vector3.Lerp(bottomRight, topRight, ratio.y);

                bool bottomLeftClosest = IsPointInsidePolygon(point, new Vector3[] { bottomLeftCorner, leftMidpoint, intersection, bottomMidpoint}, false);
                bool bottomRightClosest = IsPointInsidePolygon(point, new Vector3[] { bottomMidpoint, intersection, rightMidpoint, bottomRightCorner }, false);
                bool topRightClosest = IsPointInsidePolygon(point, new Vector3[] { intersection, topMidpoint, topRightCorner, rightMidpoint }, false);
                bool topLeftClosest = IsPointInsidePolygon(point, new Vector3[] { leftMidpoint, topLeftCorner, topMidpoint, intersection }, false);

                float distance = Vector3.Distance(point, intersection);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestRatio = ratio;
                }

                if (distance < tolerance)
                    return ratio;

                float boundDifference = 0.5f * (upperBound.x - lowerBound.x);

                if (bottomLeftClosest || bottomRightClosest)
                    upperBound.y -= boundDifference;
                if (topLeftClosest || topRightClosest)
                    lowerBound.y += boundDifference;
                if (bottomLeftClosest || topLeftClosest)
                    upperBound.x -= boundDifference;
                if (bottomRightClosest || topRightClosest)
                    lowerBound.x += boundDifference;
            }

            return bestRatio;
        }
        public static Vector2 GetHolePositionFromRatio(Vector2 ratio, Vector3 bottomLeft, Vector3 bottomRight, Vector3 topRight, Vector3 topLeft)
        {
            Vector3 p1 = Vector3.Lerp(bottomLeft, bottomRight, ratio.x);
            Vector3 p2 = Vector3.Lerp(topLeft, topRight, ratio.x);
            Vector3 p3 = Vector3.Lerp(bottomLeft, topLeft, ratio.y);
            Vector3 p4 = Vector3.Lerp(bottomRight, topRight, ratio.y);

            Vector3 lineIntersection = GetLineIntersection(p1, p2, p3, p4);
            return GetHolePositionFromWorldPosition(lineIntersection, bottomRight);
        }
        public static Vector3 GetHolePositionFromRatio(Vector2 ratio, Node node)
        {
            GetNodeBounds(node, out Vector3 bottomRight, out Vector3 bottomLeft, out Vector3 topRight, out Vector3 topLeft);

            Vector3 p1 = Vector3.Lerp(bottomLeft, bottomRight, ratio.x);
            Vector3 p2 = Vector3.Lerp(topLeft, topRight, ratio.x);
            Vector3 p3 = Vector3.Lerp(bottomLeft, topLeft, ratio.y);
            Vector3 p4 = Vector3.Lerp(bottomRight, topRight, ratio.y);

            Vector3 lineIntersection = GetLineIntersection(p1, p2, p3, p4);
            return GetHolePositionFromWorldPosition(lineIntersection, bottomRight);
        }
        public static Vector2 GetHolePositionFromWorldPosition(Vector3 position, Vector3 positionThis)
        {
            return new Vector2(Vector2.Distance(ConvertToVector2(position), ConvertToVector2(positionThis)), position.y - positionThis.y);
        }
        public static Vector3 GetWorldPositionFromHolePosition(Vector2 holePosition, Vector3 positionThis, Vector3 positionNext)
        {
            Vector2 widthVectorNormalisedXY = (ConvertToVector2(positionNext) - ConvertToVector2(positionThis)).normalized;
            Vector2 xz = holePosition.x * widthVectorNormalisedXY;
            return new Vector3(xz.x, holePosition.y, xz.y);
        }
        public static void ExtrudeNode(Node node, int direction)
        {
            Boundary boundary = node.GetBoundary;
            Transform transform = node.transform;
            Vector3 positionThis = transform.position;
            Vector3 positionNext = node.GetNext().transform.position;
            transform.rotation = ValidateRotation(positionThis, positionNext);
            float distance = Vector2.Distance(ConvertToVector2(positionThis), ConvertToVector2(positionNext));
            Vector3 positionDelta = distance * direction * transform.right;

            CreateNode(node.GetNext().Height, positionNext + positionDelta);
#if UNITY_EDITOR
            Selection.activeGameObject = CreateNode(node.Height, positionThis + positionDelta);
#else
            CreateNode(node.Height, positionThis + positionDelta);
#endif

            transform.rotation = Quaternion.identity;
            node.ResetReferences();

            GameObject CreateNode(float height, Vector3 position)
            {
                GameObject nodeObj = new();
                nodeObj.transform.parent = boundary.GetNodeManager;
                nodeObj.transform.SetSiblingIndex(transform.GetSiblingIndex() + 1);
                nodeObj.transform.position = position;
                Node newNode = nodeObj.AddComponent<Node>();
                newNode.Height = height;
                newNode.Thickness = boundary.Thickness;
                newNode.DisallowSplit();

                return nodeObj;
            }
        }
        public static void MergeSelectedNodes(Node a, Node b)
        {
            Boundary boundaryA = a.GetBoundary;

            if(a.ParentCheck(b.GetBoundary))
            {
                Node current = b.GetNext();
                Node end = a.GetNext();

                List<Vector3> polygon = new();

                for (int i = 0; current != end; ++i)
                {
                    polygon.Add(current.transform.position);
                    current = current.GetNext();
                }

                bool inside = true;
                if (!IsPointInsidePolygon(b.transform.position, polygon.ToArray(), true))
                {
                    (a, b) = (b, a);

                    current = b.GetNext();
                    end = a.GetNext();

                    polygon.Clear();

                    for (int i = 0; current != end; ++i)
                    {
                        polygon.Add(current.transform.position);
                        current = current.GetNext();
                    }

                    inside = IsPointInsidePolygon(b.transform.position, polygon.ToArray(), true);
                }

                Boundary boundaryB = new GameObject("Boundary Hole").AddComponent<Boundary>();
                Transform nodeManagerA = boundaryA.GetNodeManager;
                Transform nodeManagerB = boundaryB.GetNodeManager;

                int siblingIndex = a.GetNext().transform.GetSiblingIndex();
                Transform currentTransform = nodeManagerA.GetChild(siblingIndex);
                Transform endTransform = b.GetNext().transform;

                while (currentTransform != endTransform)
                {
                    currentTransform.parent = nodeManagerB;
                    currentTransform.SetAsLastSibling();

                    if (siblingIndex >= nodeManagerA.childCount)
                        siblingIndex = 0;

                    currentTransform = nodeManagerA.GetChild(siblingIndex);
                }

                boundaryB.Copy(boundaryA);

                boundaryA.RenameNodes();
                boundaryA.ResetNodeReferences();
                boundaryB.RenameNodes();
                boundaryB.ResetNodeReferences();

                if (inside)
                {
                    boundaryB.UsingFloor = false;
                    boundaryB.UsingCeiling = false;

                    IncludedBoundariesData includedBoundariesData = new()
                    {
                        Boundary = boundaryB,
                        HoleMaterial = boundaryB.WallMat
                    };
                    boundaryA.IncludedBoundaries.Add(includedBoundariesData);
                }
                else
                {
                    if (boundaryB.UsingFloor)
                        MeshHelper.ToDoCoverUpdate.Add(boundaryB.GetFloor);
                    if (boundaryB.UsingCeiling)
                        MeshHelper.ToDoCoverUpdate.Add(boundaryB.GetCeiling);
                }

                MeshHelper.ToDoMeshUpdate.Add(a);
                MeshHelper.ToDoMeshUpdate.Add(b);

                if (boundaryA.UsingFloor)
                    MeshHelper.ToDoCoverUpdate.Add(boundaryA.GetFloor);
                if (boundaryA.UsingCeiling)
                    MeshHelper.ToDoCoverUpdate.Add(boundaryA.GetCeiling);
            }
            else
            {
                Boundary boundaryB = b.GetBoundary;

                int current = b.GetNext().transform.GetSiblingIndex();
                int siblingIndex = a.transform.GetSiblingIndex() + 1;
                Transform nodeManagerA = boundaryA.GetNodeManager;
                Transform nodeManagerB = boundaryB.GetNodeManager;

                while (nodeManagerB.childCount > 0)
                {
                    Transform t = nodeManagerB.GetChild(current);
                    t.parent = nodeManagerA;
                    t.SetSiblingIndex(siblingIndex++);

                    if (current >= nodeManagerB.childCount)
                        current = 0;
                }

                boundaryA.UsingFloor = boundaryA.UsingFloor || boundaryB.UsingFloor;
                boundaryA.UsingCeiling = boundaryA.UsingCeiling || boundaryB.UsingCeiling;
                boundaryA.UsingCorners = boundaryA.UsingCorners || boundaryB.UsingCorners;
                boundaryA.RenameNodes();
                boundaryA.ResetNodeReferences();
                
                for (int i = 0; i < boundaryA.IncludedBoundaries.Count; ++i)
                    if (boundaryA.IncludedBoundaries[i].Boundary == boundaryB)
                        boundaryA.IncludedBoundaries.RemoveAt(i--);
                
                a.UpdateWall();
                b.UpdateWall();

                if (boundaryA.UsingFloor)
                    MeshHelper.ToDoCoverUpdate.Add(boundaryA.GetFloor);
                if (boundaryA.UsingCeiling)
                    MeshHelper.ToDoCoverUpdate.Add(boundaryA.GetCeiling);

                GameObject.DestroyImmediate(boundaryB.gameObject);
            }

#if UNITY_EDITOR
            Selection.activeGameObject = null;
#endif
        }
        public static void Invert(Boundary boundary)
        {
            Transform nodeManager = boundary.GetNodeManager;

            for (int i = 0; i < nodeManager.childCount; ++i)
                nodeManager.GetChild(i).SetSiblingIndex(0);

            boundary.RenameNodes();
            boundary.ResetNodeReferences();

            List<Node> nodes = boundary.Nodes;
            float temp = nodes[0].Thickness;

            for (int i = 0; i < nodes.Count - 1; ++i)
                nodes[i].Thickness = -nodes[i + 1].Thickness;
            nodes[^1].Thickness = -temp;

            boundary.UpdateWalls();
            boundary.UpdateCovers();
        }
        public static void ClampDown(Node node)
        {
            Vector3 origin = node.transform.position + new Vector3(0, 0.001f, 0);
            Vector3 direction = Vector3.down;

            if (SendRaycast(origin, direction, out RaycastHit hit))
                node.transform.position = hit.point;
        }
        public static void SnapNode(Node node)
        {
            node.transform.position = SnapVector3(node.transform.position, Settings.GridSize, Settings.GridOffset);
        }
        public static void DestroyAllOfType<T>(Boundary boundary, Transform parent) where T : Component
        {
            List<GameObject> toDelete = new();

            foreach (var item in parent.GetComponentsInChildren<T>())
                toDelete.Add(item.gameObject);

            boundary.SetKilling(true);
            for (int i = 0; i < toDelete.Count; ++i)
            {
                GameObject deleting = toDelete[i];

                while (deleting.transform.childCount > 0)
                    deleting.transform.GetChild(0).parent = deleting.transform.parent;

                GameObject.DestroyImmediate(deleting);
            }
            boundary.SetKilling(false);
        }
        public static List<Boundary> GetIncludedBoundaries(Boundary boundaryThis)
        {
            List<Boundary> includedBoundaries = new();

            foreach (var boundary in GlobalSceneViewHandler.GetBoundaries())
                foreach (var includedBoundary in boundary.IncludedBoundaries)
                    if (includedBoundary.Boundary == boundaryThis)
                        includedBoundaries.Add(boundary);

            return includedBoundaries;
        }
    }
}