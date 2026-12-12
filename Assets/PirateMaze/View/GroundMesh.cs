using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;

namespace PirateMaze.View
{
    /// <summary>
    /// Пол острова одним мешем. UV считаются от мировых координат, поэтому
    /// текстура течёт через границы клеток и не выглядит набором плиток.
    /// Пол есть у любой суши, включая скалы: иначе под ними дыра.
    /// </summary>
    public static class GroundMesh
    {
        public static Mesh Build(Maze maze, float spacing, float topY, float uvScale)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            float half = spacing * 0.5f;

            for (int room = 0; room < maze.RoomCount; room++)
            {
                if (!maze.IsLand(room)) continue;

                GridPos cell = maze.Rooms[room];
                float cx = cell.X * spacing;
                float cz = cell.Y * spacing;

                int start = vertices.Count;

                vertices.Add(new Vector3(cx - half, topY, cz - half));
                vertices.Add(new Vector3(cx - half, topY, cz + half));
                vertices.Add(new Vector3(cx + half, topY, cz + half));
                vertices.Add(new Vector3(cx + half, topY, cz - half));

                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = vertices[start + i];
                    uvs.Add(new Vector2(v.x / uvScale, v.z / uvScale));
                }

                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);

                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }

            if (vertices.Count == 0) return null;

            var mesh = new Mesh();
            mesh.name = "Ground";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }
    }
}
