//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Helper class for mesh generation
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static SmallHedge.Boundaries.MathHelper;

namespace SmallHedge.Boundaries
{
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoad]
#endif
    public static class MeshHelper
    {
        static MeshHelper()
        {
            _ = DefaultMaterial;
        }

        public static HashSet<Node> ToDoMeshUpdate = new();
        public static HashSet<Cover> ToDoCoverUpdate = new();
        public static Material DefaultMaterial
        {
            get
            {
#if UNITY_EDITOR
                if (defaultMaterial != null)
                    return defaultMaterial;
                defaultMaterial = new(Shader.Find("Unlit/Color"));
#endif
                return defaultMaterial;
            }
        }
        private static Material defaultMaterial;
        public static readonly int _MAINTEXPROPERTY = Shader.PropertyToID("_MainTex");

        public static Mesh GetCoverCollider(Cover cover)
        {
            Boundary boundary = cover.GetBoundary;
            List<Node> nodes = boundary.Nodes;
            Vector3[] verticesOneSided;
            List<Vector3> vertices;
            List<int> triangles;
            List<int> holeSizes = new();
            Stack<int> holeOrder = new();
            int[] holeOrderReversed;
            List<List<int>> holeTriangles = new();
            List<Vector3[]> holesVertices = new();
            Vector2[] uvs;
            IReadOnlyList<IncludedBoundariesData> includedBoundaries = boundary.IncludedBoundaries;

            GetVerticesOneSide();
            GetTrianglesOneSide();
            GetVertices();
            GetTriangles();
            GetUVs();

            Mesh mesh = new()
            {
                vertices = vertices.ToArray(),
                uv = uvs,
                subMeshCount = holeTriangles.Count + 1
            };

            mesh.SetTriangles(triangles, 0);
            for (int i = 0; i < holeTriangles.Count; ++i)
                mesh.SetTriangles(holeTriangles[i], i + 1);

            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            cover.HoleSizesCache = holeSizes;

            return mesh;

            void GetVerticesOneSide()
            {
                verticesOneSided = new Vector3[nodes.Count];

                if (cover.Ceiling)
                    for (int i = 0; i < verticesOneSided.Length; ++i)
                    {
                        verticesOneSided[i] = nodes[i].transform.localPosition;
                        verticesOneSided[i].y += nodes[i].Height;
                    }
                else
                    for (int i = 0; i < verticesOneSided.Length; ++i)
                        verticesOneSided[i] = nodes[i].transform.localPosition;

                for (int i = 0; i < includedBoundaries.Count; ++i)
                {
                    IncludedBoundariesData currentIncludedBoundary = includedBoundaries[i];
                    if (cover.Ceiling && currentIncludedBoundary.SkipCeiling || !cover.Ceiling && currentIncludedBoundary.SkipFloor)
                        continue;
                    IReadOnlyList<Node> nodes = currentIncludedBoundary.Boundary.Nodes;
                    Vector3[] holeVerts = new Vector3[nodes.Count];
                    float signedArea = 0f;
                    bool valid = true;
                    for (int k = 0; k < nodes.Count; k++)
                    {
                        Node currentNode = nodes[k];
                        holeVerts[k] = currentNode.transform.position - cover.transform.position;
                        if (cover.Ceiling)
                            holeVerts[k] += currentNode.Height * Vector3.up;
                        if (!IsPointInsidePolygon(holeVerts[k], verticesOneSided, true))
                        {
                            valid = false;
                            break;
                        }

                        Vector2 current = ConvertToVector2(holeVerts[k]);
                        Vector2 prev = ConvertToVector2(holeVerts[(k - 1 + nodes.Count) % nodes.Count]);
                        signedArea += prev.x * current.y - current.x * prev.y;
                    }

                    if (valid)
                    {
                        if (signedArea > 0f)
                            Array.Reverse(holeVerts);
                        holesVertices.Add(holeVerts);
                    }
                }
            }
            void GetTrianglesOneSide()
            {
                List<int> triangleFill = new();

                if (holesVertices.Count > 0)
                    triangleFill = AddHoles(ref verticesOneSided, holesVertices);

                if (triangleFill == null)
                    holesVertices.Clear();

                triangles = EarClipTriangulate(verticesOneSided, Vector3.zero, triangleFill, true);
                if (cover.Ceiling)
                    triangles.Reverse();
            }


            void GetVertices()
            {
                int doubleVerts = verticesOneSided.Length * 2;
                vertices = new List<Vector3>(doubleVerts * 3);

                float targetHeight;
                if (cover.Ceiling)
                    targetHeight = float.MinValue;
                else
                    targetHeight = float.MaxValue;

                for (int i = 0; i < doubleVerts; ++i)
                {
                    vertices.Add(verticesOneSided[i % verticesOneSided.Length]);

                    if (i < verticesOneSided.Length)
                    {
                        if (cover.Ceiling)
                        {
                            if (vertices[i].y > targetHeight)
                                targetHeight = vertices[i].y;
                        }
                        else
                        {
                            if (vertices[i].y < targetHeight)
                                targetHeight = vertices[i].y;
                        }
                    }
                }

                for (int i = verticesOneSided.Length; i < doubleVerts; ++i)
                {
                    Vector3 current = vertices[i];
                    if (!cover.FlatBase)
                    {
                        if (cover.Ceiling)
                            current.y += cover.Thickness;
                        else
                            current.y -= cover.Thickness;
                    }
                    else
                    {
                        if (cover.Ceiling)
                            current.y = targetHeight + cover.Thickness;
                        else
                            current.y = targetHeight - cover.Thickness;
                    }

                    vertices[i] = current;
                }

                for (int i = doubleVerts; i < vertices.Capacity; ++i)
                    vertices.Add(vertices[i % doubleVerts]);
            }

            void GetTriangles()
            {
                int trianglesOneSide = triangles.Count;

                int layer = verticesOneSided.Length;
                int set = layer * 2;
                int section = set * 2;
                int layerMinusHoles = layer;

                for (int i = 0; i < holeSizes.Count; i++)
                    layerMinusHoles -= holeSizes[i];

                if(cover.Thickness > 0)
                {
                    for (int i = trianglesOneSide; i < trianglesOneSide * 2; ++i)
                        triangles.Add(triangles[trianglesOneSide * 2 - i - 1] + verticesOneSided.Length);

                    if (cover.Ceiling)
                    {
                        for (int i = 0; i < layerMinusHoles; ++i)
                        {
                            int next = (i + 1) % layerMinusHoles;
                            SetTriangles(next + section + layer, next + section, i + set + layer, i + set);
                        }
                    }
                    else
                    {
                        for (int i = 0; i < layerMinusHoles; ++i)
                        {
                            int next = (i + 1) % layerMinusHoles;
                            SetTriangles(i + set + layer, i + set, next + section + layer, next + section);
                        }
                    }
                }

                int currentVertex = 0;
                int currentHole = 0;
                int holeStart = nodes.Count;

                int[] holeOrderReversed = holeOrder.ToArray();
                Array.Reverse(holeOrderReversed);

                for (int i = 0; i < holeOrderReversed.Length; ++i)
                    holeTriangles.Add(new());

                for (int i = layerMinusHoles; i < layer; ++i)
                {
                    bool filled;

                    if(cover.Ceiling)
                        filled = includedBoundaries[holeOrderReversed[currentHole]].FillCeiling;
                    else
                        filled = includedBoundaries[holeOrderReversed[currentHole]].FillFloor;

                    if (!filled)
                    {
                        int next = i + 1;

                        if ((next - holeStart) % holeSizes[currentHole] == 0)
                            next -= holeSizes[currentHole];

                        if(cover.Ceiling)
                        {
                            holeTriangles[holeOrderReversed[currentHole]].Add(i + set, layer + i + set, layer + next + section);
                            holeTriangles[holeOrderReversed[currentHole]].Add(i + set, layer + next + section, next + section);
                        }
                        else
                        {
                            holeTriangles[holeOrderReversed[currentHole]].Add(i + set, layer + next + section, layer + i + set);
                            holeTriangles[holeOrderReversed[currentHole]].Add(i + set, next + section, layer + next + section);
                        }
                    }

                    if (++currentVertex >= holeSizes[currentHole])
                    {
                        if (filled)
                        {
                            int index = i - holeSizes[currentHole] + 1;

                            List<int> newHoleTriangles = EarClipTriangulate(holesVertices[currentHole], Vector3.zero, null, true);

                            if (cover.Ceiling)
                                newHoleTriangles.Reverse();

                            newHoleTriangles = newHoleTriangles.ConvertAll(x => x + index);
                            int triangleCount = newHoleTriangles.Count;
                            for (int k = triangleCount - 1; k >= 0; --k)
                                newHoleTriangles.Add(newHoleTriangles[k] + layer);

                            holeTriangles[holeOrderReversed[currentHole]] = newHoleTriangles;
                        }

                        currentVertex = 0;
                        ++currentHole;
                        holeStart = i + 1;
                    }
                }
                void SetTriangles(int bottomLeft, int topLeft, int bottomRight, int topRight)
                {
                    triangles.Add(bottomLeft, topLeft, topRight);
                    triangles.Add(bottomLeft, topRight, bottomRight);
                }
            }

            void GetUVs()
            {
                uvs = new Vector2[vertices.Count];
                int layer = verticesOneSided.Length;
                int set = layer * 2;
                int section = set * 2;
                int layerMinusHoles = layer;
                for (int i = 0; i < holeSizes.Count; i++)
                    layerMinusHoles -= holeSizes[i];

                // Calculate average Y and check if all Y values are the same
                float totalY = 0f;
                bool allSameHeight = true;
                float firstY = vertices[0].y;
                int lowestYIndex = 0;

                for (int i = 0; i < layer; i++)
                {
                    if (vertices[i].y < vertices[lowestYIndex].y)
                        lowestYIndex = i;

                    totalY += vertices[i].y;
                    if (allSameHeight && Mathf.Abs(vertices[i].y - firstY) > 0.0001f) // Small epsilon for float comparison
                        allSameHeight = false;
                }

                // If all heights are the same, use simple ConvertToVector2
                if (allSameHeight)
                {
                    for (int i = 0; i < layer; ++i)
                    {
                        uvs[i] = ConvertToVector2(vertices[i]);
                        uvs[i + layer] = uvs[i];
                    }
                }
                else
                {
                    // Apply height-influenced projection
                    float avgY = totalY / layer;
                    float maxYVariation = 0f;
                    for (int i = 0; i < layer; i++)
                    {
                        float deviation = Mathf.Abs(vertices[i].y - avgY);
                        if (deviation > maxYVariation)
                            maxYVariation = deviation;
                    }

                    for (int i = 0; i < layer; ++i)
                    {
                        Vector2 baseUV = new(vertices[i].x, vertices[i].z);
                        float yDeviation = Mathf.Abs(vertices[i].y - avgY);
                        float correctionFactor = 1f + (yDeviation / maxYVariation) * cover.UVCorrection;
                        uvs[i] = baseUV * correctionFactor;
                        uvs[i + layer] = uvs[i];
                    }
                }

                Vector2 last = Vector2.zero;
                float globalBottomY = vertices[lowestYIndex + layer].y;

                int startingIndex = set + layerMinusHoles;
                SetUVWalls(set, startingIndex);

                for (int i = 0; i < holeSizes.Count; i++)
                {
                    last = Vector2.zero;
                    int finishingIndex = startingIndex + holeSizes[i];
                    SetUVWalls(startingIndex, finishingIndex);
                    startingIndex = finishingIndex;
                }

                void SetUVWalls(int startingIndex, int finishingIndex)
                {
                    for (int i = startingIndex; i < finishingIndex; i++)
                    {
                        int next = i + 1;
                        if (next >= finishingIndex)
                            next = startingIndex;

                        int bottomLeft, topLeft, bottomRight, topRight;
                        bottomLeft = i + layer;
                        topLeft = i;
                        bottomRight = next + layer + set;
                        topRight = next + set;

                        SetUVs(bottomLeft, topLeft, bottomRight, topRight, ref last, globalBottomY);
                    }
                }

                void SetUVs(int bottomLeft, int topLeft, int bottomRight, int topRight, ref Vector2 last, float globalBottomY = 0)
                {
                    Vector3 bottomLeftPos = vertices[bottomLeft];
                    Vector3 topLeftPos = vertices[topLeft];
                    Vector3 bottomRightPos = vertices[bottomRight];
                    Vector3 topRightPos = vertices[topRight];

                    float leftY = Mathf.Abs(globalBottomY - bottomLeftPos.y);
                    float leftHeight = Mathf.Abs(topLeftPos.y - bottomLeftPos.y);

                    float rightY = Mathf.Abs(globalBottomY - bottomRightPos.y);
                    float rightHeight = Mathf.Abs(topRightPos.y - bottomRightPos.y);

                    float xDistance = Mathf.Sqrt(
                        Mathf.Pow(bottomRightPos.x - bottomLeftPos.x, 2) +
                        Mathf.Pow(bottomRightPos.z - bottomLeftPos.z, 2)
                    );

                    uvs[bottomLeft] = new Vector2(last.x, leftY);
                    uvs[topLeft] = new Vector2(last.x, leftY + leftHeight);
                    uvs[topRight] = new Vector2(last.x + xDistance, rightY + rightHeight);
                    uvs[bottomRight] = new Vector2(last.x + xDistance, rightY);

                    last.x = uvs[bottomRight].x;
                }

            }

            List<int> AddHoles(ref Vector3[] verts, List<Vector3[]> holes)
            {
                List<Vector3> allVertices = verts.ToList();

                for (int i = 0; i < verticesOneSided.Length; i++)
                {
                    if (!InsertHoles())
                    {
                        if (i == verticesOneSided.Length - 1)
                        {
                            Debug.LogWarning("Failed to create cover mesh. Please use a simpler configuration");
                            return null;
                        }

                        Vector3 lastValue = allVertices[^1];
                        for (int j = allVertices.Count - 1; j > 0; j--)
                            allVertices[j] = allVertices[j - 1];
                        allVertices[0] = lastValue;
                    }
                    else
                        break;
                }

                List<int> triangles = ManageTriangles();
                verts = allVertices.ToArray();
                return triangles;

                bool InsertHoles()
                {
                    Stack<HoleData> holeStack = new();
                    int firstHoleIndex = 0; // Track which vertex to try when stack is empty

                    // Calculate total vertices across all holes
                    int totalHoleVertices = 0;
                    for (int i = 0; i < holes.Count; i++)
                        totalHoleVertices += holes[i].Length;

                    while (holeStack.Count != holes.Count)
                    {
                        Vector3 lastVertex = allVertices[^1];
                        List<HoleData> closestHoles = new();

                        // Build list of all unprocessed hole vertices sorted by distance
                        for (int i = 0; i < holes.Count; i++)
                        {
                            HoleData[] holeStackArray = holeStack.ToArray();
                            bool validHole = true;

                            // Check if this hole is already processed
                            for (int j = 0; j < holeStackArray.Length; j++)
                            {
                                if (holeStackArray[j].hole == i)
                                {
                                    validHole = false;
                                    break;
                                }
                            }

                            if (validHole)
                            {
                                Vector3[] holeVerts = holes[i];

                                // Add all vertices from this hole to closestHoles list
                                for (int j = 0; j < holeVerts.Length; j++)
                                {
                                    HoleData data;
                                    data.distance = Vector3.Distance(lastVertex, holeVerts[j]);
                                    data.index = j;
                                    data.hole = i;

                                    // Insert data into closestHoles list in order by distance
                                    bool found = false;
                                    for (int k = 0; k < closestHoles.Count; k++)
                                    {
                                        if (closestHoles[k].distance > data.distance)
                                        {
                                            closestHoles.Insert(k, data);
                                            found = true;
                                            break;
                                        }
                                    }
                                    if (!found)
                                        closestHoles.Add(data);
                                }
                            }
                        }

                        // Get starting index for this hole (how many vertices already tried)
                        int bestVertex = 0;
                        if (holeStack.Count > 0 && holeStack.TryPeek(out HoleData previousHole))
                        {
                            bestVertex = previousHole.index;
                        }
                        else if (holeStack.Count == 0)
                        {
                            // Use firstHoleIndex when stack is empty
                            bestVertex = firstHoleIndex;
                        }

                        // Try to find a valid connection
                        bool foundValidConnection = false;

                        while (bestVertex < closestHoles.Count)
                        {
                            HoleData closestVertex = closestHoles[bestVertex++];
                            Vector3[] currentHole = holes[closestVertex.hole];
                            int currentIndex = closestVertex.index;
                            Vector3 vertexPos = currentHole[currentIndex];

                            // Test if the edge from lastVertex to vertexPos intersects with any existing edges
                            if (!EdgeIntersects(lastVertex, vertexPos, allVertices, true) && !EdgeIntersects(lastVertex, vertexPos, currentHole.ToList(), false))
                            {
                                bool noConflicts = true;
                                for (int i = 0; i < currentHole.Length; i++)
                                {
                                    Vector3 start = currentHole[(i + currentIndex) % currentHole.Length];
                                    Vector3 end = currentHole[(i + currentIndex + 1) % currentHole.Length];

                                    if (EdgeIntersects(start, end, allVertices, true))
                                    {
                                        noConflicts = false;
                                        break;
                                    }
                                }

                                if (noConflicts)
                                {
                                    // Valid connection found - add the entire hole

                                    List<Vector3> allVerticesTemp = new(allVertices);
                                    for (int j = 0; j < currentHole.Length; j++)
                                    {
                                        Vector3 vertexToAdd = currentHole[(j + currentIndex) % currentHole.Length];
                                        allVerticesTemp.Add(vertexToAdd);
                                    }

                                    if (holes.Count - holeStack.Count > 1 || !EdgeIntersects(allVerticesTemp[^1], allVerticesTemp[0], allVerticesTemp, true))
                                    {
                                        // Add this hole to the stack with index 0 (since we successfully placed it)
                                        allVertices = allVerticesTemp;
                                        closestVertex.index = 0;
                                        holeStack.Push(closestVertex);
                                        holeOrder.Push(closestVertex.hole);
                                        foundValidConnection = true;
                                        break;
                                    }
                                }
                            }
                        }

                        // If no valid connection found, backtrack
                        if (!foundValidConnection)
                        {
                            // Keep backtracking until we find a hole with more vertices to try, or exhaust all possibilities
                            bool foundBacktrackOption = false;

                            while (!foundBacktrackOption)
                            {
                                if (holeStack.Count > 0)
                                {
                                    // Remove the most recently added hole (this one failed)
                                    HoleData failedHole = holeStack.Pop();
                                    holeOrder.Pop();

                                    // Remove all vertices that were added for this hole
                                    for (int i = 0; i < holes[failedHole.hole].Length; i++)
                                    {
                                        if (allVertices.Count > 0)
                                        {
                                            allVertices.RemoveAt(allVertices.Count - 1);
                                        }
                                    }

                                    // Now check if there's another hole on the stack to try the next vertex of
                                    if (holeStack.Count > 0)
                                    {
                                        // Get the current top of stack and increment its index
                                        HoleData currentHole = holeStack.Pop();
                                        holeOrder.Pop();
                                        currentHole.index++;

                                        // Calculate total remaining vertices from all unprocessed holes
                                        int totalRemainingVertices = 0;
                                        HoleData[] holeStackArray = holeStack.ToArray();

                                        for (int i = 0; i < holes.Count; i++)
                                        {
                                            bool isProcessed = false;
                                            for (int j = 0; j < holeStackArray.Length; j++)
                                            {
                                                if (holeStackArray[j].hole == i)
                                                {
                                                    isProcessed = true;
                                                    break;
                                                }
                                            }

                                            if (!isProcessed)
                                            {
                                                totalRemainingVertices += holes[i].Length;
                                            }
                                        }

                                        // Now check if there are more vertices to try
                                        if (currentHole.index < totalRemainingVertices)
                                        {
                                            // This hole still has vertices to try from the remaining unprocessed holes
                                            holeStack.Push(currentHole);
                                            holeOrder.Push(currentHole.hole);
                                            foundBacktrackOption = true;
                                        }
                                        // Continue the while loop to backtrack further if no more vertices
                                    }
                                    else
                                    {
                                        // Stack is now empty, increment firstHoleIndex to try next vertex
                                        firstHoleIndex++;
                                        if (firstHoleIndex < totalHoleVertices)
                                        {
                                            foundBacktrackOption = true;
                                        }
                                        else
                                        {
                                            // All possibilities exhausted
                                            return false;
                                        }
                                    }
                                }
                                else
                                {
                                    // Stack is empty, increment firstHoleIndex to try next vertex
                                    firstHoleIndex++;
                                    if (firstHoleIndex < totalHoleVertices)
                                    {
                                        foundBacktrackOption = true;
                                    }
                                    else
                                    {
                                        // All possibilities exhausted
                                        return false;
                                    }
                                }
                            }
                        }
                    }

                    return true;

                    // Edge intersection method
                    bool EdgeIntersects(Vector3 start, Vector3 end, List<Vector3> polygonVertices, bool cutEnd)
                    {
                        int modifier = 0;
                        if (cutEnd)
                            modifier = 1;


                        // Check intersection with all existing polygon edges
                        for (int i = 0; i < polygonVertices.Count - modifier; i++)
                        {
                            int nextIndex = (i + 1) % polygonVertices.Count;
                            Vector3 edgeStart = polygonVertices[i];
                            Vector3 edgeEnd = polygonVertices[nextIndex];

                            if (start != edgeStart && start != edgeEnd && end != edgeStart && end != edgeEnd && DoLinesIntersect(start, end, edgeStart, edgeEnd))
                            {
                                return true;
                            }
                        }

                        return false;
                    }

                    // Line intersection test (projects 3D points to polygon's 2D plane)
                    bool DoLinesIntersect(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
                    {
                        // Project 3D points onto the polygon's 2D plane
                        Vector2 a1 = ConvertToVector2(p1);
                        Vector2 a2 = ConvertToVector2(q1);
                        Vector2 b1 = ConvertToVector2(p2);
                        Vector2 b2 = ConvertToVector2(q2);

                        // Calculate direction vectors
                        Vector2 dir1 = a2 - a1;
                        Vector2 dir2 = b2 - b1;

                        // Calculate cross product to check if lines are parallel
                        float cross = dir1.x * dir2.y - dir1.y * dir2.x;

                        // If cross product is zero, lines are parallel
                        if (Mathf.Abs(cross) < 1e-8f)
                        {
                            return false; // Parallel lines don't intersect (or are collinear)
                        }

                        // Calculate intersection parameters
                        Vector2 diff = b1 - a1;
                        float t = (diff.x * dir2.y - diff.y * dir2.x) / cross;
                        float u = (diff.x * dir1.y - diff.y * dir1.x) / cross;

                        // Check if intersection occurs within both line segments
                        // Use small epsilon to avoid floating point precision issues
                        const float epsilon = 1e-8f;
                        bool intersects = (t >= epsilon && t <= 1.0f - epsilon) &&
                                         (u >= epsilon && u <= 1.0f - epsilon);

                        return intersects;
                    }
                }

                List<int> ManageTriangles()
                {
                    List<int> triangles = new();

                    Vector3[] polygon = new Vector3[2 + holes.Count * 2];
                    List<int> polygonIndex = new();
                    int k = 0;
                    int i = 0;

                    holeOrderReversed = holeOrder.Reverse().ToArray();
                    holeSizes = holeOrderReversed.ToList();

                    AddHoleToPolygon(ref i, ref k, verticesOneSided.Length);

                    for (int hole = 0; hole < holeOrder.Count; ++hole)
                    {
                        int currentHole = holeSizes[hole];
                        int length = holesVertices[currentHole].Length;
                        holeSizes[hole] = length;

                        AddHoleToPolygon(ref i, ref k, length);
                    }

                    List<int> t = EarClipTriangulate(polygon, Vector3.zero, null, false);

                    for (int j = 0; j < t.Count; ++j)
                        triangles.Add(polygonIndex[t[j]]);

                    return triangles;

                    void AddHoleToPolygon(ref int i, ref int k, int holeSize)
                    {
                        polygonIndex.Add(k);
                        polygon[i++] = allVertices[k];
                        k += holeSize - 1;
                        polygonIndex.Add(k);
                        polygon[i++] = allVertices[k++];
                    }
                }
            }
        }
        //Get the generated mesh of a wall
        public static Mesh GetWallMesh(Node node, bool removeSides)
        {
            /*
            //Directly set the VerticesOneSided via holeOrder/holeSizes, only run GetVertices and GetUVs 
            List<Vector2> HolePositionChanges = new();
            //Directly set the holesizes and verticesOneSided via holeOrder/holeSizes, run ManageTriangles(), then GetVertices, GetTriangles, and GetUVs
            List<Vector2> HoleAddedPoint = new();
            //Directly set the holesizes and verticesOneSided via holeOrder/holeSizes, run ManageTriangles(), then GetVertices, GetTriangles, and GetUVs
            List<Vector2> HoleRemovedPoint = new();
            //Skip wall calculations but do everything else (in verticesOneSided)
            bool holeCountChanged = node.HoleCountChanged;
            //Directly set the VerticesOneSided based on height, then run only GetVertices and GetUVs
            bool heightChanged = node.HeightChanged;
            //Directly set the VerticesOneSided based on thickness, then run only GetVertices and GetUVs
            bool thicknessChanged = node.ThicknessChanged;
            //Run all vertices and uv methods
            bool positionChanged = node.PositionChanged;
            */
            Boundary boundary = node.GetBoundary;
            Vector3[] verticesOneSided = new Vector3[4];
            List<Vector3> vertices;
            List<int> triangles = new();
            Vector2[] uvs;
            IReadOnlyList<Hole2D> holes = node.Holes;
            Stack<int> holeOrder = new();
            List<List<int>> holeTriangles = new();
            List<Vector3[]> holesVertices = new();
            List<int> holeSizes = new();

            Node next = node.GetNext();
            Node previous = node.GetPrevious();
            float thicknessThis = node.Thickness;
            float thicknessPrevious = previous.Thickness;
            Vector3 positionThis = node.transform.position;
            Vector3 positionNext = next.transform.position;
            Quaternion rotationThis = ValidateRotation(positionThis, positionNext);

            float heightThis = node.Height;
            float heightNext = next.Height;

            Transform transform = node.transform;
            Vector3 thicknessVector;
            Vector3 thicknessVectorPrevious;
            Vector3 widthVector;

            transform.rotation = rotationThis;
            thicknessVector = -thicknessThis * transform.right;

            transform.rotation = ValidateRotation(previous.transform.position, transform.position);
            thicknessVectorPrevious = -thicknessPrevious * transform.right;
            transform.rotation = rotationThis;

            widthVector = positionNext - positionThis;
            transform.rotation = Quaternion.identity;

            Vector3 bottomRight = Vector2.zero;
            Vector3 topRight = heightThis * Vector3.up;
            Vector3 topLeft = widthVector + heightNext * Vector3.up;
            Vector3 bottomLeft = widthVector;

            Vector3 vertOffsetBottom;
            Vector3 vertOffsetTop;

            Vector3 normal = CalculateNormal(bottomRight, topLeft, topRight);
            bool usingCorners = boundary.UsingCorners && !IsInwardAngleGreaterThan180(ConvertToVector2(positionNext), ConvertToVector2(positionThis), ConvertToVector2(previous.transform.position));

            GetVerticesOneSided();
            GetTrianglesOneSided();
            GetVertices();
            GetTriangles();
            GetUVs();

            Mesh mesh = new()
            {
                vertices = vertices.ToArray(),
                uv = uvs,
                subMeshCount = holeTriangles.Count + 1
            };

            mesh.SetTriangles(triangles.ToArray(), 0);
            for (int i = 0; i < holeTriangles.Count; ++i)
                mesh.SetTriangles(holeTriangles[i].ToArray(), i + 1);

            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();

            return mesh;

            void GetVerticesOneSided()
            {
                float vertOffsetBR = 0;
                float vertOffsetTR = 0;
                float vertOffsetTL = 0;
                float vertOffsetBL = 0;
                bool ceilingFlatBase = false;
                bool floorFlatBase = false;

                if (boundary.WallsToTop && boundary.UsingCeiling)
                {
                    if(boundary.GetCeiling.FlatBase)
                        ceilingFlatBase = true;
                    else
                    {
                        vertOffsetTR = boundary.GetCeiling.Thickness;
                        vertOffsetTL = boundary.GetCeiling.Thickness;
                    }
                }
                if (boundary.WallsToBottom && boundary.UsingFloor)
                {
                    if (boundary.GetFloor.FlatBase)
                        floorFlatBase = true;
                    else
                    {
                        vertOffsetBR = -boundary.GetFloor.Thickness;
                        vertOffsetBL = -boundary.GetFloor.Thickness;
                    }
                }

                if(ceilingFlatBase || floorFlatBase)
                {
                    float highestY = float.MinValue;
                    float lowestY = float.MaxValue;
                    foreach (var n in boundary.Nodes)
                    {
                        float nodeY = n.transform.localPosition.y;
                        float nodeHeight = nodeY + n.Height;

                        if (nodeHeight > highestY)
                            highestY = nodeHeight;
                        if (nodeY < lowestY)
                            lowestY = nodeY;
                    }

                    if(floorFlatBase)
                    {
                        float currentY = node.transform.localPosition.y;
                        float nextY = next.transform.localPosition.y;
                        vertOffsetBR = lowestY - currentY - boundary.GetFloor.Thickness;
                        vertOffsetBL = lowestY - nextY - boundary.GetFloor.Thickness;
                    }
                    if(ceilingFlatBase)
                    {
                        float currentHeight = node.transform.localPosition.y + heightThis;
                        float nextHeight = next.transform.localPosition.y + heightNext;
                        vertOffsetTR = highestY - currentHeight + boundary.GetCeiling.Thickness;
                        vertOffsetTL = highestY - nextHeight + boundary.GetCeiling.Thickness;
                    }
                }

                vertOffsetBottom = vertOffsetBR * Vector3.up;
                vertOffsetTop = vertOffsetTR * Vector3.up;

                verticesOneSided[0] = bottomRight + vertOffsetBottom;
                verticesOneSided[1] = topRight + vertOffsetTop;
                verticesOneSided[2] = topLeft + vertOffsetTL * Vector3.up;
                verticesOneSided[3] = bottomLeft + vertOffsetBL * Vector3.up;

                Vector2 widthVectorNormalisedXY = (ConvertToVector2(positionNext) - ConvertToVector2(positionThis)).normalized;

                for (int i = 0; i < holes.Count; ++i)
                {
                    IReadOnlyList<Vector2> points = holes[i].Points;
                    Vector2 offset = holes[i].Offset;

                    Vector3[] holeVerts = new Vector3[points.Count];
                    bool valid = true;

                    for (int k = 0; k < points.Count; k++)
                    {
                        Vector2 vert = points[k] + offset;
                        Vector2 xz = vert.x * widthVectorNormalisedXY;
                        holeVerts[k] = new Vector3(xz.x, vert.y, xz.y);

                        if (!IsPointInsidePolygon(holeVerts[k], verticesOneSided, false))
                        {
                            valid = false;
                            break;
                        }
                    }

                    if (valid) holesVertices.Add(holeVerts);
                }
            }

            void GetTrianglesOneSided()
            {
                List<int> triangleFill = null;

                if (holesVertices.Count > 0)
                    triangleFill = AddHoles(ref verticesOneSided, holesVertices);

                if (triangleFill == null)
                {
                    triangles.Add(0, 2, 1);
                    triangles.Add(0, 3, 2);
                    holesVertices.Clear();
                }
                else
                    triangles = EarClipTriangulate(verticesOneSided, normal, triangleFill, false);
            }

            void GetVertices()
            {
                int doubleVerts = verticesOneSided.Length * 2;
                vertices = new List<Vector3>(doubleVerts * 3);

                for (int i = 0; i < doubleVerts; ++i)
                    vertices.Add(verticesOneSided[i % verticesOneSided.Length]);

                for (int i = verticesOneSided.Length; i < doubleVerts; ++i)
                    vertices[i] += thicknessVector;

                for (int i = doubleVerts; i < vertices.Capacity; ++i)
                    vertices.Add(vertices[i % doubleVerts]);

                
                if(usingCorners)
                {
                    int startingIndex = vertices.Count;

                    vertices.Add(vertOffsetBottom);
                    vertices.Add(thicknessVector + vertOffsetBottom);
                    vertices.Add(thicknessVector + topRight + vertOffsetTop);
                    vertices.Add(topRight + vertOffsetTop);
                    vertices.Add(thicknessVectorPrevious + vertOffsetBottom);
                    vertices.Add(thicknessVectorPrevious + topRight + vertOffsetTop);
                    vertices.Add(vertices[startingIndex]);
                    vertices.Add(vertices[startingIndex + 1]);
                    vertices.Add(vertices[startingIndex + 2]);
                    vertices.Add(vertices[startingIndex + 3]);
                    vertices.Add(vertices[startingIndex + 4]);
                    vertices.Add(vertices[startingIndex + 5]);
                }
            }

            void GetTriangles()
            {
                int trianglesOneSide = triangles.Count;
                int layer = verticesOneSided.Length;

                for (int i = trianglesOneSide; i < trianglesOneSide * 2; ++i)
                    triangles.Add(triangles[trianglesOneSide * 2 - i - 1] + verticesOneSided.Length);

                if (holesVertices.Count > 0)
                {
                    int set = layer * 2;
                    int section = set * 2;

                    triangles.Add(section + 1, section + 2, section + layer + 2);
                    triangles.Add(section + 1, section + layer + 2, section + layer + 1);

                    triangles.Add(section, section + layer, section + layer + 3);
                    triangles.Add(section, section + layer + 3, section + 3);

                    if (!removeSides && !usingCorners)
                    {

                        triangles.Add(set, set + layer + 1, set + layer);
                        triangles.Add(set, set + 1, set + layer + 1);

                        triangles.Add(set + 3, set + layer + 2, set + 2);
                        triangles.Add(set + 3, set + layer + 3, set + layer + 2);
                    }

                    int currentVertex = 0;
                    int currentHole = 0;
                    int holeStart = 4;

                    int[] holeOrderReversed = holeOrder.ToArray();
                    Array.Reverse(holeOrderReversed);

                    for (int i = 0; i < holeOrderReversed.Length; ++i)
                        holeTriangles.Add(new());

                    for (int i = 4; i < layer; ++i)
                    {
                        int next = i + 1;

                        if ((next - holeStart) % holeSizes[currentHole] == 0)
                            next -= holeSizes[currentHole];

                        holeTriangles[holeOrderReversed[currentHole]].Add(i + set, layer + next + section, layer + i + set);
                        holeTriangles[holeOrderReversed[currentHole]].Add(i + set, next + section, layer + next + section);

                        if (++currentVertex >= holeSizes[currentHole])
                        {
                            currentVertex = 0;
                            ++currentHole;
                            holeStart = i + 1;
                        }
                    }
                }
                else
                {
                    triangles.Add(17, 18, 22);
                    triangles.Add(17, 22, 21);

                    triangles.Add(16, 20, 23);
                    triangles.Add(16, 23, 19);

                    if (!removeSides && !usingCorners)
                    {
                        triangles.Add(8, 13, 12);
                        triangles.Add(8, 9, 13);

                        triangles.Add(11, 14, 10);
                        triangles.Add(11, 15, 14);
                    }
                }

                if(usingCorners)
                {
                    int startingVertex = vertices.Count - 12;
                    triangles.Add(startingVertex + 4);
                    triangles.Add(startingVertex + 2);
                    triangles.Add(startingVertex + 1);
                    triangles.Add(startingVertex + 4);
                    triangles.Add(startingVertex + 5);
                    triangles.Add(startingVertex + 2);
                    triangles.Add(startingVertex + 8);
                    triangles.Add(startingVertex + 11);
                    triangles.Add(startingVertex + 9);
                    triangles.Add(startingVertex + 6);
                    triangles.Add(startingVertex + 10);
                    triangles.Add(startingVertex + 7);
                }
            }

            void GetUVs()
            {
                uvs = new Vector2[vertices.Count];
                int layer = verticesOneSided.Length;
                int set = layer * 2;
                int section = set * 2;

                for (int i = 0; i < layer; ++i)
                    uvs[i] = new Vector2(new Vector2(vertices[i].x, vertices[i].z).magnitude, vertices[i].y);

                for (int i = 0; i < layer; ++i)
                    uvs[i + layer] = uvs[i];

                if (holesVertices.Count > 0)
                {
                    float currentY = 0;

                    for (int i = 0; i < 4; ++i)
                    {
                        int bottomLeft, topLeft, bottomRight, topRight;

                        if (i % 2 == 0)
                        {
                            bottomLeft = set + i;
                            topLeft = set + i + 1;
                            bottomRight = set + i + layer;
                            topRight = set + i + layer + 1;
                        }
                        else
                        {
                            if (i == 3)
                            {
                                topLeft = section;
                                topRight = section + layer;
                            }
                            else
                            {
                                topLeft = section + i + 1;
                                topRight = section + i + layer + 1;
                            }


                            bottomLeft = section + i;
                            bottomRight = section + i + layer;
                        }

                        currentY = SetUVs(bottomLeft, topLeft, bottomRight, topRight, currentY);
                    }

                    currentY = 0;
                    int currentVertex = 0;
                    int currentHole = 0;
                    int holeStart = 4;

                    for (int i = 4; i < layer; ++i)
                    {
                        int next = i + 1;
                        if ((next - holeStart) % holeSizes[currentHole] == 0)
                            next -= holeSizes[currentHole];

                        int bottomLeft, topLeft, bottomRight, topRight;

                        bottomLeft = i + set;
                        topLeft = next + section;
                        bottomRight = i + layer + set;
                        topRight = layer + next + section;

                        currentY = SetUVs(bottomLeft, topLeft, bottomRight, topRight, currentY);

                        if (++currentVertex >= holeSizes[currentHole])
                        {
                            currentVertex = 0;
                            ++currentHole;
                            holeStart = i + 1;
                            currentY = 0;
                        }
                    }
                }
                else
                {
                    float currentY = 0;
                    currentY = SetUVs(8, 9, 12, 13, currentY);
                    currentY = SetUVs(17, 18, 21, 22, currentY);
                    currentY = SetUVs(10, 11, 14, 15, currentY);
                    SetUVs(19, 16, 23, 20, currentY);
                }

                if(usingCorners)
                {
                    int startingVertex = vertices.Count - 12;

                    SetUVs(startingVertex + 4, startingVertex + 5, startingVertex + 1, startingVertex + 2);
                    SetUVsTriangle(startingVertex + 11, startingVertex + 8, startingVertex + 9);
                    uvs[startingVertex + 7] = uvs[startingVertex + 8];
                    uvs[startingVertex + 10] = uvs[startingVertex + 11];
                    uvs[startingVertex + 6] = uvs[startingVertex + 9];
                }
                
                float SetUVs(int bottomLeft, int topLeft, int bottomRight, int topRight, float currentY = 0)
                {
                    Vector3 bottomLeftPos = vertices[bottomLeft];
                    Vector3 topLeftPos = vertices[topLeft];
                    Vector3 bottomRightPos = vertices[bottomRight];

                    float height = Vector3.Distance(bottomLeftPos, topLeftPos);
                    float width = Vector3.Distance(bottomLeftPos, bottomRightPos);

                    uvs[bottomLeft] = new Vector2(0, currentY);
                    uvs[topLeft] = new Vector2(0, currentY + height);
                    uvs[topRight] = new Vector2(width, currentY + height);
                    uvs[bottomRight] = new Vector2(width, currentY);

                    return currentY + height;
                }

                float SetUVsTriangle(int bottomLeft, int bottomRight, int tip, float currentY = 0)
                {
                    Vector3 bottomLeftPos = vertices[bottomLeft];
                    Vector3 bottomRightPos = vertices[bottomRight];
                    Vector3 tipPos = vertices[tip];

                    Vector3 intersection = TryFindLineIntersection(bottomLeftPos, bottomRightPos, tipPos);

                    float height = Vector3.Distance(intersection, tipPos);
                    float width = Vector3.Distance(bottomLeftPos, bottomRightPos);
                    float tipWidth = Vector3.Distance(bottomLeftPos, intersection);

                    if (IsBeforeA(bottomLeftPos, bottomRightPos, intersection))
                        tipWidth *= -1;

                    uvs[bottomLeft] = new Vector2(0, currentY);
                    uvs[bottomRight] = new Vector2(width, currentY);
                    uvs[tip] = new Vector2(tipWidth, currentY + height);

                    return currentY + height;

                    static Vector3 TryFindLineIntersection(Vector3 a, Vector3 b, Vector3 c)
                    {
                        float m1 = (a.z - b.z) / (a.x - b.x);
                        float m2 = (b.x - a.x) / (a.z - b.z);

                        if (Math.Abs(m1 - m2) < 1e-10)
                            return Vector3.zero;

                        float x = (m1 * a.x - m2 * c.x + c.z - a.z) / (m1 - m2);
                        float z = m1 * (x - a.x) + a.z;

                        return new Vector3(x, a.y, z);
                    }

                     static bool IsBeforeA(Vector3 A, Vector3 B, Vector3 I)
                    {
                        float ABx = B.x - A.x;
                        float ABz = B.z - A.z;
                        float AIx = I.x - A.x;
                        float AIz = I.z - A.z;

                        float dot = ABx * AIx + ABz * AIz;

                        return dot < 0;
                    }
                }
            }

            List<int> AddHoles(ref Vector3[] verts, List<Vector3[]> holes)
            {
                List<Vector3> allVertices = verts.ToList();

                for (int i = 0; i < 4; i++)
                {
                    if (!InsertHoles())
                    {
                        Vector3 lastValue = allVertices[^1];
                        for (int j = allVertices.Count - 1; j > 0; j--)
                        {
                            allVertices[j] = allVertices[j - 1];
                        }
                        allVertices[0] = lastValue;

                        if (i == 3)
                            return null;
                    }
                    else
                        break;
                }

                List<int> triangles = ManageTriangles();
                verts = allVertices.ToArray();
                return triangles;

                bool InsertHoles()
                {
                    Stack<HoleData> holeStack = new();
                    int firstHoleIndex = 0; // Track which vertex to try when stack is empty

                    // Calculate total vertices across all holes
                    int totalHoleVertices = 0;
                    for (int i = 0; i < holes.Count; i++)
                        totalHoleVertices += holes[i].Length;

                    while (holeStack.Count != holes.Count)
                    {
                        Vector3 lastVertex = allVertices[^1];
                        List<HoleData> closestHoles = new();

                        // Build list of all unprocessed hole vertices sorted by distance
                        for (int i = 0; i < holes.Count; i++)
                        {
                            HoleData[] holeStackArray = holeStack.ToArray();
                            bool validHole = true;

                            // Check if this hole is already processed
                            for (int j = 0; j < holeStackArray.Length; j++)
                            {
                                if (holeStackArray[j].hole == i)
                                {
                                    validHole = false;
                                    break;
                                }
                            }

                            if (validHole)
                            {
                                Vector3[] holeVerts = holes[i];

                                // Add all vertices from this hole to closestHoles list
                                for (int j = 0; j < holeVerts.Length; j++)
                                {
                                    HoleData data;
                                    data.distance = Vector3.Distance(lastVertex, holeVerts[j]);
                                    data.index = j;
                                    data.hole = i;

                                    // Insert data into closestHoles list in order by distance
                                    bool found = false;
                                    for (int k = 0; k < closestHoles.Count; k++)
                                    {
                                        if (closestHoles[k].distance > data.distance)
                                        {
                                            closestHoles.Insert(k, data);
                                            found = true;
                                            break;
                                        }
                                    }
                                    if (!found)
                                        closestHoles.Add(data);
                                }
                            }
                        }

                        // Get starting index for this hole (how many vertices already tried)
                        int bestVertex = 0;
                        if (holeStack.Count > 0 && holeStack.TryPeek(out HoleData previousHole))
                        {
                            bestVertex = previousHole.index;
                        }
                        else if (holeStack.Count == 0)
                        {
                            // Use firstHoleIndex when stack is empty
                            bestVertex = firstHoleIndex;
                        }

                        // Try to find a valid connection
                        bool foundValidConnection = false;

                        while (bestVertex < closestHoles.Count)
                        {
                            HoleData closestVertex = closestHoles[bestVertex++];
                            Vector3[] currentHole = holes[closestVertex.hole];
                            int currentIndex = closestVertex.index;
                            Vector3 vertexPos = currentHole[currentIndex];

                            // Test if the edge from lastVertex to vertexPos intersects with any existing edges
                            if (!EdgeIntersects(lastVertex, vertexPos, allVertices, true) && !EdgeIntersects(lastVertex, vertexPos, currentHole.ToList(), false))
                            {
                                bool noConflicts = true;
                                for (int i = 0; i < currentHole.Length; i++)
                                {
                                    Vector3 start = currentHole[(i + currentIndex) % currentHole.Length];
                                    Vector3 end = currentHole[(i + currentIndex + 1) % currentHole.Length];

                                    if (EdgeIntersects(start, end, allVertices, true))
                                    {
                                        noConflicts = false;
                                        break;
                                    }
                                }

                                if (noConflicts)
                                {
                                    // Valid connection found - add the entire hole

                                    List<Vector3> allVerticesTemp = new(allVertices);
                                    for (int j = 0; j < currentHole.Length; j++)
                                    {
                                        Vector3 vertexToAdd = currentHole[(j + currentIndex) % currentHole.Length];
                                        allVerticesTemp.Add(vertexToAdd);
                                    }

                                    if (holes.Count - holeStack.Count > 1 || !EdgeIntersects(allVerticesTemp[^1], allVerticesTemp[0], allVerticesTemp, true))
                                    {
                                        // Add this hole to the stack with index 0 (since we successfully placed it)
                                        allVertices = allVerticesTemp;
                                        closestVertex.index = 0;
                                        holeStack.Push(closestVertex);
                                        holeOrder.Push(closestVertex.hole);
                                        foundValidConnection = true;
                                        break;
                                    }
                                }
                            }
                        }

                        // If no valid connection found, backtrack
                        if (!foundValidConnection)
                        {
                            // Keep backtracking until we find a hole with more vertices to try, or exhaust all possibilities
                            bool foundBacktrackOption = false;

                            while (!foundBacktrackOption)
                            {
                                if (holeStack.Count > 0)
                                {
                                    // Remove the most recently added hole (this one failed)
                                    HoleData failedHole = holeStack.Pop();
                                    holeOrder.Pop();

                                    // Remove all vertices that were added for this hole
                                    for (int i = 0; i < holes[failedHole.hole].Length; i++)
                                    {
                                        if (allVertices.Count > 0)
                                        {
                                            allVertices.RemoveAt(allVertices.Count - 1);
                                        }
                                    }

                                    // Now check if there's another hole on the stack to try the next vertex of
                                    if (holeStack.Count > 0)
                                    {
                                        // Get the current top of stack and increment its index
                                        HoleData currentHole = holeStack.Pop();
                                        holeOrder.Pop();
                                        currentHole.index++;

                                        // Calculate total remaining vertices from all unprocessed holes
                                        int totalRemainingVertices = 0;
                                        HoleData[] holeStackArray = holeStack.ToArray();

                                        for (int i = 0; i < holes.Count; i++)
                                        {
                                            bool isProcessed = false;
                                            for (int j = 0; j < holeStackArray.Length; j++)
                                            {
                                                if (holeStackArray[j].hole == i)
                                                {
                                                    isProcessed = true;
                                                    break;
                                                }
                                            }

                                            if (!isProcessed)
                                            {
                                                totalRemainingVertices += holes[i].Length;
                                            }
                                        }

                                        // Now check if there are more vertices to try
                                        if (currentHole.index < totalRemainingVertices)
                                        {
                                            // This hole still has vertices to try from the remaining unprocessed holes
                                            holeStack.Push(currentHole);
                                            holeOrder.Push(currentHole.hole);
                                            foundBacktrackOption = true;
                                        }
                                        // Continue the while loop to backtrack further if no more vertices
                                    }
                                    else
                                    {
                                        // Stack is now empty, increment firstHoleIndex to try next vertex
                                        firstHoleIndex++;
                                        if (firstHoleIndex < totalHoleVertices)
                                        {
                                            foundBacktrackOption = true;
                                        }
                                        else
                                        {
                                            // All possibilities exhausted
                                            return false;
                                        }
                                    }
                                }
                                else
                                {
                                    // Stack is empty, increment firstHoleIndex to try next vertex
                                    firstHoleIndex++;
                                    if (firstHoleIndex < totalHoleVertices)
                                    {
                                        foundBacktrackOption = true;
                                    }
                                    else
                                    {
                                        // All possibilities exhausted
                                        return false;
                                    }
                                }
                            }
                        }
                    }

                    return true;

                    // Edge intersection method
                    bool EdgeIntersects(Vector3 start, Vector3 end, List<Vector3> polygonVertices, bool cutEnd)
                    {
                        int modifier = 0;
                        if (cutEnd)
                            modifier = 1;


                        // Check intersection with all existing polygon edges
                        for (int i = 0; i < polygonVertices.Count - modifier; i++)
                        {
                            int nextIndex = (i + 1) % polygonVertices.Count;
                            Vector3 edgeStart = polygonVertices[i];
                            Vector3 edgeEnd = polygonVertices[nextIndex];

                            if (start != edgeStart && start != edgeEnd && end != edgeStart && end != edgeEnd && DoLinesIntersect(start, end, edgeStart, edgeEnd))
                            {
                                return true;
                            }
                        }

                        return false;
                    }

                    // Line intersection test (projects 3D points to polygon's 2D plane)
                    bool DoLinesIntersect(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
                    {
                        // Project 3D points onto the polygon's 2D plane
                        Vector2 a1 = ProjectTo2D(p1, normal);
                        Vector2 a2 = ProjectTo2D(q1, normal);
                        Vector2 b1 = ProjectTo2D(p2, normal);
                        Vector2 b2 = ProjectTo2D(q2, normal);

                        // Calculate direction vectors
                        Vector2 dir1 = a2 - a1;
                        Vector2 dir2 = b2 - b1;

                        // Calculate cross product to check if lines are parallel
                        float cross = dir1.x * dir2.y - dir1.y * dir2.x;

                        // If cross product is zero, lines are parallel
                        if (Mathf.Abs(cross) < 1e-8f)
                        {
                            return false; // Parallel lines don't intersect (or are collinear)
                        }

                        // Calculate intersection parameters
                        Vector2 diff = b1 - a1;
                        float t = (diff.x * dir2.y - diff.y * dir2.x) / cross;
                        float u = (diff.x * dir1.y - diff.y * dir1.x) / cross;

                        // Check if intersection occurs within both line segments
                        // Use small epsilon to avoid floating point precision issues
                        const float epsilon = 1e-8f;
                        bool intersects = (t >= epsilon && t <= 1.0f - epsilon) &&
                                         (u >= epsilon && u <= 1.0f - epsilon);

                        return intersects;
                    }

                    // Project 3D point onto 2D plane defined by the polygon's normal
                    Vector2 ProjectTo2D(Vector3 point, Vector3 planeNormal)
                    {
                        // Create orthonormal basis for the plane
                        Vector3 up = Vector3.up;

                        // If normal is too close to up vector, use forward instead
                        if (Vector3.Dot(planeNormal, up) > 0.9f)
                            up = Vector3.forward;

                        // Create two orthogonal vectors in the plane
                        Vector3 u = Vector3.Cross(planeNormal, up).normalized;
                        Vector3 v = Vector3.Cross(planeNormal, u).normalized;

                        // Project the point onto these basis vectors
                        return new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v));
                    }
                }

                List<int> ManageTriangles()
                {
                    List<int> triangles = new();

                    Vector3[] polygon = new Vector3[2 + holes.Count * 2];
                    List<int> polygonIndex = new();
                    int k = 0;
                    int i = 0;

                    holeSizes = holeOrder.ToList();
                    holeSizes.Reverse();

                    AddHoleToPolygon(ref i, ref k, 4);

                    for (int hole = 0; hole < holeOrder.Count; ++hole)
                    {
                        int currentHole = holeSizes[hole];
                        int length = holesVertices[currentHole].Length;
                        holeSizes[hole] = length;

                        AddHoleToPolygon(ref i, ref k, length);
                    }

                    List<int> t = EarClipTriangulate(polygon, normal, null, false);
                    for (int j = 0; j < t.Count; ++j)
                        triangles.Add(polygonIndex[t[j]]);

                    return triangles;

                    void AddHoleToPolygon(ref int i, ref int k, int holeSize)
                    {
                        polygonIndex.Add(k);
                        polygon[i++] = allVertices[k];
                        k += holeSize - 1;
                        polygonIndex.Add(k);
                        polygon[i++] = allVertices[k++];
                    }
                }
            }

            static Vector3 CalculateNormal(Vector3 v0, Vector3 v1, Vector3 v2)
            {
                Vector3 v3 = v1 - v0;
                Vector3 v4 = v2 - v0;
                return Vector3.Cross(v3, v4).normalized;
            }
        }
        //Get the generated boxcollider of a node
        public static bool IsValidCollisionMesh(Vector3[] vertices, int[] triangles)
        {
            // Check 1: Triangles referencing out of bound vertices
            if (vertices == null || triangles == null)
                return false;

            for (int i = 0; i < triangles.Length; i++)
            {
                if (triangles[i] < 0 || triangles[i] >= vertices.Length)
                    return false;
            }

            // Check 2: Must have at least one non-degenerate triangle
            bool hasNonDegenerateTriangle = false;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (i + 2 >= triangles.Length) break; // Safety check

                Vector3 v1 = vertices[triangles[i]];
                Vector3 v2 = vertices[triangles[i + 1]];
                Vector3 v3 = vertices[triangles[i + 2]];

                // Check if triangle is non-degenerate (has area > 0)
                Vector3 cross = Vector3.Cross(v2 - v1, v3 - v1);
                if (cross.sqrMagnitude > Mathf.Epsilon * Mathf.Epsilon)
                {
                    hasNonDegenerateTriangle = true;
                    break; // Found one, that's enough
                }
            }

            return hasNonDegenerateTriangle;
        }
        //Does triangulation algorithm with a predefined triangle list
        public static List<int> EarClipTriangulate(Vector3[] verts, Vector3 normal, List<int> indices = null, bool floor = false)
        {
            indices ??= new List<int>();

            if (!floor)
            {
                // Rotate all vertices to lay the polygon flat on the XZ plane
                verts = RotateToXZPlane(verts, normal);
            }

            // Convert to 2D by removing Y component
            List<Vector2> flatVertices = verts.Select(v => new Vector2(v.x, v.z)).ToList();

            int n = flatVertices.Count;
            if (n < 3)
                return indices;

            int[] V = new int[n];
            if (Area() > 0)
            {
                for (int v = 0; v < n; v++)
                    V[v] = v;
            }
            else
            {
                for (int v = 0; v < n; v++)
                    V[v] = (n - 1) - v;
            }

            int nv = n;
            int count = 2 * nv;

            while (nv > 2)
            {
                if ((count--) <= 0)
                    return indices;

                // Create lists for different quality levels
                List<(int u, int v, int w, float perimeter)> allChecksPassed = new();
                List<(int u, int v, int w, float perimeter)> orientMidpointVertexPassed = new();
                List<(int u, int v, int w, float perimeter)> orientVertexPassed = new();
                List<(int u, int v, int w, float perimeter)> orientationPassed = new();
                List<(int u, int v, int w, float perimeter)> allTriangles = new();

                for (int i = 0; i < nv; i++)
                {
                    int u = i;
                    int v = (i + 1) % nv;
                    int w = (i + 2) % nv;

                    Vector3 A = verts[V[u]];
                    Vector3 B = verts[V[v]];
                    Vector3 C = verts[V[w]];
                    float perimeter = Vector3.Distance(A, B) + Vector3.Distance(B, C) + Vector3.Distance(C, A);

                    // Get individual check results
                    bool orientationPass, convexityPass, midpointPass, vertexPass;
                    Snip(ref verts, u, v, w, nv, V, out orientationPass, out convexityPass, out midpointPass, out vertexPass);

                    var triangle = (u, v, w, perimeter);
                    allTriangles.Add(triangle);

                    if (orientationPass && convexityPass && midpointPass && vertexPass)
                    {
                        allChecksPassed.Add(triangle);
                    }
                    else if (orientationPass && midpointPass && vertexPass)
                    {
                        orientMidpointVertexPassed.Add(triangle);
                    }
                    else if (orientationPass && vertexPass)
                    {
                        orientVertexPassed.Add(triangle);
                    }
                    else if (orientationPass)
                    {
                        orientationPassed.Add(triangle);
                    }
                }

                // Select the best available list in order of preference
                List<(int u, int v, int w, float perimeter)> selectedList = null;

                if (allChecksPassed.Count > 0)
                    selectedList = allChecksPassed;
                else if (orientMidpointVertexPassed.Count > 0)
                    selectedList = orientMidpointVertexPassed;
                else if (orientVertexPassed.Count > 0)
                    selectedList = orientVertexPassed;
                else if (orientationPassed.Count > 0)
                    selectedList = orientationPassed;
                else
                    selectedList = allTriangles;

                // Select the triangle with the smallest perimeter from the chosen list
                var (bestU, bestV, bestW, _) = selectedList.OrderBy(t => t.perimeter).First();

                indices.Add(V[bestU]);
                indices.Add(V[bestW]);
                indices.Add(V[bestV]);

                for (int s = bestV, t = bestV + 1; t < nv; s++, t++)
                    V[s] = V[t];
                nv--;
                count = 2 * nv;
            }

            return indices;

            float Area()
            {
                float A = 0.0f;
                for (int p = n - 1, q = 0; q < n; p = q++)
                {
                    Vector2 pVal = flatVertices[p];
                    Vector2 qVal = flatVertices[q];
                    A += pVal.x * qVal.y - qVal.x * pVal.y;
                }
                return (A * 0.5f);
            }

            void Snip(ref Vector3[] verts, int u, int v, int w, int nv, int[] V, out bool orientationPass, out bool convexityPass, out bool midpointPass, out bool vertexPass)
            {
                Vector3 A = verts[V[u]];
                Vector3 B = verts[V[v]];
                Vector3 C = verts[V[w]];

                // Initialize all checks to false
                orientationPass = false;
                convexityPass = false;
                midpointPass = false;
                vertexPass = false;

                // Check orientation (counter-clockwise)
                float sum = 0f;
                sum += A.x * B.z - B.x * A.z;
                sum += B.x * C.z - C.x * B.z;
                sum += C.x * A.z - A.x * C.z;

                orientationPass = sum >= 0f;

                // Check convexity in three planes
                bool isConvexXZ = ((B.x - A.x) * (C.z - A.z)) - ((B.z - A.z) * (C.x - A.x)) > Mathf.Epsilon;
                bool isConvexXY = ((B.x - A.x) * (C.y - A.y)) - ((B.y - A.y) * (C.x - A.x)) > Mathf.Epsilon;
                bool isConvexZY = ((B.z - A.z) * (C.y - A.y)) - ((B.y - A.y) * (C.z - A.z)) > Mathf.Epsilon;

                convexityPass = isConvexXZ || isConvexXY || isConvexZY;

                // Check if midpoint is inside polygon
                midpointPass = IsPointInsidePolygon((A + B + C) / 3, verts, true);

                // Check if no other vertex lies inside the triangle
                vertexPass = true;
                for (int p = 0; p < nv; p++)
                {
                    if (p == u || p == v || p == w)
                        continue;
                    Vector3 P = verts[V[p]];
                    if (InsideTriangle(A, B, C, P))
                    {
                        vertexPass = false;
                        break;
                    }
                }
            }

            static bool InsideTriangle(Vector3 A, Vector3 B, Vector3 C, Vector3 P)
            {
                Vector3 cross1 = Vector3.Cross(B - A, P - A);
                Vector3 cross2 = Vector3.Cross(C - B, P - B);
                Vector3 cross3 = Vector3.Cross(A - C, P - C);
                return Vector3.Dot(cross1, cross2) >= 0 && Vector3.Dot(cross2, cross3) >= 0 && Vector3.Dot(cross3, cross1) >= 0;
            }

            static Vector3[] RotateToXZPlane(Vector3[] vertices, Vector3 polygonNormal)
            {
                // If already on XZ plane (normal is up), no rotation needed
                if (Vector3.Dot(polygonNormal, Vector3.up) > 0.999f)
                    return vertices;

                // Calculate rotation to align polygon normal with Vector3.up (Y-axis)
                Vector3 rotationAxis = Vector3.Cross(polygonNormal, Vector3.up).normalized;
                float rotationAngle = Mathf.Acos(Vector3.Dot(polygonNormal, Vector3.up));

                // Create rotation quaternion
                Quaternion rotation = Quaternion.AngleAxis(rotationAngle * Mathf.Rad2Deg, rotationAxis);

                // Rotate all vertices
                Vector3[] rotatedVertices = new Vector3[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    rotatedVertices[i] = rotation * vertices[i];
                }

                return rotatedVertices;
            }
        }
        public static Mesh GetPlaneMesh(Cover cover, bool includeHoles)
        {
            Mesh mesh = cover.GetMesh();
            if (!mesh)
                return null;

            int nodeCount = cover.GetBoundary.Nodes.Count;

            Vector3[] originalVertices = mesh.vertices;
            int[] originalTriangles = mesh.triangles;
            Vector3 offset = cover.transform.position;

            int vertCount = nodeCount;

            for (int i = 0; i < cover.HoleSizesCache.Count; ++i)
                vertCount += cover.HoleSizesCache[i];

            Vector3[] newVertices = new Vector3[vertCount];
            List<int> newTriangles = new();

            for (int i = 0; i < newVertices.Length; ++i)
                newVertices[i] = originalVertices[i] + offset;

            for (int i = 0; originalTriangles[i] < vertCount; ++i)
                newTriangles.Add(originalTriangles[i]);

            if (includeHoles && cover.HoleSizesCache != null)
            {
                int currentIndex = nodeCount;
                for (int currentHole = 0; currentHole < cover.HoleSizesCache.Count;++currentHole)
                {
                    Vector3[] holeVerts = new Vector3[cover.HoleSizesCache[currentHole]];
                    int startingIndex = currentIndex;

                    for (int i = 0; i < cover.HoleSizesCache[currentHole]; i++)
                        holeVerts[i] = originalVertices[currentIndex++];

                    List<int> holeFill = EarClipTriangulate(holeVerts, Vector3.zero);
                    for (int i = 0; i < holeFill.Count; ++i)
                        holeFill[i] += startingIndex;

                    newTriangles.AddRange(holeFill);
                }
            }

            Mesh newMesh = new()
            {
                vertices = newVertices,
                triangles = newTriangles.ToArray()
            };

            return newMesh;
        }
    }
}