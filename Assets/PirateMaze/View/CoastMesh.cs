using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Берег как плавная кривая: собираем границу суши (включая скалы), сшиваем
    /// в замкнутые петли, сглаживаем Чайкиным и протягиваем вдоль кривой ленту
    /// откоса. Кривая больше не привязана к прямым участкам сетки.
    /// </summary>
    public static class CoastMesh
    {
        private const float Inset = 0.1f;
        private const float WaveAmplitude = 0.25f;
        private const float WaveFrequency = 0.9f;

        /// <summary>Радиус скругления угла. Большой радиус срезает угол внутрь и обнажает песок.</summary>
        private const float CornerRadius = 0.7f;
        private const int CornerSegments = 4;

        /// <summary>Кромка ленты чуть выше песка: иначе две плоскости спорят за глубину.</summary>
        private const float LipHeight = 0.012f;

        public static Mesh Build(Maze maze, float spacing, float topY, float waterY, float width, float uvScale)
        {
            List<Edge> edges = CollectBoundary(maze, spacing, topY);
            if (edges.Count == 0) return null;

            List<List<Vector3>> loops = Chain(edges);

            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            foreach (List<Vector3> loop in loops)
            {
                if (loop.Count < 3) continue;

                List<Vector3> smooth = RoundCorners(loop);
                AddRibbon(maze, spacing, smooth, topY, waterY, width, vertices, triangles);
            }

            if (vertices.Count == 0) return null;

            var uvs = new List<Vector2>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                uvs.Add(new Vector2(vertices[i].x / uvScale, vertices[i].z / uvScale));
            }

            var mesh = new Mesh();
            mesh.name = "Coast";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private struct Edge
        {
            public Vector3 A;
            public Vector3 B;
        }

        /// <summary>Рёбра на границе суши и воды, обход по часовой стрелке.</summary>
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

        /// <summary>Сшивает рёбра в замкнутые петли по совпадающим концам.</summary>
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

                    long key = Key(edges[current].B);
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

        /// <summary>
        /// Скругляет только углы, оставляя прямые участки на месте. Чайкин
        /// срезал угол внутрь почти на метр, и песок нависал над водой дырой.
        /// </summary>
        private static List<Vector3> RoundCorners(List<Vector3> points)
        {
            int count = points.Count;
            if (count < 3) return points;

            var result = new List<Vector3>(count * 4);

            for (int i = 0; i < count; i++)
            {
                Vector3 previous = points[(i - 1 + count) % count];
                Vector3 current = points[i];
                Vector3 next = points[(i + 1) % count];

                Vector3 toPrevious = previous - current;
                Vector3 toNext = next - current;

                float lengthPrevious = toPrevious.magnitude;
                float lengthNext = toNext.magnitude;

                if (lengthPrevious < 0.001f || lengthNext < 0.001f)
                {
                    result.Add(current);
                    continue;
                }

                float radius = Mathf.Min(CornerRadius, Mathf.Min(lengthPrevious, lengthNext) * 0.45f);

                Vector3 start = current + toPrevious.normalized * radius;
                Vector3 end = current + toNext.normalized * radius;

                for (int segment = 0; segment <= CornerSegments; segment++)
                {
                    float t = (float)segment / CornerSegments;
                    result.Add(Quadratic(start, current, end, t));
                }
            }

            return result;
        }

        private static Vector3 Quadratic(Vector3 a, Vector3 control, Vector3 b, float t)
        {
            float inverse = 1f - t;
            return inverse * inverse * a + 2f * inverse * t * control + t * t * b;
        }

        /// <summary>Сглаживание Чайкина: оставлено для сравнения.</summary>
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

        private static void AddRibbon(
            Maze maze,
            float spacing,
            List<Vector3> points,
            float topY,
            float waterY,
            float width,
            List<Vector3> vertices,
            List<int> triangles)
        {
            int count = points.Count;
            if (count < 3) return;

            int start = vertices.Count;
            float arc = 0f;

            for (int i = 0; i < count; i++)
            {
                Vector3 previous = points[(i - 1 + count) % count];
                Vector3 next = points[(i + 1) % count];

                Vector3 tangent = next - previous;
                if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;
                tangent.Normalize();

                Vector3 normal = new Vector3(tangent.z, 0f, -tangent.x);
                Vector3 outward = IsWaterAt(maze, spacing, points[i] + normal * 0.5f) ? normal : -normal;

                arc += (next - points[i]).magnitude;

                float wave = WaveAmplitude * (0.5f + 0.5f * Mathf.Sin(arc * WaveFrequency));

                Vector3 inner = points[i] - outward * Inset;
                inner.y = topY + LipHeight;

                Vector3 outer = points[i] + outward * (width + wave);
                outer.y = waterY;

                vertices.Add(inner);
                vertices.Add(outer);
            }

            for (int i = 0; i < count; i++)
            {
                int a = start + i * 2;
                int b = start + ((i + 1) % count) * 2;

                triangles.Add(a);
                triangles.Add(a + 1);
                triangles.Add(b + 1);

                triangles.Add(a);
                triangles.Add(b + 1);
                triangles.Add(b);
            }
        }

        private static bool IsWaterAt(Maze maze, float spacing, Vector3 point)
        {
            int x = Mathf.RoundToInt(point.x / spacing);
            int y = Mathf.RoundToInt(point.z / spacing);

            return IsWaterCell(maze, x, y);
        }
    }
}
