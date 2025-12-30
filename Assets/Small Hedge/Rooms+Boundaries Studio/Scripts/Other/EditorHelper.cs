//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Contains helper methods for editor scripts
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static SmallHedge.Boundaries.InputHelper;
using static SmallHedge.Boundaries.MathHelper;
using System.Linq;

#if UNITY_EDITOR
using UnityEditor;
using static UnityEditor.Handles;
using static UnityEditor.HandleUtility;
#endif

namespace SmallHedge.Boundaries
{
    public static class EditorHelper
    {
        public static float LineTranslation(Vector2 src, Vector3 srcPosition, Vector3 contraintDir)
        {
#if UNITY_EDITOR
            return CalcLineTranslation(src, Event.current.mousePosition, srcPosition, contraintDir);
#else
            return 0;
#endif
        }
        public static void RepaintAll()
        {
#if UNITY_EDITOR
            SceneView.RepaintAll();
#endif
        }
        public static LinkedList<Node> GetSelectedNodes(Boundary parent)
        {
            LinkedList<Node> selectedNodes = new();
#if UNITY_EDITOR
            foreach (GameObject item in Selection.gameObjects)
            {
                item.TryGetComponent(out Node node);
                if (node && (!parent || node.ParentCheck(parent)))
                    selectedNodes.AddFirst(node);
            }
#endif
            return selectedNodes;
        }
        public static void DisplayWall(Node node)
        {
#if UNITY_EDITOR
            Boundary boundary = node.GetBoundary;
            bool usingRooms = boundary.UsingRooms;
            Color defaultColour = node.Selected ? Settings.SelectedColour : Settings.WallColour;
            color = defaultColour;

            if (usingRooms && (!node.Selected || !Settings.Edges))
                return;

            Node next = node.GetNext();
            Vector3 currentPosition = node.transform.position;
            Vector3 nextPosition = next.transform.position;

            node.transform.rotation = ValidateRotation(currentPosition, nextPosition);

            Mesh mesh = node.GetMesh();

            if (usingRooms)
            {
                if (Settings.Edges && !node.DisableHandles && mesh && mesh.triangles.Length > 0)
                    DrawTriangles(false);
                return;
            }

            DrawTriangles(true);

            node.transform.rotation = Quaternion.identity;

            void DrawTriangles(bool drawPolygon)
            {
                if(!mesh)
                    return;

                bool printTriangles = node.Selected && Settings.Edges && !node.DisableHandles;
                for (int i = 0; i < mesh.triangles.Length - 2;)
                {
                    Vector3[] verts = new Vector3[3];
                    verts[0] = mesh.vertices[mesh.triangles[i++]] + currentPosition;
                    verts[1] = mesh.vertices[mesh.triangles[i++]] + currentPosition;
                    verts[2] = mesh.vertices[mesh.triangles[i++]] + currentPosition;

                    if (printTriangles)
                    {
                        color = Settings.WallColour;
                        DrawLine(verts[0], verts[1]);
                        DrawLine(verts[1], verts[2]);
                        DrawLine(verts[2], verts[0]);
                        color = defaultColour;
                    }

                    if (drawPolygon)
                        DrawAAConvexPolygon(verts);
                }
            }
#endif
        }
        public static void DisplayCover(Cover cover, bool onlyTriangles)
        {
#if UNITY_EDITOR
            bool selected = cover.gameObject == Selection.activeGameObject;

            if (onlyTriangles && (!Settings.Edges || !selected || cover.DisableHandles))
                return;

            Mesh mesh = cover.GetMesh();
            if (!mesh)
                return;

            color = Settings.WallColour;
            Vector3 height = new(0, 0.001f, 0);
            Vector3[] verts = new Vector3[3];

            Vector3[] meshVerts = mesh.vertices;
            int[] meshTriangles = mesh.triangles;
            bool printTriangles = !onlyTriangles || (Settings.Edges && selected && !cover.DisableHandles);

            for (int i = 0; i < mesh.triangles.Length;)
            {
                verts[0] = meshVerts[meshTriangles[i++]] + cover.transform.position;
                verts[1] = meshVerts[meshTriangles[i++]] + cover.transform.position;
                verts[2] = meshVerts[meshTriangles[i++]] + cover.transform.position;

                if(printTriangles)
                {
                    DrawLine(verts[0] + height, verts[1] + height);
                    DrawLine(verts[1] + height, verts[2] + height);
                    DrawLine(verts[2] + height, verts[0] + height);
                }

                if (!onlyTriangles)
                    DrawAAConvexPolygon(verts);
            }
#endif
        }
        public static void DisplayInteractables(Node node)
        {
#if UNITY_EDITOR
            Boundary boundary = node.GetBoundary;
            EventType type = Event.current.type;
            color = node.Selected ? Settings.SelectedColour : Settings.WallColour; ;

            DrawHorizontalArrows();
            DrawCursorSphere();
            DrawSpheres();
            DrawVerticalArrow();

            void DrawHorizontalArrows()
            {
                float thickness = node.Thickness;
                Node next = node.GetNext();
                Vector3 positionThis = node.transform.position;
                Vector3 positionNext = next.transform.position;
                Quaternion rotationThis = ValidateRotation(positionThis, positionNext);
                node.transform.rotation = rotationThis;
                Vector3 pos = positionThis - thickness * node.transform.right;
                int hash = GetHash(HashType.NODE_THICKNESS, 0, 0, boundary.BoundaryID, node.transform.GetSiblingIndex());

                if (type == EventType.Repaint || type == EventType.Layout)
                {
                    float size = UpdateSphereRadius(pos, Settings.NodeSize * 2, 2);
                    ArrowHandleCap(hash, pos, rotationThis * Quaternion.Euler(90 * Vector3.down), size, type);
                    pos += positionNext - positionThis;
                    size = UpdateSphereRadius(pos, Settings.NodeSize * 2, 2);
                    ArrowHandleCap(hash, pos, rotationThis * Quaternion.Euler(90 * Vector3.down), size, type);
                }
                else if (type == EventType.MouseDrag && Event.current.button == 0 && NearestHandle == hash)
                {
                    node.Thickness -= LineTranslation(EnterMousePosition, pos, node.transform.right);
                    EnterMousePosition = Event.current.mousePosition;
                    RepaintAll();
                }

                node.transform.rotation = Quaternion.identity;
            }

            void DrawVerticalArrow()
            {
                Vector3 pos;
                int hash = GetHash(HashType.NODE_HEIGHT, 0, 0, boundary.BoundaryID, node.transform.GetSiblingIndex());
                pos = node.transform.position + node.Height * Vector3.up;

                if (type == EventType.Repaint || type == EventType.Layout)
                    ArrowHandleCap(hash, pos, Quaternion.Euler(-90, 0, 0), UpdateSphereRadius(pos, Settings.NodeSize * 2, 2), type);
                else if (type == EventType.MouseDrag && Event.current.button == 0 && NearestHandle == hash)
                {
                    node.Height += LineTranslation(EnterMousePosition, pos, Vector3.up);
                    EnterMousePosition = Event.current.mousePosition;
                    RepaintAll();
                }
            }
            void DrawCursorSphere()
            {
                Event e = Event.current;

                if (!e.control || Selection.activeGameObject != node.gameObject)
                    return;

                Ray viewportRay = GUIPointToWorldRay(Event.current.mousePosition);
                Vector3 pos = FireRay(viewportRay);

                if (Settings.Snap)
                {
                    pos = SnapVector3(pos, Settings.GridSize, Settings.GridOffset);

                    if (viewportRay.direction.y > 0)
                        pos = FireRay(new Ray(pos, Vector3.up));
                    else
                        pos = FireRay(new Ray(pos, Vector3.down));
                }

                Vector3 FireRay(Ray ray)
                {
                    if (SendRaycast(ray.origin, ray.direction, out RaycastHit hit))
                        return hit.point;

                    float diff = node.transform.position.y - ray.origin.y;
                    float ratio = diff / ray.direction.y;
                    return ray.origin + ratio * ray.direction;
                }

                color = Settings.NodeColour;
                float size = GetHandleSize(pos);
                if (size > Settings.NodeSize) size = Settings.NodeSize;

                SphereHandleCap(0, pos, Quaternion.identity, UpdateSphereRadius(pos, Settings.NodeSize), type);
                if (NearestHandle == 0 && MouseReleased && EnterMousePosition == ExitMousePosition || Event.current.keyCode == KeyCode.Space && Event.current.type == EventType.KeyUp)
                {
                    GameObject nodeObj = new();
                    nodeObj.transform.parent = boundary.GetNodeManager.transform;
                    nodeObj.transform.position = pos;
                    nodeObj.transform.SetSiblingIndex(node.transform.GetSiblingIndex() + 1);
                    Node newNode = nodeObj.AddComponent<Node>();
                    newNode.Height = node.Height;
                    newNode.Thickness = node.Thickness;
                    newNode.DisallowSplit();
                    newNode.GetNext().Reconfigure();
                    newNode.GetPrevious().Reconfigure();
                    
                    if (e.shift)
                        Selection.activeGameObject = nodeObj;

                }

                color = Settings.SelectedColour;

                if (e.shift)
                    DrawLine(pos, node.GetNext().transform.position);
                else
                    DrawLine(pos, node.transform.position);

                RepaintAll();
            }
            void DrawSpheres()
            {
                Node next = node.GetNext();
                Vector3 positionThis = node.transform.position;
                Vector3 positionNext = next.transform.position;
                Vector3 diff = positionNext - positionThis;
                float distance = Vector3.Distance(positionThis, positionNext);
                Quaternion rotationThis = ValidateRotation(positionThis, positionNext);
                Vector3 midPoint = 0.5f * (node.transform.position + positionNext) + (node.Height + next.Height) * 0.5f * 0.5f * Vector3.up;
                Vector3 pos = positionThis;
                float radius = UpdateSphereRadius(pos, Settings.NodeSize);

                if (Button(pos, Quaternion.identity, radius, radius * 0.5f, SphereHandleCap))
                    ClickedNode();

                pos = positionThis + node.Height * Vector3.up;
                radius = UpdateSphereRadius(pos, Settings.NodeSize);
                if (Button(pos, Quaternion.identity, radius, radius * 0.5f, SphereHandleCap))
                    ClickedNode();

                if (Selection.objects.Length != 1 || !node.Selected || node.Holes.Count == 0)
                {
                    pos = midPoint;
                    radius = UpdateSphereRadius(pos, Settings.NodeSize);
                    if (Button(pos, Quaternion.identity, radius, radius * 0.5f, SphereHandleCap))
                        ClickedNode();
                }

                void ClickedNode()
                {
                    if (Event.current.shift)
                    {
                        GameObject[] selectedObjects = Selection.gameObjects;

                        if (node.Selected)
                        {
                            GameObject[] newSelectedObjects = new GameObject[selectedObjects.Length - 1];
                            int modifier = 0;
                            for (int i = 0; i < selectedObjects.Length; ++i)
                            {
                                if (selectedObjects[i] != node.gameObject)
                                    newSelectedObjects[i - modifier] = selectedObjects[i];
                                else
                                    modifier = 1;
                            }
                            Selection.objects = newSelectedObjects;
                        }
                        else
                        {
                            Array.Resize(ref selectedObjects, selectedObjects.Length + 1);
                            selectedObjects[^1] = node.gameObject;
                            Selection.objects = selectedObjects;
                        }
                    }
                    else
                    {
                        Selection.objects = new UnityEngine.Object[0];
                        Selection.activeGameObject = node.gameObject;
                    }
                }
            }
#endif
        }
        public static void DisplayHole(Node node)
        {
#if UNITY_EDITOR
            int boundaryID = node.GetBoundary.BoundaryID;
            int siblingIndex = node.transform.GetSiblingIndex();
            EventType type = Event.current.type;
            color = Settings.NodeColour;
            float nodeSize = Settings.NodeSize * 0.5f;
            Node next = node.GetNext();
            Vector3 positionThis = node.transform.position;
            Vector3 positionNext = next.transform.position;

            IReadOnlyList<Hole2D> holes = node.Holes;

            for (int i = 0; i < holes.Count; ++i)
            {
                IReadOnlyList<Vector2> points = holes[i].Points;
                Vector2 offset = holes[i].Offset;
                Vector3[] worldPositions = new Vector3[points.Count];

                for (int k = 0; k < worldPositions.Length; ++k)
                {
                    int hash = GetHash(HashType.NODE_VERTEX, i, k, siblingIndex, boundaryID);

                    Vector3 position = BoundaryHelper.GetWorldPositionFromHolePosition(points[k] + offset, positionThis, positionNext) + positionThis;
                    worldPositions[k] = position;

                    if(!node.DisableHandles)
                    {
                        Vector3 nextPosition = BoundaryHelper.GetWorldPositionFromHolePosition(points[(k + 1) % points.Count] + offset, positionThis, positionNext) + positionThis;
                        DrawLine(position, nextPosition);
                    }

                    if (NearestHandle == hash)
                    {
                        if (MouseHeld)
                            BoundaryHelper.QuadRayCast(node, out position, Event.current.mousePosition);
                        else if (MouseReleased && BoundaryHelper.QuadRayCast(node, out position, Event.current.mousePosition))
                            node.SetHolePoint(i, k, BoundaryHelper.GetHolePositionFromWorldPosition(position, positionThis) - offset);
                    }

                    //Double click below
                    SphereHandleCap(hash, position, Quaternion.identity, UpdateSphereRadius(position, nodeSize), type);
                    Label(position, k.ToString());

                    if (NearestHandle == hash && MouseReleased && EnterMousePosition == ExitMousePosition)
                    {
                        double currentTime = EditorApplication.timeSinceStartup;

                        // Check if this is a potential double-click
                        if (lastClickedHandle == hash &&
                            (currentTime - lastClickTime) < doubleClickConfirmationInterval &&
                            Vector2.Distance(firstClickMousePosition, Event.current.mousePosition) < 5f) // Small tolerance for mouse position
                        {
                            node.RemoveHolePoint(i, k);
                            lastClickedHandle = -1;
                            lastClickTime = 0.0;
                            break;
                        }
                        else
                        {
                            // First click or not within double-click window
                            lastClickedHandle = hash;
                            lastClickTime = currentTime;
                            firstClickMousePosition = Event.current.mousePosition;
                        }
                    }

                    if(!node.DisableHandles)
                    {
                        int nextIndex = (k + 1) % points.Count;
                        Vector3 currentPosition = BoundaryHelper.GetWorldPositionFromHolePosition(points[k] + offset, positionThis, positionNext) + positionThis;
                        Vector3 nextPosition = BoundaryHelper.GetWorldPositionFromHolePosition(points[nextIndex] + offset, positionThis, positionNext) + positionThis;
                        Vector3 midpoint = (currentPosition + nextPosition) * 0.5f;

                        int midpointHash = GetHash(HashType.NODE_MIDPOINT, i, k, siblingIndex, boundaryID);

                        if (NearestHandle == midpointHash && MouseReleased && EnterMousePosition == ExitMousePosition)
                        {
                            Vector2 holeMidpoint = 0.5f * (points[k] + points[nextIndex]);
                            node.AddHolePoint(i, nextIndex, holeMidpoint);
                        }

                        SphereHandleCap(midpointHash, midpoint, Quaternion.identity, 0.5f * UpdateSphereRadius(midpoint, nodeSize), type);
                    }
                }

                int centerHash = GetHash(HashType.NODE_HOLE, i);
                Vector3 center = GetWeightedCenter(worldPositions);
                Vector3 handlePos = center;

                if (NearestHandle == centerHash)
                {
                    if (MouseHeld)
                    {
                        BoundaryHelper.QuadRayCast(node, out handlePos, Event.current.mousePosition);
                    }
                    else if (MouseReleased && BoundaryHelper.QuadRayCast(node, out handlePos, Event.current.mousePosition))
                    {
                        int modifier = 1;
                        Vector2 handlePosXZ = ConvertToVector2(handlePos);
                        Vector2 centerPosXZ = ConvertToVector2(center);
                        Vector2 positionThisXZ = ConvertToVector2(positionThis);
                        if (Vector2.Distance(handlePosXZ, positionThisXZ) < Vector2.Distance(centerPosXZ, positionThisXZ))
                            modifier = -1;

                        offset.x += modifier * Vector2.Distance(handlePosXZ, centerPosXZ);
                        offset.y += handlePos.y - center.y;
                        node.SetHoleOffset(i, offset);
                    }
                }

                // Double-click detection for center handle
                DotHandleCap(centerHash, handlePos, Quaternion.identity, 0.25f * UpdateSphereRadius(handlePos, nodeSize), type);
                Label(center, i.ToString());

                if (NearestHandle == centerHash && MouseReleased && EnterMousePosition == ExitMousePosition)
                {
                    double currentTime = EditorApplication.timeSinceStartup;

                    // Check if this is a potential double-click
                    if (lastClickedHandle == centerHash &&
                        (currentTime - lastClickTime) < doubleClickConfirmationInterval &&
                        Vector2.Distance(firstClickMousePosition, Event.current.mousePosition) < 5f) // Small tolerance for mouse position
                    {
                        // Double-click action: Remove the entire hole
                        node.RemoveHole(i);
                        lastClickedHandle = -1;
                        lastClickTime = 0.0;
                        break; // Exit the loop since we modified the holes list
                    }
                    else
                    {
                        // First click or not within double-click window
                        lastClickedHandle = centerHash;
                        lastClickTime = currentTime;
                        firstClickMousePosition = Event.current.mousePosition;
                    }
                }
            }
#endif
        }
        public static void PreviewHole(Node node)
        {
#if UNITY_EDITOR
            DisableUnityControl();
            color = Settings.NodeColour;

            bool enterHits = BoundaryHelper.QuadRayCast(node, out Vector3 enterPos, EnterMousePosition);
            bool exitHits = BoundaryHelper.QuadRayCast(node, out Vector3 exitPos, Event.current.mousePosition);

            Vector3 enterCorner = exitPos;
            Vector3 exitCorner = enterPos;
            enterCorner.y = enterPos.y;
            exitCorner.y = exitPos.y;

            BoundaryHelper.GetNodeBounds(node, out Vector3 bottomRight, out Vector3 bottomLeft, out Vector3 topRight, out Vector3 topLeft);
            Vector3[] polygon =
            {
                bottomRight, topRight, topLeft, bottomLeft
            };

            bool enterCornerHits = IsPointInsidePolygon(enterCorner, polygon, false);
            bool exitCornerHits = IsPointInsidePolygon(exitCorner, polygon, false);

            if (enterHits && exitHits && exitCornerHits && enterCornerHits)
            {
                DrawLine(enterPos, exitPos);
                DrawLine(enterCorner, exitCorner);
                DrawLine(enterPos, enterCorner);
                DrawLine(exitPos, exitCorner);
                DrawLine(enterPos, exitCorner);
                DrawLine(exitPos, enterCorner);
            }

            float nodeSize = Settings.NodeSize * 0.5f;
            if (enterHits)
                SphereHandleCap(-1, enterPos, Quaternion.identity, UpdateSphereRadius(enterPos, nodeSize), EventType.Repaint);
            if (exitHits)
                SphereHandleCap(-1, exitPos, Quaternion.identity, UpdateSphereRadius(exitPos, nodeSize), EventType.Repaint);
            if (enterCornerHits)
                SphereHandleCap(-1, enterCorner, Quaternion.identity, UpdateSphereRadius(enterCorner, nodeSize), EventType.Repaint);
            if (exitCornerHits)
                SphereHandleCap(-1, exitCorner, Quaternion.identity, UpdateSphereRadius(exitCorner, nodeSize), EventType.Repaint);
        }
        public static void PreviewHole(Cover cover)
        {
            DisableUnityControl();
            color = Settings.NodeColour;
            Vector2 mousePosition = Event.current.mousePosition;

            Vector2 enterCorner = new(mousePosition.x, EnterMousePosition.y);
            Vector2 exitCorner = new(EnterMousePosition.x, mousePosition.y);

            Ray enterRay = GUIPointToWorldRay(EnterMousePosition);
            Ray enterCornerRay = GUIPointToWorldRay(enterCorner);
            Ray exitRay = GUIPointToWorldRay(mousePosition);
            Ray exitCornerRay = GUIPointToWorldRay(exitCorner);

            Mesh polygon = cover.MeshPlaneCache;

            bool enterHits = MeshRaycast(polygon, enterRay, out Vector3 enterHitPos);
            bool enterCornerHits = MeshRaycast(polygon, enterCornerRay, out Vector3 enterCornerHitPos);
            bool exitHits = MeshRaycast(polygon, exitRay, out Vector3 exitHitPos);
            bool exitCornerHits = MeshRaycast(polygon, exitCornerRay, out Vector3 exitCornerHitPos);

            CompareFunction prevZTest = zTest;
            zTest = CompareFunction.NotEqual;

            if (enterHits && exitHits && exitCornerHits && enterCornerHits)
            {
                DrawLine(enterHitPos, exitHitPos);
                DrawLine(enterCornerHitPos, exitCornerHitPos);
                DrawLine(enterHitPos, enterCornerHitPos);
                DrawLine(exitHitPos, exitCornerHitPos);
                DrawLine(enterHitPos, exitCornerHitPos);
                DrawLine(exitHitPos, enterCornerHitPos);
            }

            float nodeSize = Settings.NodeSize * 0.5f;
            if (enterHits)
                SphereHandleCap(-1, enterHitPos, Quaternion.identity, UpdateSphereRadius(enterHitPos, nodeSize), EventType.Repaint);
            if (enterCornerHits)
                SphereHandleCap(-1, enterCornerHitPos, Quaternion.identity, UpdateSphereRadius(enterCornerHitPos, nodeSize), EventType.Repaint);
            if (exitHits)
                SphereHandleCap(-1, exitHitPos, Quaternion.identity, UpdateSphereRadius(exitHitPos, nodeSize), EventType.Repaint);
            if (exitCornerHits)
                SphereHandleCap(-1, exitCornerHitPos, Quaternion.identity, UpdateSphereRadius(exitCornerHitPos, nodeSize), EventType.Repaint);

            zTest = prevZTest;
#endif
        }
        public static List<Vector2> GenerateHole(Node node)
        {
            int polygonVertices = node.HoleVerts;

            // Get start and end hit positions via QuadRayCast
            bool enterHits = BoundaryHelper.QuadRayCast(node, out Vector3 enterPos, EnterMousePosition);
            bool exitHits = BoundaryHelper.QuadRayCast(node, out Vector3 exitPos, ExitMousePosition);
            if (!enterHits || !exitHits)
                return null;

            // Build bounding box in screen space
            Vector2 minCorner = new(
                Mathf.Min(EnterMousePosition.x, ExitMousePosition.x),
                Mathf.Min(EnterMousePosition.y, ExitMousePosition.y)
            );
            Vector2 maxCorner = new(
                Mathf.Max(EnterMousePosition.x, ExitMousePosition.x),
                Mathf.Max(EnterMousePosition.y, ExitMousePosition.y)
            );

            // Generate polygon points within bounding box (triangle/square/special cases handled)
            Vector2[] polygonPoints = GetPolygonPointsInBoundingBox(polygonVertices, minCorner, maxCorner);

            // Use QuadRayCast for each polygon vertex
            Vector3[] hitPositions = new Vector3[polygonVertices];
            bool allHit = true;
            for (int i = 0; i < polygonVertices; i++)
            {
                if (!BoundaryHelper.QuadRayCast(node, out hitPositions[i], polygonPoints[i]))
                {
                    allHit = false;
                    break;
                }
            }

            if (!allHit)
                return null;

            // Convert to local hole-space coordinates
            Vector3 nodePos = node.transform.position;
            Vector2[] localHolePoints = new Vector2[polygonVertices];
            for (int i = 0; i < polygonVertices; i++)
                localHolePoints[i] = BoundaryHelper.GetHolePositionFromWorldPosition(hitPositions[i], nodePos);

            // Sort vertices counter-clockwise for correct geometry
            List<Vector2> sorted = SortCounterClockwise(localHolePoints);
            return sorted;

            static List<Vector2> SortCounterClockwise(IEnumerable<Vector2> points)
            {
                List<Vector2> sorted = new(points);
                Vector2 center = Vector2.zero;
                foreach (var p in sorted) center += p;
                center /= sorted.Count;

                sorted.Sort((a, b) =>
                {
                    float angleA = Mathf.Atan2(a.y - center.y, a.x - center.x);
                    float angleB = Mathf.Atan2(b.y - center.y, b.x - center.x);
                    return angleA.CompareTo(angleB);
                });

                return sorted;
            }
        }
        public static void GenerateHole(Cover cover)
        {
            int polygonVertices = cover.HoleVerts;
            Vector2 mousePosition = Event.current.mousePosition;

            // Get bounding box
            Vector2 minCorner = new Vector2(
                Mathf.Min(EnterMousePosition.x, mousePosition.x),
                Mathf.Min(EnterMousePosition.y, mousePosition.y)
            );
            Vector2 maxCorner = new Vector2(
                Mathf.Max(EnterMousePosition.x, mousePosition.x),
                Mathf.Max(EnterMousePosition.y, mousePosition.y)
            );

            // Get polygon points in screen space
            Vector2[] polygonPoints = GetPolygonPointsInBoundingBox(polygonVertices, minCorner, maxCorner);

            // Cast rays for all polygon points
            Ray[] rays = new Ray[polygonVertices];
            Vector3[] hitPositions = new Vector3[polygonVertices];
            Mesh polygon = cover.MeshPlaneCache;
            bool allHit = true;

            for (int i = 0; i < polygonVertices; i++)
            {
#if UNITY_EDITOR
                rays[i] = GUIPointToWorldRay(polygonPoints[i]);
#else
                rays[i] = Camera.main.ScreenPointToRay(polygonPoints[i]);
#endif
                if (!MeshRaycast(polygon, rays[i], out hitPositions[i]))
                {
                    allHit = false;
                    break;
                }
            }

            if (allHit)
            {
                // Sort corners in clockwise order
                Vector2 center = Vector2.zero;
                foreach (Vector3 hitPos in hitPositions)
                    center += ConvertToVector2(hitPos);
                center /= hitPositions.Length;

                Array.Sort(hitPositions, (a, b) =>
                {
                    Vector2 a2D = ConvertToVector2(a) - center;
                    Vector2 b2D = ConvertToVector2(b) - center;
                    float angleA = Mathf.Atan2(a2D.y, a2D.x);
                    float angleB = Mathf.Atan2(b2D.y, b2D.x);
                    return angleB.CompareTo(angleA); // Descending for clockwise
                });

                Boundary currentBoundary = cover.GetBoundary;
                Boundary newBoundary = new GameObject("Boundary").AddComponent<Boundary>();
                newBoundary.transform.position = cover.transform.position;
                newBoundary.Copy(currentBoundary);
                newBoundary.UsingFloor = false;
                newBoundary.UsingCeiling = false;
                newBoundary.UsingRooms = false;
                newBoundary.Visible = false;
                polygon = null;
                Vector3 direction = Vector3.zero;
                IncludedBoundariesData data = new()
                {
                    Boundary = newBoundary
                };

                if (cover.Ceiling)
                {
                    data.SkipFloor = true;
                    if (currentBoundary.UsingFloor)
                    {
                        polygon = currentBoundary.GetFloor.MeshPlaneCacheNoHoles;
                        direction = Vector3.down;
                    }
                }
                else
                {
                    data.SkipCeiling = true;
                    if (currentBoundary.UsingCeiling)
                    {
                        polygon = currentBoundary.GetCeiling.MeshPlaneCacheNoHoles;
                        direction = Vector3.up;
                    }
                }

                for (int i = 0; i < hitPositions.Length; i++)
                {
                    Node node = new GameObject("Node").AddComponent<Node>();
                    node.transform.parent = newBoundary.GetNodeManager;
                    node.transform.position = hitPositions[i];
                    if (polygon && MeshRaycast(polygon, new Ray(node.transform.position, direction), out Vector3 hitPos))
                        node.Height = Mathf.Abs(hitPos.y - node.transform.position.y);
                }

                currentBoundary.IncludedBoundaries.Add(data);
                currentBoundary.SetBoundary(data, currentBoundary.IncludedBoundaries.Count - 1);
                newBoundary.UpdateUsingRooms();

#if UNITY_EDITOR
                Selection.activeObject = newBoundary;
                EditorGUIUtility.PingObject(newBoundary);
#endif
            }
        }
        private static Vector2[] GetPolygonPointsInBoundingBox(int vertexCount, Vector2 minCorner, Vector2 maxCorner)
        {
            Vector2 center = (minCorner + maxCorner) / 2f;

            if (vertexCount == 3)
            {
                Vector2 bottomLeft = new(minCorner.x, maxCorner.y);
                Vector2 bottomRight = new(maxCorner.x, maxCorner.y);
                Vector2 topMid = new((minCorner.x + maxCorner.x) / 2f, minCorner.y);

                return new[] { bottomLeft, bottomRight, topMid };
            }
            else if (vertexCount == 4)
            {
                Vector2 bottomLeft = new(minCorner.x, minCorner.y);
                Vector2 bottomRight = new(maxCorner.x, minCorner.y);
                Vector2 topRight = new(maxCorner.x, maxCorner.y);
                Vector2 topLeft = new(minCorner.x, maxCorner.y);

                return new[] { bottomLeft, bottomRight, topRight, topLeft };
            }

            Vector2[] points = new Vector2[vertexCount];

            // Calculate center of bounding box
            float width = maxCorner.x - minCorner.x;
            float height = maxCorner.y - minCorner.y;

            // Generate regular polygon points on a unit circle, then stretch to bounding box
            // Start at -90 degrees to have first vertex at top
            float startAngle = -Mathf.PI / 2f;

            for (int i = 0; i < vertexCount; i++)
            {
                float angle = startAngle + (2f * Mathf.PI * i / vertexCount);

                // Get point on unit circle
                float unitX = Mathf.Cos(angle);
                float unitY = Mathf.Sin(angle);

                // Stretch to fit bounding box (multiply by half-width and half-height)
                float x = center.x + unitX * (width / 2f);
                float y = center.y + unitY * (height / 2f);

                points[i] = new Vector2(x, y);
            }

            return points;
        }
        private static float UpdateSphereRadius(Vector3 pos, float nodeSize, float bias = 1)
        {
#if UNITY_EDITOR
            float radius = GetHandleSize(pos) * bias;
            if (radius > nodeSize)
                return nodeSize;
            return radius;
#else
            return 0;
#endif
        }
        public static void DisplayPrefabPositions(Boundary boundary)
        {
#if UNITY_EDITOR
            color = Settings.PreviewColour;

            foreach (var item in boundary.PrefabPreview)
                SphereHandleCap(0, item.position, Quaternion.identity, UpdateSphereRadius(item.position, Settings.NodeSize), EventType.Repaint);
#endif
        }
        public static void DisplayGenerationPreview()
        {
#if UNITY_EDITOR
            Vector3[] verts = new Vector3[4];

            for (int i = 0; i < Generate.GenerationPositions.Count; ++i)
            {
                NodePositionData nodeThis = Generate.GenerationPositions[i];
                NodePositionData nodeNext = GetNext(i);

                Vector3 lowerThis = nodeThis.Position;
                Vector3 higherThis = nodeThis.Position + nodeThis.Height * Vector3.up;
                Vector3 lowerNext = nodeNext.Position;
                Vector3 higherNext = nodeNext.Position + nodeNext.Height * Vector3.up;

                color = Settings.PreviewColour;

                float radius = UpdateSphereRadius(lowerThis, Settings.NodeSize);
                SphereHandleCap(0, lowerThis, Quaternion.identity, radius, EventType.Repaint);
                radius = UpdateSphereRadius(higherThis, Settings.NodeSize);
                SphereHandleCap(0, higherThis, Quaternion.identity, radius, EventType.Repaint);

                verts[0] = lowerThis;
                verts[1] = higherThis;
                verts[2] = higherNext;
                verts[3] = lowerNext;

                DrawSolidRectangleWithOutline(verts, color, color);
            }

            static NodePositionData GetNext(int i)
            {
                if (++i >= Generate.GenerationPositions.Count)
                    i = 0;

                return Generate.GenerationPositions[i];
            }
#endif
        }
        public static List<NodePositionData> GetGenerationPreview(GameObject[] selection = null)
        {
#if UNITY_EDITOR
            List<NodePositionData> data = new();
            List<Bounds> meshes = new();
            float lowestPoint = float.MaxValue;
            GetMeshes();
            GetMidpoint(out Vector3 midpoint);
            GetConvexHull();
            AddOffset();
            return data;

            void GetMeshes()
            {
                selection = Selection.gameObjects;
                foreach (var selected in selection)
                {
                    if (Generate.UseMeshBounds)
                    {
                        if (selected.TryGetComponent(out MeshRenderer mesh))
                        {
                            Bounds bounds = mesh.bounds;

                            float point = bounds.center.y - bounds.extents.y;
                            if (point < lowestPoint)
                                lowestPoint = point;

                            meshes.Add(bounds);
                        }
                        else
                            AddPoint();
                    }
                    else
                        AddPoint();

                    void AddPoint()
                    {
                        Vector3 position = selected.transform.position;
                        if (position.y < lowestPoint)
                            lowestPoint = position.y;

                        meshes.Add(new Bounds(position, Vector3.zero));
                    }
                }
            }
            void GetMidpoint(out Vector3 midpoint)
            {
                midpoint = Vector3.zero;
                foreach (var mesh in meshes)
                    midpoint += mesh.center;
                midpoint /= meshes.Count;
                midpoint.y = lowestPoint;
            }
            void GetConvexHull()
            {
                // Extract 2D points from meshes
                List<Vector2> points = new();
                List<NodePositionData> originalPositions = new();

                for (int i = 0;i < meshes.Count; ++i)
                {
                    Vector3 extents = meshes[i].extents;
                    float sizeY = meshes[i].size.y;
                    Vector3 center = meshes[i].center + extents.y * Vector3.down;

                    // Handle point (zero extents)
                    if (extents.x == 0 && extents.y == 0 && extents.z == 0)
                    {
                        points.Add(ConvertToVector2(center));
                        originalPositions.Add(new NodePositionData(center, 1));
                    }
                    else
                    {
                        AddToPoints(center + new Vector3(extents.x, 0, extents.z));
                        AddToPoints(center + new Vector3(-extents.x, 0, extents.z));
                        AddToPoints(center + new Vector3(-extents.x, 0, -extents.z));
                        AddToPoints(center + new Vector3(extents.x, 0, -extents.z));

                        void AddToPoints(Vector3 pos)
                        {
                            points.Add(ConvertToVector2(pos));
                            originalPositions.Add(new NodePositionData(pos, sizeY));
                        }
                    }
                }
                

                if (points.Count < 3)
                {
                    // Not enough points for a hull, just add them all
                    for (int i = 0; i < points.Count; i++)
                        data = originalPositions;
                    return;
                }

                // Monotone Chain Algorithm
                List<int> hull = MonotoneChain(points);

                // Add hull points to data in order
                foreach (int index in hull)
                    data.Add(originalPositions[index]);
            }

            List<int> MonotoneChain(List<Vector2> points)
            {
                int n = points.Count;
                if (n < 3)
                    return new List<int> { 0, 1, 2 };

                // Create list of indices and sort by x, then y
                List<int> indices = new();
                for (int i = 0; i < n; i++)
                    indices.Add(i);

                indices.Sort((a, b) =>
                {
                    if (Mathf.Abs(points[a].x - points[b].x) > 0.0001f)
                        return points[a].x.CompareTo(points[b].x);
                    return points[a].y.CompareTo(points[b].y);
                });

                // Build lower hull
                List<int> lower = new();
                foreach (int i in indices)
                {
                    while (lower.Count >= 2 && Cross(points[lower[^2]], points[lower[^1]], points[i]) <= 0)
                        lower.RemoveAt(lower.Count - 1);
                    lower.Add(i);
                }

                // Build upper hull
                List<int> upper = new();
                for (int i = indices.Count - 1; i >= 0; i--)
                {
                    int idx = indices[i];
                    while (upper.Count >= 2 && Cross(points[upper[^2]], points[upper[^1]], points[idx]) <= 0)
                        upper.RemoveAt(upper.Count - 1);
                    upper.Add(idx);
                }

                // Remove last point of each half because it's repeated at the beginning of the other half
                lower.RemoveAt(lower.Count - 1);
                upper.RemoveAt(upper.Count - 1);

                // Concatenate lower and upper hull
                lower.AddRange(upper);
                return lower;
            }

            void AddOffset()
            {
                for (int i = 0; i < data.Count; i++)
                {
                    NodePositionData value = data[i];

                    Vector2 pos2D = ConvertToVector2(value.Position);
                    Ray2D ray = new(pos2D, pos2D - ConvertToVector2(midpoint));
                    Vector2 newPos = ray.GetPoint(Generate.Offset);
                    data[i] = new NodePositionData(new Vector3(newPos.x, value.Position.y, newPos.y), value.Height);
                }
            }
#else
            return new List<NodePositionData>();
#endif
        }
        public static void PlaceGeneratedBoundary()
        {
            Boundary boundary = Generate.TargetBoundary;

            if(!boundary)
                boundary = new GameObject("Boundary").AddComponent<Boundary>();

            Transform nodeManager = boundary.GetNodeManager;
            BoundaryHelper.DestroyAllOfType<Node>(boundary, nodeManager);
            CreateNewNodes();
            void CreateNewNodes()
            {
                for (int i = 0; i < Generate.GenerationPositions.Count; ++i)
                {
                    NodePositionData value = Generate.GenerationPositions[i];

                    GameObject nodeObj = new();
                    nodeObj.transform.parent = nodeManager;
                    nodeObj.transform.position = value.Position;
                    Node node = nodeObj.AddComponent<Node>();
                    node.Height = value.Height;
                    node.DisallowSplit();
                }
            }

            Generate.GenerationPositions.Clear();
#if UNITY_EDITOR
            EditorGUIUtility.PingObject(boundary);
#endif
        }
        public static void DisableUnityControl()
        {
            GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
        }
        private static Vector3 GetWeightedCenter(Vector3[] vertices)
        {
            if (vertices.Length < 3)
            {
                // Fallback to simple average for degenerate cases
                Vector3 sum = Vector3.zero;
                foreach (Vector3 vertex in vertices)
                    sum += vertex;
                return sum / vertices.Length;
            }

            Vector3 weightedSum = Vector3.zero;
            float totalWeight = 0f;

            for (int j = 0; j < vertices.Length; j++)
            {
                int prev = (j - 1 + vertices.Length) % vertices.Length;
                int next = (j + 1) % vertices.Length;

                // Weight by the average of adjacent edge lengths
                float weight = (Vector3.Distance(vertices[j], vertices[prev]) +
                               Vector3.Distance(vertices[j], vertices[next])) * 0.5f;

                // Avoid zero weights
                weight = Mathf.Max(weight, 0.001f);

                weightedSum += vertices[j] * weight;
                totalWeight += weight;
            }

            return totalWeight > 0 ? weightedSum / totalWeight : vertices[0];
        }
        public static void PrintVariables(params object[] args)
        {
            if (args.Length == 0) return;

            string message = "(" + args[0] + ")";
            for (int i = 1; i < args.Length; i++)
            {
                message += ", (" + args[i] + ")";
            }
            Debug.Log(message);
        }
    }
}