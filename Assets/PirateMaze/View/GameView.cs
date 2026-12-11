using System;
using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PirateMaze.View
{
    /// <summary>
    /// Первый играбельный экран: изометрическая камера, комнаты на сетке,
    /// ходьба по клику и кнопки вылазки. Ядро ничего о Unity не знает.
    /// </summary>
    public sealed class GameView : MonoBehaviour
    {
        [Header("Лабиринт")]
        public int Seed = 2024;
        public int MazeWidth = 6;
        public int MazeHeight = 5;
        public float ExtraEdgeRatio = 0.2f;

        [Header("Вылазка")]
        public int DeadlineTurns = 42;

        [Header("Камера")]
        public float CameraPitch = 35f;

        [Header("Пират")]
        public float HatSize = 0.45f;
        public float HatLift = 0.55f;

        private const float Spacing = 2.6f;

        private const float PanelX = 12f;
        private const float PanelY = 12f;
        private const float PanelWidth = 286f;
        private const float LineHeight = 22f;
        private const float ButtonHeight = 28f;
        private const float Padding = 10f;

        private Maze _maze;
        private RunSession _run;

        private Transform _root;
        private Transform _player;
        private readonly List<Transform> _monsterViews = new List<Transform>();
        private readonly List<Transform> _pickupViews = new List<Transform>();

        private readonly List<GameObject> _roomObjects = new List<GameObject>();
        private readonly List<GameObject> _corridorObjects = new List<GameObject>();
        private readonly List<Maze.Edge> _corridorEdges = new List<Maze.Edge>();
        private readonly HashSet<int> _revealed = new HashSet<int>();
        private int _lastPlayerRoom = -1;

        private readonly List<string> _hudLines = new List<string>();
        private readonly List<HudButton> _hudButtons = new List<HudButton>();
        private float _hudHeight;

        private Camera _camera;

        private Material _tileMaterial;
        private Material _corridorMaterial;
        private Material _shipMaterial;
        private Material _playerMaterial;
        private Material _monsterMaterial;
        private Material _chestMaterial;
        private Material _coinMaterial;
        private Material _sailMaterial;

        private struct HudButton
        {
            public Rect Rect;
            public string Label;
            public Func<bool> Action;
        }

        /// <summary>
        /// Запуск без правки сцены: нажал Play в любой сцене — экран собрался.
        /// Если GameView уже стоит руками, второй не создаём.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (FindAnyObjectByType<GameView>() != null) return;

            var host = new GameObject("PirateMaze");
            host.AddComponent<GameView>();
        }

        private void Start()
        {
            EnsureCamera();
            EnsureLight();
            CreateMaterials();
            Build();
        }

        private void Update()
        {
            if (_run == null) return;

            UpdateVisibility();
            UpdateVisuals();
            RebuildHud();

            if (_run.Over) return;

            if (Keyboard.current == null || Mouse.current == null) return;

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                DoAction(_run.Wait);
                return;
            }

            if (!Mouse.current.leftButton.wasPressedThisFrame) return;

            Vector2 mouse = Mouse.current.position.ReadValue();
            var guiPoint = new Vector2(mouse.x, Screen.height - mouse.y);

            if (HudRect.Contains(guiPoint))
            {
                HandleHudClick(guiPoint);
                return;
            }

            TryClickMove(mouse);
        }

        // ---------- построение ----------

        private void Build()
        {
            if (_root != null) Destroy(_root.gameObject);

            _monsterViews.Clear();
            _pickupViews.Clear();
            _roomObjects.Clear();
            _corridorObjects.Clear();
            _corridorEdges.Clear();
            _revealed.Clear();
            _lastPlayerRoom = -1;

            _root = new GameObject("Maze").transform;

            _maze = MazeGenerator.Generate(new MazeGenConfig(MazeWidth, MazeHeight, Seed, ExtraEdgeRatio));

            Dungeon dungeon = DungeonBuilder.Build(_maze, new DungeonConfig { Seed = Seed + 1 });

            FighterStats pirate = Balance.Player(1);
            _run = new RunSession(_maze, new ShipDeadlinePressure(DeadlineTurns), pirate.MaxHp, 1, new Rng(Seed));
            _run.ApplyDungeon(dungeon);

            RevealFrom(_run.PlayerRoom);
            _lastPlayerRoom = _run.PlayerRoom;

            BuildFloor();
            BuildPickups();
            BuildMonsters();

            GameObject playerRoot = new GameObject("Pirate");
            playerRoot.transform.SetParent(_root, false);
            playerRoot.transform.localPosition = RoomPosition(_run.PlayerRoom);

            GameObject pirateView = ModelLibrary.SpawnFitted(playerRoot.transform, "pirate", Vector3.zero, 1.6f, true, 180f);

            if (pirateView != null)
            {
                ModelLibrary.AttachToBone(pirateView, "Head", "hat", HatSize, 0f, HatLift);
            }
            else
            {
                Primitives.Capsule(
                    playerRoot.transform,
                    "Body",
                    new Vector3(0f, 0.65f, 0f),
                    new Vector3(0.55f, 0.6f, 0.55f),
                    _playerMaterial);
            }

            _player = playerRoot.transform;

            RebuildHud();
            FrameCamera();
        }

        private void BuildFloor()
        {
            for (int room = 0; room < _maze.RoomCount; room++)
            {
                GameObject roomRoot = new GameObject("Room " + room);
                roomRoot.transform.SetParent(_root, false);
                roomRoot.transform.localPosition = RoomPosition(room);

                var clickable = roomRoot.AddComponent<BoxCollider>();
                clickable.center = new Vector3(0f, 0.15f, 0f);
                clickable.size = new Vector3(1.9f, 0.4f, 1.9f);

                RoomMarker marker = roomRoot.AddComponent<RoomMarker>();
                marker.Room = room;

                _roomObjects.Add(roomRoot);

                GameObject floor = ModelLibrary.SpawnFitted(roomRoot.transform, "ground", Vector3.zero, 1.9f, false, 0f);
                if (floor == null)
                {
                    Primitives.Cube(
                        roomRoot.transform,
                        "Floor",
                        new Vector3(0f, -0.02f, 0f),
                        new Vector3(1.9f, 0.25f, 1.9f),
                        _tileMaterial);
                }

                if (room == _maze.ShipRoom) BuildShip(roomRoot.transform);
            }

            for (int i = 0; i < _maze.Edges.Count; i++)
            {
                Maze.Edge edge = _maze.Edges[i];

                Vector3 from = RoomPosition(edge.A);
                Vector3 to = RoomPosition(edge.B);
                Vector3 middle = (from + to) * 0.5f;

                bool horizontal = Mathf.Abs(from.x - to.x) > 0.01f;

                Vector3 size = horizontal
                    ? new Vector3(Spacing, 0.15f, 0.8f)
                    : new Vector3(0.8f, 0.15f, Spacing);

                GameObject corridor = new GameObject("Corridor");
                corridor.transform.SetParent(_root, false);
                corridor.transform.localPosition = new Vector3(middle.x, -0.02f, middle.z);

                Primitives.Cube(corridor.transform, "Plate", Vector3.zero, size, _corridorMaterial);

                _corridorObjects.Add(corridor);
                _corridorEdges.Add(edge);
            }
        }

        private void BuildShip(Transform parent)
        {
            Primitives.Cube(parent, "Hull", new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.45f, 1.7f), _shipMaterial);
            Primitives.Cube(parent, "Mast", new Vector3(0f, 1.1f, 0f), new Vector3(0.1f, 1.7f, 0.1f), _shipMaterial);
            Primitives.Cube(parent, "Sail", new Vector3(0f, 1.45f, 0.06f), new Vector3(0.95f, 0.85f, 0.04f), _sailMaterial);
        }

        private void BuildPickups()
        {
            for (int i = 0; i < _run.Pickups.Count; i++)
            {
                Pickup pickup = _run.Pickups[i];
                Vector3 position = RoomPosition(pickup.Room);

                if (pickup.IsChest)
                {
                    GameObject chestRoot = new GameObject("Chest");
                    chestRoot.transform.SetParent(_root, false);
                    chestRoot.transform.localPosition = position + new Vector3(0.35f, 0f, 0.28f);

                    var clickable = chestRoot.AddComponent<BoxCollider>();
                    clickable.center = new Vector3(0f, 0.35f, 0f);
                    clickable.size = new Vector3(0.95f, 0.8f, 0.95f);

                    RoomMarker marker = chestRoot.AddComponent<RoomMarker>();
                    marker.Room = pickup.Room;

                    GameObject chest = ModelLibrary.SpawnFitted(chestRoot.transform, "chest", Vector3.zero, 0.7f, true, 0f);
                    if (chest == null)
                    {
                        Primitives.Cube(
                            chestRoot.transform,
                            "Box",
                            new Vector3(0f, 0.3f, 0f),
                            new Vector3(0.7f, 0.5f, 0.55f),
                            _chestMaterial);
                    }
                    else
                    {
                        ModelLibrary.SpawnFitted(
                            chestRoot.transform,
                            "chest_lid",
                            new Vector3(0f, 0.42f, 0f),
                            0.72f,
                            true,
                            0f);
                    }

                    _pickupViews.Add(chestRoot.transform);
                    continue;
                }

                GameObject cluster = new GameObject("Coins");
                cluster.transform.SetParent(_root, false);
                cluster.transform.localPosition = position;

                for (int coin = 0; coin < 3; coin++)
                {
                    float angle = coin * 2.1f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.34f, 0.22f, Mathf.Sin(angle) * 0.34f);
                    Primitives.Sphere(cluster.transform, "Coin", offset, 0.22f, _coinMaterial);
                }

                RoomMarker clusterMarker = cluster.AddComponent<RoomMarker>();
                clusterMarker.Room = pickup.Room;

                _pickupViews.Add(cluster.transform);
            }
        }

        private void BuildMonsters()
        {
            for (int i = 0; i < _run.Monsters.Count; i++)
            {
                Monster monster = _run.Monsters[i];

                GameObject monsterRoot = new GameObject("Monster");
                monsterRoot.transform.SetParent(_root, false);
                monsterRoot.transform.localPosition = RoomPosition(monster.Room);

                string model = i % 2 == 0 ? "goblin" : "skeleton";
                GameObject view = ModelLibrary.SpawnFitted(monsterRoot.transform, model, Vector3.zero, 1.35f, true, 180f);

                if (view == null)
                {
                    Primitives.Capsule(
                        monsterRoot.transform,
                        "Body",
                        new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.5f, 0.55f, 0.5f),
                        _monsterMaterial);
                }

                _monsterViews.Add(monsterRoot.transform);
            }
        }

        // ---------- каждый кадр ----------

        private void UpdateVisuals()
        {
            if (_player != null)
            {
                _player.position = Vector3.MoveTowards(
                    _player.position,
                    RoomPosition(_run.PlayerRoom),
                    Time.deltaTime * 14f);
            }

            for (int i = 0; i < _run.Monsters.Count && i < _monsterViews.Count; i++)
            {
                Monster monster = _run.Monsters[i];
                Transform view = _monsterViews[i];
                if (view == null) continue;

                bool visible = monster.Alive && _revealed.Contains(monster.Room);
                view.gameObject.SetActive(visible);
                if (!visible) continue;

                view.position = Vector3.MoveTowards(
                    view.position,
                    RoomPosition(monster.Room),
                    Time.deltaTime * 10f);
            }

            for (int i = 0; i < _run.Pickups.Count && i < _pickupViews.Count; i++)
            {
                Pickup pickup = _run.Pickups[i];
                Transform view = _pickupViews[i];
                if (view != null) view.gameObject.SetActive(!pickup.Taken && _revealed.Contains(pickup.Room));
            }
        }

        // ---------- туман войны ----------

        private void RevealFrom(int room)
        {
            _revealed.Add(room);

            IReadOnlyList<int> links = _maze.Links(room);
            for (int i = 0; i < links.Count; i++) _revealed.Add(links[i]);
        }

        private void UpdateVisibility()
        {
            if (_run.PlayerRoom != _lastPlayerRoom)
            {
                _lastPlayerRoom = _run.PlayerRoom;
                RevealFrom(_lastPlayerRoom);
            }

            for (int room = 0; room < _roomObjects.Count; room++)
            {
                GameObject view = _roomObjects[room];
                if (view != null) view.SetActive(_revealed.Contains(room));
            }

            for (int i = 0; i < _corridorObjects.Count; i++)
            {
                Maze.Edge edge = _corridorEdges[i];
                _corridorObjects[i].SetActive(_revealed.Contains(edge.A) && _revealed.Contains(edge.B));
            }
        }

        private void TryClickMove(Vector2 mouse)
        {
            Ray ray = _camera.ScreenPointToRay(mouse);
            RaycastHit[] hits = Physics.RaycastAll(ray, 300f);
            Array.Sort(hits, CompareByDistance);

            for (int i = 0; i < hits.Length; i++)
            {
                RoomMarker marker = hits[i].collider.GetComponentInParent<RoomMarker>();
                if (marker == null) continue;

                if (marker.Room == _run.PlayerRoom) return;
                if (!_maze.AreLinked(_run.PlayerRoom, marker.Room)) return;

                DoAction(() => _run.TryMove(marker.Room));
                return;
            }
        }

        private static int CompareByDistance(RaycastHit a, RaycastHit b)
        {
            return a.distance.CompareTo(b.distance);
        }

        // ---------- действия ----------

        private void DoAction(Func<bool> action)
        {
            if (_run == null || _run.Over) return;
            action();
        }

        private bool Escape()
        {
            _run.EscapeByBoat();
            return true;
        }

        private Vector3 RoomPosition(int room)
        {
            GridPos p = _maze.Rooms[room];
            return new Vector3(p.X * Spacing, 0f, p.Y * Spacing);
        }

        // ---------- сцена ----------

        private void EnsureCamera()
        {
            _camera = Camera.main;
            if (_camera != null) return;

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            _camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        private void EnsureLight()
        {
            Light light = FindAnyObjectByType<Light>();
            if (light == null)
            {
                var go = new GameObject("Sun");
                light = go.AddComponent<Light>();
            }

            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -34f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f);
        }

        private void FrameCamera()
        {
            Vector3 center = new Vector3(
                (_maze.Width - 1) * Spacing * 0.5f,
                0f,
                (_maze.Height - 1) * Spacing * 0.5f);

            _camera.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            _camera.transform.position = center - _camera.transform.forward * 45f;

            float pitch = CameraPitch * Mathf.Deg2Rad;
            float boardHeight = (_maze.Height - 1) * Spacing * Mathf.Sin(pitch) + 2.2f * Mathf.Cos(pitch);
            float boardWidth = (_maze.Width - 1) * Spacing + 2.2f;

            float sizeForHeight = boardHeight * 0.58f;
            float sizeForWidth = boardWidth * 0.58f / Mathf.Max(0.2f, _camera.aspect);

            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.05f, 0.09f, 0.14f);
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 250f;
        }

        private void CreateMaterials()
        {
            if (_tileMaterial != null) return;

            _tileMaterial = Primitives.CreateMaterial(new Color(0.82f, 0.72f, 0.52f));
            _corridorMaterial = Primitives.CreateMaterial(new Color(0.70f, 0.60f, 0.42f));
            _shipMaterial = Primitives.CreateMaterial(new Color(0.28f, 0.44f, 0.62f));
            _playerMaterial = Primitives.CreateMaterial(new Color(0.86f, 0.26f, 0.20f));
            _monsterMaterial = Primitives.CreateMaterial(new Color(0.46f, 0.24f, 0.62f));
            _chestMaterial = Primitives.CreateMaterial(new Color(0.96f, 0.76f, 0.16f));
            _coinMaterial = Primitives.CreateMaterial(new Color(1.00f, 0.86f, 0.32f));
            _sailMaterial = Primitives.CreateMaterial(new Color(0.93f, 0.90f, 0.82f));
        }

        // ---------- интерфейс ----------

        private Rect HudRect
        {
            get { return new Rect(PanelX, PanelY, PanelWidth, _hudHeight); }
        }

        private void RebuildHud()
        {
            if (_run == null) return;

            _hudLines.Clear();
            _hudButtons.Clear();

            _hudLines.Add("HP: " + _run.Hp + " / " + _run.MaxHp);
            _hudLines.Add("Ход: " + _run.Turn + " / " + DeadlineTurns);
            _hudLines.Add("На руках: " + _run.Loot);
            _hudLines.Add("На корабле: " + _run.BankedLoot);
            _hudLines.Add("Монстров: " + _run.MonstersDefeated + ", сундуков: " + _run.ChestsOpened);

            if (_run.Over)
            {
                _hudLines.Add("Вылазка окончена: " + _run.OverReason);
                _hudLines.Add("Итог на корабле: " + _run.BankedLoot);
            }
            else
            {
                _hudLines.Add("Клик по соседней комнате — шаг.");
            }

            float y = PanelY + Padding + _hudLines.Count * LineHeight + 8f;

            if (_run.Over)
            {
                AddButton(ref y, "Новая вылазка", NewRun);
            }
            else
            {
                if (_run.HasChest(_run.PlayerRoom))
                    AddButton(ref y, "Открыть сундук (ход)", _run.OpenChestHere);

                AddButton(ref y, "Переждать ход (пробел)", _run.Wait);

                if (_run.HasRouteToShip())
                    AddButton(ref y, "Вернуться на корабль", _run.ReturnToShip);
                else
                    AddButton(ref y, "Сбежать на шлюпке", Escape);
            }

            _hudHeight = y - PanelY + Padding;
        }

        private void AddButton(ref float y, string label, Func<bool> action)
        {
            _hudButtons.Add(new HudButton
            {
                Rect = new Rect(PanelX + Padding, y, PanelWidth - Padding * 2f, ButtonHeight),
                Label = label,
                Action = action
            });

            y += ButtonHeight + 6f;
        }

        private bool NewRun()
        {
            Seed++;
            Build();
            return true;
        }

        private void HandleHudClick(Vector2 guiPoint)
        {
            for (int i = 0; i < _hudButtons.Count; i++)
            {
                if (!_hudButtons[i].Rect.Contains(guiPoint)) continue;

                DoAction(_hudButtons[i].Action);
                return;
            }
        }

        private void OnGUI()
        {
            if (_run == null || _hudLines.Count == 0) return;

            GUI.Box(HudRect, string.Empty);

            float y = PanelY + Padding;

            for (int i = 0; i < _hudLines.Count; i++)
            {
                GUI.Label(new Rect(PanelX + Padding, y, PanelWidth - Padding * 2f, LineHeight), _hudLines[i]);
                y += LineHeight;
            }

            for (int i = 0; i < _hudButtons.Count; i++)
            {
                GUI.Button(_hudButtons[i].Rect, _hudButtons[i].Label);
            }
        }
    }
}
