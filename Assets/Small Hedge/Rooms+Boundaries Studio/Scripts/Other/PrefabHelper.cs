//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Helper class for managing prefabs
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SmallHedge.Boundaries.MathHelper;

namespace SmallHedge.Boundaries
{
    public static class PrefabHelper
    {
        //Display the list of prefab positions
        public static List<PrefabData> GetPrefabPositions(Boundary boundary)
        {
            Transform nodeManager = boundary.GetNodeManager;
            LinkedList<Vector3[]> positions = new();

            //Get node positions based on settings WORKING
            for (int i = 0; i < nodeManager.childCount; ++i)
            {
                if (nodeManager.GetChild(i).TryGetComponent(out Node node))
                {
                    Vector3[] position = new Vector3[2];
                    float height = node.Height;

                    if (boundary.PrefabSpawn == Spawn.BOTTOM)
                    {
                        position[0] = node.transform.position;
                        position[1] = node.transform.position + height * Vector3.up;
                    }
                    else
                    {
                        position[0] = node.transform.position + height * Vector3.up;
                        position[1] = node.transform.position;
                    }

                    positions.AddLast(position);
                }
            }

            List<PrefabData> spawnPoints = new();
            int currentID = 0;
            float spawnDistance = 0;
            float nodeDistance = 0;
            UpdateSpawnable(ref currentID, ref spawnDistance);
            LinkedListNode<Vector3[]> currentNode = positions.First;

            while (currentNode != null)
            {
                Vector3 currentPosition = currentNode.Value[0];
                Vector3 nextPosition = GetNext(currentNode).Value[0];
                float spawnRotation = ValidateRotation(currentPosition, nextPosition).eulerAngles.y + 90;
                float edgeDistance = Vector3.Distance(currentPosition, nextPosition);
                Vector3 spawnPosition = currentPosition;

                if (boundary.SpawnAtNodes)
                {
                    AddNewPrefab();
                }
                else
                {
                    // While we can fit a prefab within the current edge
                    while (nodeDistance + edgeDistance >= spawnDistance)
                    {
                        float remainingDistance = spawnDistance - nodeDistance;
                        spawnPosition = Interpolate(spawnPosition, nextPosition, remainingDistance);
                        AddNewPrefab();

                        //currentPosition = spawnPosition; // Start interpolation from the last spawn
                        edgeDistance = Vector3.Distance(spawnPosition, nextPosition); // Recalculate remaining edge distance
                        nodeDistance = 0; // Reset accumulated distance

                        // Update state for the next spawn
                        UpdateSpawnable(ref currentID, ref spawnDistance);
                    }

                    // Accumulate unused distance if no spawn occurred
                    nodeDistance += edgeDistance;
                }

                currentNode = currentNode.Next;

                void AddNewPrefab()
                {
                    // Interpolate to find the spawn position
                    PrefabData prefabData = new()
                    {
                        position = spawnPosition,
                        rotation = spawnRotation,
                        id = currentID
                    };

                    if (boundary.UsingRaycasts)
                    {
                        Vector3 rayDirection;
                        if (boundary.PrefabSpawn == Spawn.BOTTOM)
                            rayDirection = Vector3.down;
                        else
                            rayDirection = Vector3.up;

                        Vector3 secondaryPosition = currentNode.Value[1];
                        Vector3 secondaryNextPosition = GetNext(currentNode).Value[1];
                        Vector3 secondaryInterpolatedPosition = GetSecondaryInterpolation(currentPosition, nextPosition, secondaryPosition, secondaryNextPosition, prefabData.position) + rayDirection * boundary.RaycastOffset;
                        float raycastDistance = Mathf.Abs(spawnPosition.y - secondaryInterpolatedPosition.y) * boundary.RaycastDistanceMultiplier;

                        if (SendRaycast(secondaryInterpolatedPosition, rayDirection, out RaycastHit hit, raycastDistance))
                            prefabData.position = hit.point;
                        else
                            prefabData.position = secondaryInterpolatedPosition + raycastDistance * rayDirection;

                        Vector3 GetSecondaryInterpolation(Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4, Vector3 interpolatedPosition)
                        {
                            float t = Vector3.Distance(interpolatedPosition, p1) / Vector3.Distance(p2, p1);
                            // Find corresponding point on line (p3, p4)
                            return p3 + t * (p4 - p3);
                        }
                    }

                    spawnPoints.Add(prefabData);
                }
            }

            return spawnPoints;

            LinkedListNode<Vector3[]> GetNext(LinkedListNode<Vector3[]> node)
            {
                return node.Next ?? positions.First;
            }

            void UpdateSpawnable(ref int currentID, ref float spawnDistance)
            {
                currentID = Random.Range(0, boundary.Prefabs.Prefabs.Length);
                spawnDistance = Mathf.Max(Random.Range(boundary.MinDistance, boundary.MaxDistance), boundary.Prefabs.Prefabs[currentID].minDistance);
                if (spawnPoints.Count > 0)
                    spawnDistance = Mathf.Max(spawnDistance, boundary.Prefabs.Prefabs[spawnPoints[^1].id].minDistance);
            }

            Vector3 Interpolate(Vector3 p1, Vector3 p2, float distance)
            {
                Vector3 direction = (p2 - p1).normalized; // Calculate unit direction vector
                return p1 + direction * distance; // Move 'distance' along the direction vector
            }
        }
        //Spawn prefabs at the positions desired
        public static void SpawnPrefabs(Boundary boundary)
        {
            if (boundary.PrefabPreview == null || boundary.PrefabPreview.Count == 0)
                return;

            Transform parent = boundary.PrefabParent;
            while (parent.childCount > 0)
                Object.DestroyImmediate(parent.GetChild(0).gameObject);

            for (int i = 0; i < boundary.PrefabPreview.Count; ++i)
            {
                PrefabData current = boundary.PrefabPreview[i];

                PrefabInstance prefab = boundary.Prefabs.Prefabs[current.id];
                GameObject obj = prefab.Obj;
                Vector3 eulerAngles = obj.transform.eulerAngles;

                if (prefab.RotationType == PrefabRotation.PERPENDICULAR)
                    eulerAngles.y += current.rotation;

                if (prefab.RotationType != PrefabRotation.NONE)
                    eulerAngles.y += Random.Range(prefab.MinRotation, prefab.MaxRotation);

                Vector3 scale = Vector3.one;

                if (prefab.ScaleType == PrefabScale.UNIFORM)
                    scale *= GetRandomLog(prefab.MinScale.x, prefab.MaxScale.x);
                else if (prefab.ScaleType == PrefabScale.NONUNIFORM)
                {
                    if (prefab.ConsistantVolume)
                    {
                        float x = 0;
                        float y = 0;
                        float z = 0;

                        switch (Random.Range(0, 6))
                        {
                            case 0:
                                GetScale(ref x, ref y, ref z, prefab.MinScale.x, prefab.MinScale.y, prefab.MinScale.z, prefab.MaxScale.x);
                                break;
                            case 1:
                                GetScale(ref x, ref z, ref y, prefab.MinScale.x, prefab.MinScale.z, prefab.MinScale.y, prefab.MaxScale.x);
                                break;
                            case 2:
                                GetScale(ref y, ref x, ref z, prefab.MinScale.y, prefab.MinScale.x, prefab.MinScale.z, prefab.MaxScale.y);
                                break;
                            case 3:
                                GetScale(ref y, ref z, ref x, prefab.MinScale.y, prefab.MinScale.z, prefab.MinScale.x, prefab.MaxScale.y);
                                break;
                            case 4:
                                GetScale(ref z, ref x, ref y, prefab.MinScale.z, prefab.MinScale.x, prefab.MinScale.y, prefab.MaxScale.z);
                                break;
                            case 5:
                                GetScale(ref z, ref y, ref x, prefab.MinScale.z, prefab.MinScale.y, prefab.MinScale.x, prefab.MaxScale.z);
                                break;
                        }
                        scale = new Vector3(x, y, z);

                        void GetScale(ref float first, ref float second, ref float third, float minFirst, float minSecond, float minThird, float maxFirst)
                        {
                            first = GetRandomLog(minFirst, maxFirst);
                            float maxSecond = prefab.Volume / (first * minThird);
                            second = GetRandomLog(minSecond, maxSecond);
                            third = prefab.Volume / (first * second);
                        }
                    }
                    else
                    {
                        scale.x = GetRandomLog(prefab.MinScale.x, prefab.MaxScale.x);
                        scale.y = GetRandomLog(prefab.MinScale.y, prefab.MaxScale.y);
                        scale.z = GetRandomLog(prefab.MinScale.z, prefab.MaxScale.z);
                    }
                }

                Object.Instantiate(obj, current.position + prefab.HeightOffset * Vector3.up, Quaternion.Euler(eulerAngles), parent).transform.localScale = scale;

                static float GetRandomLog(float min, float max)
                {
                    float logMin = Mathf.Log10(min);
                    float logMax = Mathf.Log10(max);
                    float randomLog = Random.Range(logMin, logMax);
                    return Mathf.Pow(10, randomLog);
                }
            }
        }
        //Spawn the connector gameobject betweens all nodes in the boundary
        public static void SpawnConnectors(Boundary boundary)
        {
            Transform parent = boundary.ConnectorParent;

            while (boundary.ConnectorParent.childCount > 0)
                Object.DestroyImmediate(parent.GetChild(0).gameObject);

            for (int i = 0; i < boundary.PrefabParent.childCount; ++i)
            {
                Vector3 currentPosition = boundary.PrefabParent.GetChild(i).position;
                Vector3 nextPosition = boundary.PrefabParent.GetChild((i + 1) % boundary.PrefabParent.childCount).position;
                if (Random.value > 0.5f)
                    (currentPosition, nextPosition) = (nextPosition, currentPosition);
                Quaternion rotation = ValidateRotation(currentPosition, nextPosition);
                Vector3 midpoint = 0.5f * (currentPosition + nextPosition);
                midpoint.y += Random.Range(boundary.MinHeight, boundary.MaxHeight);
                Transform connector = Object.Instantiate(boundary.Connectors[Random.Range(0, boundary.Connectors.Length)], midpoint, rotation, parent).transform;

                Vector3 result = Vector3.one;
                float distance = Vector3.Distance(currentPosition, nextPosition);

                if (boundary.ScaleMulitplier.x != 0)
                    result.x = distance * boundary.ScaleMulitplier.x;
                if (boundary.ScaleMulitplier.y != 0)
                    result.y = distance * boundary.ScaleMulitplier.y;
                if (boundary.ScaleMulitplier.z != 0)
                    result.z = distance * boundary.ScaleMulitplier.z;

                connector.localScale = result;
            }
        }
    }
}

