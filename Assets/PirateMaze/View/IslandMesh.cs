using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Остров одной поверхностью. Никакого «пола плюс откоса»: высота каждой
    /// точки считается по знаковому расстоянию до сглаженной береговой линии,
    /// поэтому плато плавно уходит под воду и шва на стыке нет вообще.
    /// </summary>
    public static class IslandMesh
    {
        private const float Step = 0.45f;

        public static Mesh Build(Maze maze, float spacing, float topY, float waterY, float beachWidth, float uvScale)
        {
            List<List<Vector3>> loops = BuildLoops(maze, spacing, topY);
            if (loops.Count == 0) return null;

            GetBounds(maze, spacing, beachWidth, out float minX, out float maxX, out float minZ, out float maxZ);

            int countX = Mathf.CeilToInt((maxX - minX) / Step) + 1;
            int countZ = Mathf.CeilToInt((maxZ - minZ) / Step) + 1;

            var heights = new float[countX * countZ];
            var signed = new float[countX * countZ];

            for (int z = 0; z < countZ; z++)
            {
                for (int x = 0; x < countX; x++)
                {
                    var point = new Vector3(minX + x * Step, 0f, minZ + z * Step);

                    float distance = SignedDistance(loops, point);
                    int index = z * countX + x;

                    signed[index] = distance;
                    heights[index] = HeightAt(distance, topY, waterY, beachWidth);
                }
            }

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var indexMap = new Dictionary<int, int>();

            for (int z = 0; z < countZ - 1; z++)
            {
                for (int x = 0; x < countX - 1; x++)
                {
                    int a = z * countX + x;
                    int b = a + 1;
                    int c = a + countX;
                    int d = c + 1;

                    float deepest = Mathf.Min(Mathf.Min(signed[a], signed[b]), Mathf.Min(signed[c], signed[d]));
                    if (deepest < -beachWidth * 1.4f) continue;

                    int ia = GetVertex(a, x, z, countX, vertices, uvs, indexMap, minX, minZ, heights, uvScale);
                    int ib = GetVertex(b, x + 1, z, countX, vertices, uvs, indexMap, minX, minZ, heights, uvScale);
                    int ic = GetVertex(c, x, z + 1, countX, vertices, uvs, indexMap, minX, minZ, heights, uvScale);
                    int id = GetVertex(d, x + 1, z + 1, countX, vertices, uvs, indexMap, minX, minZ, heights, uvScale);

                    triangles.Add(ia);
                    triangles.Add(ic);
                    triangles.Add(ib);

                    triangles.Add(ib);
                    triangles.Add(ic);
                    triangles.Add(id);
                }
            }

            if (vertices.Count == 0) return null;

            var mesh = new Mesh();
            mesh.name = "Island";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private static int GetVertex(
            int cell,
            int x,
            int z,
            int countX,
            List<Vector3> vertices,
            List<Vector2> uvs,
            Dictionary<int, int> map,
            float minX,
            float minZ,
            float[] heights,
            float uvScale)
        {
            if (map.TryGetValue(cell, out int existing)) return existing;

            var position = new Vector3(minX + x * Step, heights[cell], minZ + z * Step);

            int index = vertices.Count;
            vertices.Add(position);
            uvs.Add(new Vector2(position.x / uvScale, position.z / uvScale));
            map[cell] = index;

            return index;
        }

        private static float HeightAt(float signedDistance, float topY, float waterY, float beachWidth)
        {
            float t = Mathf.Clamp01((signedDistance + beachWidth) / (2f * beachWidth));
            t = t * t * (3f - 2f * t);

            return Mathf.Lerp(waterY, topY, t);
        }

        private static float SignedDistance(List<List<Vector3>> loops, Vector3 point)
        {
            float best = float.MaxValue;
            bool inside = false;

            foreach (List<Vector3> loop in loops)
            {
                if (Contains(loop, point)) inside = !inside;

                for (int i = 0; i < loop.Count; i++)
                {
                    Vector3 a = loop[i];
                    Vector3 b = loop[(i + 1) % loop.Count];

                    float distance = DistanceToSegment(point, a, b);
                    if (distance < best) best = distance;
                }
            }

            return inside ? best : -best;
        }

        private static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;

            if (lengthSquared < 0.000001f) return (point - a).magnitude;

            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / lengthSquared);
            Vector3 projection = a + ab * t;

            return (point - projection).magnitude;
        }

        private static bool Contains(List<Vector3> loop, Vector3 point)
        {
            bool inside = false;

            for (int i = 0, j = loop.Count - 1; i < loop.Count; j = i++)
            {
                Vector3 a = loop[i];
                Vector3 b = loop[j];

                if ((a.z > point.z) == (b.z > point.z)) continue;

                float x = (b.x - a.x) * (point.z - a.z) / (b.z - a.z) + a.x;
                if (point.x < x) inside = !inside;
            }

            return inside;
        }

        private static void GetBounds(Maze maze, float spacing, float beachWidth, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = float.MaxValue;
            maxX = float.MinValue;
            minZ = float.MaxValue;
            maxZ = float.MinValue;

            float half = spacing * 0.5f + beachWidth + 1f;

            for (int room = 0; room < maze.RoomCount; room++)
            {
                if (!maze.IsLand(room)) continue;

                GridPos cell = maze.Rooms[room];
                float cx = cell.X * spacing;
                float cz = cell.Y * spacing;

                if (cx - half < minX) minX = cx - half;
                if (cx + half > maxX) maxX = cx + half;
                if (cz - half < minZ) minZ = cz - half;
                if (cz + half > maxZ) maxZ = cz + half;
            }
        }

        // ---------- береговая линия ----------

        private struct Edge
        {
            public Vector3 A;
            public Vector3 B;
        }

        /// <summary>Сглаженные петли береговой линии — общие для острова и пены.</summary>
        public static List<List<Vector3>> BuildShoreLoops(Maze maze, float spacing, float topY)
        {
            return BuildLoops(maze, spacing, topY);
        }

        private static List<List<Vector3>> BuildLoops(Maze maze, float spacing, float topY)
        {
            List<Edge> edges = CollectBoundary(maze, spacing, topY);
            if (edges.Count == 0) return new List<List<Vector3>>();

            List<List<Vector3>> loops = Chain(edges);
            var result = new List<List<Vector3>>(loops.Count);

            foreach (List<Vector3> loop in loops)
            {
                if (loop.Count < 3) continue;
                result.Add(Chaikin(loop, 2));
            }

            return result;
        }

        private static List<Edge> CollectBoundary(Maze maze, float spacing, float topY)
        {
            var edges = new List<Edge>();
            float half = spacing * 0.5f;

            for (int room = 0; room < maze.RoomCount; room++)
            {
                if (!maze.IsLand(room)) continue;

                GridPos cell = maze.Rooms[room];
                float cx = cell.X * spacing;
                float cz = cell.Y * spacing;

                Vector3 southWest = new Vector3(cx - half, topY, cz - half);
                Vector3 southEast = new Vector3(cx + half, topY, cz - half);
                Vector3 northEast = new Vector3(cx + half, topY, cz + half);
                Vector3 northWest = new Vector3(cx - half, topY, cz + half);

                if (IsWaterCell(maze, cell.X, cell.Y + 1)) edges.Add(new Edge { A = northWest, B = northEast });
                if (IsWaterCell(maze, cell.X + 1, cell.Y)) edges.Add(new Edge { A = northEast, B = southEast });
                if (IsWaterCell(maze, cell.X, cell.Y - 1)) edges.Add(new Edge { A = southEast, B = southWest });
                if (IsWaterCell(maze, cell.X - 1, cell.Y)) edges.Add(new Edge { A = southWest, B = northWest });
            }

            return edges;
        }

        private static bool IsWaterCell(Maze maze, int x, int y)
        {
            if (!maze.InBounds(x, y)) return true;
            return maze.IsWater(maze.IndexOf(x, y));
        }

        private static List<List<Vector3>> Chain(List<Edge> edges)
        {
            var starts = new Dictionary<long, List<int>>();

            for (int i = 0; i < edges.Count; i++)
            {
                long key = Key(edges[i].A);
                if (!starts.TryGetValue(key, out List<int> list))
                {
                    list = new List<int>();
                    starts[key] = list;
                }
                list.Add(i);
            }

            var used = new bool[edges.Count];
            var loops = new List<List<Vector3>>();

            for (int i = 0; i < edges.Count; i++)
            {
                if (used[i]) continue;

                var loop = new List<Vector3>();
                int current = i;
                loop.Add(edges[i].A);

                while (current >= 0 && !used[current])
                {
                    used[current] = true;
                    loop.Add(edges[current].B);

                    long key = Key(loop[loop.Count - 1]);
                    current = -1;

                    if (!starts.TryGetValue(key, out List<int> candidates)) continue;

                    for (int c = 0; c < candidates.Count; c++)
                    {
                        if (used[candidates[c]]) continue;
                        current = candidates[c];
                        break;
                    }
                }

                if (loop.Count > 3 && (loop[0] - loop[loop.Count - 1]).sqrMagnitude < 0.01f)
                {
                    loop.RemoveAt(loop.Count - 1);
                }

                loops.Add(loop);
            }

            return loops;
        }

        private static long Key(Vector3 point)
        {
            long x = Mathf.RoundToInt(point.x * 100f);
            long z = Mathf.RoundToInt(point.z * 100f);
            return (x << 32) ^ (z & 0xFFFFFFFF);
        }

        private static List<Vector3> Chaikin(List<Vector3> points, int iterations)
        {
            var current = new List<Vector3>(points);

            for (int iteration = 0; iteration < iterations; iteration++)
            {
                var next = new List<Vector3>(current.Count * 2);

                for (int i = 0; i < current.Count; i++)
                {
                    Vector3 a = current[i];
                    Vector3 b = current[(i + 1) % current.Count];

                    next.Add(Vector3.Lerp(a, b, 0.25f));
                    next.Add(Vector3.Lerp(a, b, 0.75f));
                }

                current = next;
            }

            return current;
        }
    }
}
