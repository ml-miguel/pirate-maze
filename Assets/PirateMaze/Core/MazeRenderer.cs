using System.Collections.Generic;
using System.Text;

namespace PirateMaze.Core
{
    /// <summary>ASCII-отрисовка лабиринта: удобно смотреть генерацию в терминале.</summary>
    public static class MazeRenderer
    {
        /// <param name="highlightRoom">Комната, которую отметить как '@' (пират). -1 = не отмечать.</param>
        public static string ToAscii(Maze maze, int highlightRoom = -1)
        {
            int w = maze.Width * 2 + 1;
            int h = maze.Height * 2 + 1;
            var cells = new char[w, h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) cells[x, y] = '#';
            }

            // Комнаты и проходы между ними
            for (int room = 0; room < maze.RoomCount; room++)
            {
                GridPos p = maze.Rooms[room];

                if (!maze.IsOpen(room))
                {
                    cells[p.X * 2 + 1, p.Y * 2 + 1] = '~';
                    continue;
                }

                cells[p.X * 2 + 1, p.Y * 2 + 1] = ' ';

                IReadOnlyList<int> links = maze.Links(room);
                for (int i = 0; i < links.Count; i++)
                {
                    int n = links[i];
                    if (n < room) continue;
                    GridPos q = maze.Rooms[n];
                    cells[p.X + q.X + 1, p.Y + q.Y + 1] = ' ';
                }
            }

            // Тупики — потенциальные сокровища
            List<int> leaves = maze.Leaves();
            for (int i = 0; i < leaves.Count; i++)
            {
                GridPos p = maze.Rooms[leaves[i]];
                cells[p.X * 2 + 1, p.Y * 2 + 1] = 'o';
            }

            if (highlightRoom >= 0 && highlightRoom < maze.RoomCount)
            {
                GridPos p = maze.Rooms[highlightRoom];
                cells[p.X * 2 + 1, p.Y * 2 + 1] = '@';
            }

            // Корабль рисуем последним: он важнее
            GridPos ship = maze.Rooms[maze.ShipRoom];
            cells[ship.X * 2 + 1, ship.Y * 2 + 1] = 'S';

            var sb = new StringBuilder();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) sb.Append(cells[x, y]);
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
