//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Helper class for math calculations
using UnityEngine;

namespace SmallHedge.Boundaries
{
    public static class MathHelper
    {
        public static Vector3 SnapVector3(Vector3 pos, float gridSize, Vector2 gridOffset)
        {
            pos /= gridSize;
            pos.x = gridOffset.x + Mathf.Round(pos.x - gridOffset.x);
            pos.z = gridOffset.y + Mathf.Round(pos.z - gridOffset.y);
            pos *= gridSize;
            return pos;
        }
        public static Vector2 ConvertToVector2(Vector3 v)
        {
            return new(v.x, v.z);
        }
        public static float MultiplyVector3(Vector3 v)
        {
            return v.x * v.y * v.z;
        }
        public static Vector3 PositiveVector3(Vector3 v)
        {
            float zero = Mathf.Pow(10, -10);
            return new Vector3(Mathf.Max(v.x, zero), Mathf.Max(v.y, zero), Mathf.Max(v.z, zero));
        }
        public static Quaternion ValidateRotation(Vector3 p1, Vector3 p2)
        {
            Vector3 rotDiff = p1 - p2;

            if (p1 != p2)
                return Quaternion.LookRotation(rotDiff);
            else
                return Quaternion.identity;
        }
        public static Vector3 GetLineIntersection(Vector3 line1Start, Vector3 line1End, Vector3 line2Start, Vector3 line2End)
        {
            Vector3 dir1 = line1End - line1Start;
            Vector3 dir2 = line2End - line2Start;

            Vector3 startDiff = line2Start - line1Start;
            Vector3 crossDir = Vector3.Cross(dir1, dir2);

            if (crossDir.sqrMagnitude < 1e-10f)
                return (line1Start + line1End + line2Start + line2End) * 0.25f;

            Vector3 crossStartDir2 = Vector3.Cross(startDiff, dir2);

            float t = Vector3.Dot(crossStartDir2, crossDir) / crossDir.sqrMagnitude;
            return line1Start + t * dir1;
        }
        //Returns a uniform vector3
        public static Vector3 GetUniformScale(float scale)
        {
            return new Vector3(scale, scale, scale);
        }
        //Calculates the maximum values of a volume
        public static Vector3 CalculateMax(Vector3 min, float volume)
        {
            return new Vector3(volume / (min.y * min.z), volume / (min.x * min.z), volume / (min.x * min.y));
        }
        public static bool IsPointInsidePolygon(Vector3 point, Vector3[] polygon, bool flat)
        {
            if (polygon.Length < 3)
                return false;

            if (flat)
                return FlatCheck(point, polygon);

            // Calculate the polygon's normal vector using the first three vertices
            Vector3 normal = GetPolygonNormal(polygon);

            // Create two perpendicular vectors in the polygon's plane
            Vector3 u, v;
            CreateOrthogonalBasis(normal, out u, out v);

            // Project the polygon vertices and point onto the 2D plane
            Vector2[] polygon2D = new Vector2[polygon.Length];
            Vector3 origin = polygon[0]; // Use first vertex as origin for projection

            for (int i = 0; i < polygon.Length; i++)
            {
                Vector3 relative = polygon[i] - origin;
                polygon2D[i] = new Vector2(Vector3.Dot(relative, u), Vector3.Dot(relative, v));
            }

            Vector3 pointRelative = point - origin;
            Vector2 point2D = new Vector2(Vector3.Dot(pointRelative, u), Vector3.Dot(pointRelative, v));

            // Use ray casting algorithm on the 2D projection
            return IsPointInside2D(point2D, polygon2D);

            static bool FlatCheck(Vector3 point, Vector3[] polygon)
            {
                int crossings = 0;
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector3 v1 = polygon[i];
                    if (v1 == point)
                        return false;
                    Vector3 v2 = polygon[(i + 1) % polygon.Length];
                    if ((v1.z <= point.z && v2.z > point.z) || (v2.z <= point.z && v1.z > point.z))
                    {
                        float slope = (v2.x - v1.x) / (v2.z - v1.z);
                        float intersectX = v1.x + slope * (point.z - v1.z);
                        if (intersectX > point.x)
                        {
                            crossings++;
                        }
                    }
                }
                return crossings % 2 != 0;
            }

            static Vector3 GetPolygonNormal(Vector3[] polygon)
            {
                // Use Newell's method for robustness with potentially collinear points
                Vector3 normal = Vector3.zero;

                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector3 current = polygon[i];
                    Vector3 next = polygon[(i + 1) % polygon.Length];

                    normal.x += (current.y - next.y) * (current.z + next.z);
                    normal.y += (current.z - next.z) * (current.x + next.x);
                    normal.z += (current.x - next.x) * (current.y + next.y);
                }

                return normal.normalized;
            }

            static void CreateOrthogonalBasis(Vector3 normal, out Vector3 u, out Vector3 v)
            {
                // Create an orthogonal basis in the plane perpendicular to the normal
                Vector3 arbitraryVector;

                // Choose an arbitrary vector that's not parallel to the normal
                if (Mathf.Abs(normal.x) < 0.9f)
                    arbitraryVector = Vector3.right;
                else
                    arbitraryVector = Vector3.up;

                // Create first basis vector
                u = Vector3.Cross(normal, arbitraryVector).normalized;

                // Create second basis vector (perpendicular to both normal and u)
                v = Vector3.Cross(normal, u).normalized;
            }

            static bool IsPointInside2D(Vector2 point, Vector2[] polygon)
            {
                int crossings = 0;

                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 v1 = polygon[i];
                    if (v1 == point)
                        return false; // Point is exactly on a vertex

                    Vector2 v2 = polygon[(i + 1) % polygon.Length];

                    // Check if ray crosses this edge
                    if ((v1.y <= point.y && v2.y > point.y) || (v2.y <= point.y && v1.y > point.y))
                    {
                        // Calculate intersection point
                        float slope = (v2.x - v1.x) / (v2.y - v1.y);
                        float intersectX = v1.x + slope * (point.y - v1.y);

                        if (intersectX > point.x)
                        {
                            crossings++;
                        }
                    }
                }

                return crossings % 2 != 0;
            }
        }
        public static bool IsInwardAngleGreaterThan180(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            Vector2 v1 = p1 - p2;
            Vector2 v2 = p3 - p2;

            float crossProduct = v1.x * v2.y - v1.y * v2.x;

            return crossProduct < 0;
        }
        public static bool SendRaycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float distance = 100)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, distance, Settings.Layer);
            float closestDistance = float.MaxValue;
            hit = new()
            {
                distance = -1
            };

            for (int i = 0; i < hits.Length; ++i)
            {
                RaycastHit current = hits[i];
                if (current.collider.GetComponent<IgnoreRaycast>() == null && closestDistance > current.distance)
                {
                    closestDistance = current.distance;
                    hit = current;
                }
            }

            if (hit.distance == -1)
                return false;
            return true;
        }
        public static bool MeshRaycast(Mesh mesh, Ray ray, out Vector3 hitPoint, float maxDistance = 100)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;

            hitPoint = Vector3.zero;
            float hitDistance = maxDistance;
            bool hasHit = false;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 v0 = vertices[triangles[i]];
                Vector3 v1 = vertices[triangles[i + 1]];
                Vector3 v2 = vertices[triangles[i + 2]];

                if (RayTriangleIntersection(ray.origin, ray.direction, v0, v1, v2, out Vector3 intersection, out float distance))
                {
                    if (distance < hitDistance)
                    {
                        hitDistance = distance;
                        hitPoint = intersection;
                        hasHit = true;
                    }
                }
            }

            return hasHit;

            static bool RayTriangleIntersection(Vector3 rayOrigin, Vector3 rayDirection, Vector3 v0, Vector3 v1, Vector3 v2, out Vector3 hitPoint, out float distance)
            {
                hitPoint = Vector3.zero;
                distance = 0;
                const float EPSILON = 0.0000001f;

                Vector3 edge1 = v1 - v0;
                Vector3 edge2 = v2 - v0;
                Vector3 h = Vector3.Cross(rayDirection, edge2);
                float a = Vector3.Dot(edge1, h);

                if (a > -EPSILON && a < EPSILON)
                    return false; // Ray is parallel to triangle

                float f = 1.0f / a;
                Vector3 s = rayOrigin - v0;
                float u = f * Vector3.Dot(s, h);

                if (u < 0.0f || u > 1.0f)
                    return false;

                Vector3 q = Vector3.Cross(s, edge1);
                float v = f * Vector3.Dot(rayDirection, q);

                if (v < 0.0f || u + v > 1.0f)
                    return false;

                float t = f * Vector3.Dot(edge2, q);

                if (t > EPSILON) // Ray intersection
                {
                    hitPoint = rayOrigin + rayDirection * t;
                    distance = t;
                    return true;
                }

                return false; // Line intersection but not ray intersection
            }
        }
        public static float Cross(Vector2 o, Vector2 a, Vector2 b)
        {
            return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
        }
        public static int GetHash(HashType type, int hole, int vertex = 0, int boundaryID = 0, int siblingIndex = 0)
        {
            return type switch
            {
                HashType.NODE_VERTEX => (hole * 101 * 101 * 1001 + boundaryID * 101 * 1001 + siblingIndex * 1001 + vertex) * 2,// Range: 0 to ~101M (step by 2 for midpoint pairing)
                HashType.NODE_MIDPOINT => (hole * 101 * 101 * 1001 + boundaryID * 101 * 1001 + siblingIndex * 1001 + vertex) * 2 + 1,// Range: 1 to ~101M (odd numbers, vertex + 1)
                HashType.NODE_HOLE => 200_000_000 + hole,// Range: 200M to 200M+100
                HashType.COVER_VERTEX => 101_000_000 + (hole * 101 * 101 * 1001 + boundaryID * 101 * 1001 + siblingIndex * 1001 + vertex) * 2,// Range: 101M to ~202M (step by 2)
                HashType.COVER_MIDPOINT => 101_000_000 + (hole * 101 * 101 * 1001 + boundaryID * 101 * 1001 + siblingIndex * 1001 + vertex) * 2 + 1,// Range: 101M to ~202M (odd numbers)
                HashType.COVER_HOLE => 201_000_000 + hole,// Range: 201M to 201M+100
                HashType.NODE => 202_000_000 + boundaryID * 101 + siblingIndex,// Range: 202M to 202M+10,201
                HashType.NODE_THICKNESS => 212_200_000 + boundaryID * 101 + siblingIndex,// Range: 212.2M to 212.2M+10,201
                HashType.NODE_HEIGHT => 222_400_000 + boundaryID * 101 + siblingIndex,// Range: 222.4M to 222.4M+10,201
                HashType.COVER_HOLEPLANE => 232_600_000 + (hole * 101 * 101 * 1001 + boundaryID * 101 * 1001 + siblingIndex * 1001 + vertex) * 2,// Range: 232.6M to ~333.6M (step by 2)
                _ => 0,
            };
        }

        public enum HashType
        {
            NODE,
            NODE_VERTEX,
            NODE_MIDPOINT,
            NODE_THICKNESS,
            NODE_HEIGHT,
            NODE_HOLE,
            COVER_VERTEX,
            COVER_MIDPOINT,
            COVER_HOLE,
            COVER_HOLEPLANE
        }
    }
}