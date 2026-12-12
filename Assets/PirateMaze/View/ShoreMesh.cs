using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Кромка прибоя: полоса пены по линии воды и прозрачная отмель за ней.
    /// Линия воды — это место, где склон острова пересекает уровень моря,
    /// то есть береговая петля, отодвинутая наружу на ширину пляжа.
    /// </summary>
    public static class ShoreMesh
    {
        public static void Build(
            Maze maze,
            float spacing,
            float topY,
            float waterY,
            float lineOffset,
            float uvScale,
            out Mesh foam,
            out Mesh shallow)
        {
            List<List<Vector3>> loops = IslandMesh.BuildShoreLoops(maze, spacing, topY);

            foam = BuildBand(maze, spacing, loops, waterY, lineOffset, -0.12f, 0.22f, 0.07f, uvScale);
            shallow = BuildBand(maze, spacing, loops, waterY, lineOffset, 0.1f, 1.7f, 0.05f, uvScale);
        }

        /// <summary>Кольцо вдоль линии воды от внутреннего отступа до внешнего.</summary>
        private static Mesh BuildBand(
            Maze maze,
            float spacing,
            List<List<Vector3>> loops,
            float waterY,
            float lineOffset,
            float innerOffset,
            float outerOffset,
            float height,
            float uvScale)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            foreach (List<Vector3> loop in loops)
            {
                int count = loop.Count;
                if (count < 3) continue;

                int start = vertices.Count;
                float arc = 0f;

                for (int i = 0; i < count; i++)
                {
                    Vector3 previous = loop[(i - 1 + count) % count];
                    Vector3 next = loop[(i + 1) % count];

                    Vector3 tangent = next - previous;
                    if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;
                    tangent.Normalize();

                    Vector3 normal = new Vector3(tangent.z, 0f, -tangent.x);
                    Vector3 outward = IsLandAt(maze, spacing, loop[i] + normal * spacing * 0.5f) ? -normal : normal;

                    Vector3 waterline = loop[i] + outward * lineOffset;
                    waterline.y = waterY + height;

                    Vector3 inner = waterline + outward * innerOffset;
                    Vector3 outer = waterline + outward * outerOffset;

                    arc += (next - loop[i]).magnitude;

                    vertices.Add(inner);
                    vertices.Add(outer);

                    uvs.Add(new Vector2(arc / uvScale, 0f));
                    uvs.Add(new Vector2(arc / uvScale, 1f));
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

            if (vertices.Count == 0) return null;

            var mesh = new Mesh();
            mesh.name = "Shore";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private static bool IsLandAt(Maze maze, float spacing, Vector3 point)
        {
            int x = Mathf.RoundToInt(point.x / spacing);
            int y = Mathf.RoundToInt(point.z / spacing);

            if (!maze.InBounds(x, y)) return false;

            return maze.IsLand(maze.IndexOf(x, y));
        }
    }
}
