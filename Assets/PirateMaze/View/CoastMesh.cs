using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Строит берег как единый меш: для каждой проходимой клетки смотрит, где вода,
    /// и добавляет откосы по сторонам и скругление на внешних углах.
    /// Так линия берега непрерывна, а не собрана из отдельных плит.
    /// </summary>
    public static class CoastMesh
    {
        private static readonly GridPos[] Sides =
        {
            new GridPos(0, 1),
            new GridPos(1, 0),
            new GridPos(0, -1),
            new GridPos(-1, 0)
        };

        public static Mesh Build(Maze maze, float spacing, float topY, float waterY, float width, float uvScale)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            float half = spacing * 0.5f;

            for (int room = 0; room < maze.RoomCount; room++)
            {
                if (!maze.IsOpen(room)) continue;

                GridPos cell = maze.Rooms[room];
                Vector3 center = new Vector3(cell.X * spacing, 0f, cell.Y * spacing);

                // Север, восток, юг, запад — где вода.
                var water = new bool[4];

                for (int side = 0; side < 4; side++)
                {
                    water[side] = IsWater(maze, cell, Sides[side]);
                }

                Vector3 northWest = new Vector3(center.x - half, topY, center.z + half);
                Vector3 northEast = new Vector3(center.x + half, topY, center.z + half);
                Vector3 southEast = new Vector3(center.x + half, topY, center.z - half);
                Vector3 southWest = new Vector3(center.x - half, topY, center.z - half);

                if (water[0]) AddStrip(vertices, triangles, northWest, northEast, Vector3.forward, waterY, width);
                if (water[1]) AddStrip(vertices, triangles, northEast, southEast, Vector3.right, waterY, width);
                if (water[2]) AddStrip(vertices, triangles, southEast, southWest, Vector3.back, waterY, width);
                if (water[3]) AddStrip(vertices, triangles, southWest, northWest, Vector3.left, waterY, width);

                // Внешние углы: вода с двух смежных сторон — скругляем стык.
                if (water[0] && water[1]) AddCorner(vertices, triangles, northEast, Vector3.forward, Vector3.right, waterY, width);
                if (water[1] && water[2]) AddCorner(vertices, triangles, southEast, Vector3.right, Vector3.back, waterY, width);
                if (water[2] && water[3]) AddCorner(vertices, triangles, southWest, Vector3.back, Vector3.left, waterY, width);
                if (water[3] && water[0]) AddCorner(vertices, triangles, northWest, Vector3.left, Vector3.forward, waterY, width);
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

        private static bool IsWater(Maze maze, GridPos cell, GridPos side)
        {
            GridPos target = cell.Plus(side);

            if (!maze.InBounds(target.X, target.Y)) return true;

            return maze.IsWater(maze.IndexOf(target.X, target.Y));
        }

        private static void AddStrip(
            List<Vector3> vertices,
            List<int> triangles,
            Vector3 a,
            Vector3 b,
            Vector3 outward,
            float waterY,
            float width)
        {
            int start = vertices.Count;

            Vector3 c = a + outward * width;
            Vector3 d = b + outward * width;
            c.y = waterY;
            d.y = waterY;

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(d);
            vertices.Add(c);

            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 1);

            triangles.Add(start);
            triangles.Add(start + 3);
            triangles.Add(start + 2);
        }

        /// <summary>Внешний угол — дуга, а не один треугольник: иначе берег гранёный.</summary>
        private static void AddCorner(
            List<Vector3> vertices,
            List<int> triangles,
            Vector3 inner,
            Vector3 first,
            Vector3 second,
            float waterY,
            float width)
        {
            const int segments = 6;

            int start = vertices.Count;
            vertices.Add(inner);

            float from = Mathf.Atan2(first.x, first.z);
            float to = Mathf.Atan2(second.x, second.z);
            float delta = Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad;

            for (int i = 0; i <= segments; i++)
            {
                float angle = from + delta * i / segments;
                Vector3 point = inner + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * width;
                point.y = waterY;
                vertices.Add(point);
            }

            bool flip = delta < 0f;

            for (int i = 0; i < segments; i++)
            {
                if (!flip)
                {
                    triangles.Add(start);
                    triangles.Add(start + 1 + i);
                    triangles.Add(start + 2 + i);
                }
                else
                {
                    triangles.Add(start);
                    triangles.Add(start + 2 + i);
                    triangles.Add(start + 1 + i);
                }
            }
        }
    }
}
