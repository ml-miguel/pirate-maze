using System;
using System.Collections.Generic;
using PirateMaze.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PirateMaze.View
{
    /// <summary>
    /// Экран вылазки от первого лица: пошаговые шаги по клеткам, повороты
    /// бесплатные, шаг стоит хода. Переключатель C — вид от третьего лица.
    /// </summary>
    public sealed class GameView : MonoBehaviour
    {
        [Header("Лабиринт")]
        public int Seed = 2024;
        public int MazeWidth = 16;
        public int MazeHeight = 12;
        public float ExtraEdgeRatio = 0.05f;

        [Header("Вылазка")]
        public int DeadlineTurns = 55;

        [Header("Камера")]
        public bool FirstPerson = false;
        public float CameraFov = 42f;
        public float EyeHeight = 1.55f;
        public float ThirdPersonBack = 5.0f;
        public float ThirdPersonHeight = 6.5f;
        public float ThirdPersonLookAt = 0.5f;
        public float CameraLerp = 8f;

        [Header("Пират")]
        public float HatSize = 0.45f;
        public float HatLift = 0.55f;

        private const float Spacing = 3.4f;
        private const float WallHeight = 3.0f;
        private const float WallThickness = 0.16f;

        private const float PanelX = 12f;
        private const float PanelY = 12f;
        private const float PanelWidth = 300f;
        private const float LineHeight = 22f;
        private const float ButtonHeight = 28f;
        private const float Padding = 10f;

        private static readonly GridPos[] FacingDirs =
        {
            new GridPos(0, 1),
            new GridPos(1, 0),
            new GridPos(0, -1),
            new GridPos(-1, 0)
        };

        private Maze _maze;
        private RunSession _run;

        private Transform _root;
        private Transform _player;
        private int _facing;

        private readonly List<Transform> _monsterViews = new List<Transform>();        private readonly List<Animator> _monsterAnimators = new List<Animator>();
        private Animator _playerAnimator;

        private static readonly string[] _wallVariants = { "Hedge", "WallA", "WallB", "WallC" };
        private static readonly string[] _rockVariants = { "Rock", "RockA", "RockB", "RockC" };
        private static readonly string[] _thicketVariants = { "CellThicket", "ThicketA", "ThicketB", "ThicketC" };
        private readonly List<Transform> _pickupViews = new List<Transform>();
        private readonly List<bool> _pickupIsChest = new List<bool>();
        private readonly Dictionary<int, ChestView> _chestViews = new Dictionary<int, ChestView>();
        private float _openTimer;
        private readonly List<GameObject> _roomObjects = new List<GameObject>();
        private readonly HashSet<int> _revealed = new HashSet<int>();

        private ExpeditionMap _map;
        private bool _showMap;
        private int _mapSeenRoom = -1;
        private int _mapSeenFacing = -1;
        private int _lastPlayerRoom = -1;

        private readonly List<string> _hudLines = new List<string>();
        private readonly List<HudButton> _hudButtons = new List<HudButton>();
        private float _hudHeight;

        private Camera _camera;
        private Light _torch;

        private Material _tileMaterial;
        private Material _dirtMaterial;
        private Material _waterMaterial;
        private Material _wallMaterial;
        private Material _ceilingMaterial;
        private Material _shipMaterial;
        private Material _playerMaterial;
        private Material _monsterMaterial;
        private Material _chestMaterial;
        private Material _coinMaterial;
        private Material _sailMaterial;
        private Material _coastMaterial;
        private Material _groundMaterial;
        private Material _foamMaterial;
        private Material _shallowMaterial;

        private struct HudButton
        {
            public Rect Rect;
            public string Label;
            public Texture2D Icon;
            public Func<bool> Action;
        }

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
            UpdateUiViewport();
            UpdateVisuals();
            RebuildHud();

            // HUD обрабатываем и после конца вылазки: кнопка перезапуска живёт там.
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mouse = Mouse.current.position.ReadValue();
                var guiPoint = new Vector2(mouse.x, Screen.height - mouse.y);
                HandleHudClick(guiPoint);
            }

            if (_run.Over)
            {
                if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) NewRun();
                return;
            }

            HandleKeyboard();
        }

        private void LateUpdate()
        {
            if (_run == null || _camera == null) return;

            // В предпросмотре камера рисует ровно ту же вертикальную область,
            // что и интерфейс, иначе кадр и HUD расходятся.
            if (PortraitPreview && Screen.width > 0 && Screen.height > 0)
            {
                _camera.rect = new Rect(
                    _uiViewport.x / Screen.width,
                    0f,
                    _uiViewport.width / Screen.width,
                    1f);
            }

            UpdateCamera();
        }

        // ---------- ввод ----------

        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.qKey.wasPressedThisFrame) Turn(-1);
            if (keyboard.eKey.wasPressedThisFrame) Turn(1);

            if (keyboard.cKey.wasPressedThisFrame)
            {
                FirstPerson = !FirstPerson;
                if (_player != null) _player.gameObject.SetActive(!FirstPerson);
            }

            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) TryStep(_facing);
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) TryStep(_facing + 2);
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) TryStep(_facing + 3);
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) TryStep(_facing + 1);

            if (keyboard.spaceKey.wasPressedThisFrame) DoAction(_run.Wait);
            if (keyboard.fKey.wasPressedThisFrame) DoAction(OpenChest);
            if (keyboard.mKey.wasPressedThisFrame) _showMap = !_showMap;
        }

        private void Turn(int delta)
        {
            _facing = (_facing + delta + 4) % 4;
        }

        /// <summary>Стартовый взгляд — в проход, а не в стену вплотную.</summary>
        private int OpenFacing(int room)
        {
            for (int side = 0; side < 4; side++)
            {
                if (NeighbourRoom(room, side) >= 0) return side;
            }
            return 0;
        }

        private void TryStep(int direction)
        {
            int target = NeighbourRoom(_run.PlayerRoom, direction);
            if (target < 0) return;

            DoAction(() => _run.TryMove(target));
        }

        private int NeighbourRoom(int room, int direction)
        {
            GridPos step = FacingDirs[((direction % 4) + 4) % 4];
            GridPos from = _maze.Rooms[room];
            GridPos to = from.Plus(step);

            if (!_maze.InBounds(to.X, to.Y)) return -1;

            int neighbour = _maze.IndexOf(to.X, to.Y);
            return _maze.AreLinked(room, neighbour) ? neighbour : -1;
        }

        // ---------- построение ----------

        private void Build()
        {
            if (_root != null) Destroy(_root.gameObject);

            _monsterViews.Clear();
            _monsterAnimators.Clear();
            _pickupViews.Clear();
            _pickupIsChest.Clear();
            _chestViews.Clear();
            _openTimer = 0f;
            _roomObjects.Clear();
            _revealed.Clear();
            _lastPlayerRoom = -1;
            _facing = 0;

            _root = new GameObject("Maze").transform;

            _maze = MazeGenerator.Generate(new MazeGenConfig(MazeWidth, MazeHeight, Seed, ExtraEdgeRatio));

            Dungeon dungeon = DungeonBuilder.Build(_maze, new DungeonConfig { Seed = Seed + 1 });

            FighterStats pirate = Balance.Player(1);
            _run = new RunSession(_maze, new ShipDeadlinePressure(DeadlineTurns), pirate.MaxHp, 1, new Rng(Seed));
            _run.ApplyDungeon(dungeon);

            // Карта создаётся после наполнения: подсказка указывает на самый
            // дальний сундук, то есть на настоящую цель вылазки.
            _map = new ExpeditionMap(_maze.RoomCount, TreasureHintRoom(), 3);
            _mapSeenRoom = -1;
            _mapSeenFacing = -1;

            _facing = OpenFacing(_run.PlayerRoom);

            BuildCells();
            BuildIsland();
            BuildShore();
            BuildSea();
            BuildPickups();
            BuildMonsters();
            BuildPlayer();

            RevealFrom(_run.PlayerRoom);
            _lastPlayerRoom = _run.PlayerRoom;

            RebuildHud();
            UpdateCamera();
        }

        /// <summary>
        /// Остров: открытые клетки — песок, закрытые — скалы и заросли.
        /// Ни стен, ни потолка: границу держат непроходимые клетки.
        /// </summary>
        private void BuildCells()
        {
            for (int room = 0; room < _maze.RoomCount; room++)
            {
                GameObject roomRoot = new GameObject("Cell " + room);
                roomRoot.transform.SetParent(_root, false);
                roomRoot.transform.localPosition = RoomPosition(room);

                _roomObjects.Add(roomRoot);

                if (!_maze.IsOpen(room))
                {
                    if (!_maze.IsLand(room)) continue; // море: пусто, воду рисует отдельная плоскость

                    var rng = new Rng(room * 7919 + 13);

                    // Непроходимая клетка — это заросли или скала. Заросли делают
                    // остров закрытым: сквозь них не видно, и он не выглядит пустым.
                    string blocker = rng.NextDouble() < 0.65
                        ? _thicketVariants[rng.Next(_thicketVariants.Length)]
                        : _rockVariants[rng.Next(_rockVariants.Length)];

                    Spawn(blocker, roomRoot.transform, Vector3.zero, rng.Next(4) * 90f);
                    continue;
                }

                BuildDecor(roomRoot.transform, room);
            }

            BuildHedges();
        }

        /// <summary>Пена по линии воды и прозрачная отмель перед ней.</summary>
        private void BuildShore()
        {
            // Уровень моря: остров опускается до -0.45, а поверхность воды на -0.41,
            // поэтому видимая кромка лежит примерно в 0.85 м от береговой петли.
            const float seaLevel = -0.41f;
            float lineOffset = 0.85f;

            ShoreMesh.Build(_maze, Spacing, 0.05f, seaLevel, lineOffset, 3f, out Mesh foam, out Mesh shallow);

            AddMesh("Foam", foam, _foamMaterial);
            AddMesh("Shallow", shallow, _shallowMaterial);

            var foamMotion = GameObject.Find("Foam");
            if (foamMotion != null) foamMotion.AddComponent<UvScroll>().Configure(new Vector2(0.05f, 0f));
        }

        private void AddMesh(string name, Mesh mesh, Material material)
        {
            if (mesh == null) return;

            var host = new GameObject(name);
            host.transform.SetParent(_root, false);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            host.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Остров одной поверхностью: плато плавно уходит под воду, шва нет.</summary>
        private void BuildIsland()
        {
            Mesh mesh = IslandMesh.Build(_maze, Spacing, 0.05f, -0.45f, 1.3f, 3f);
            if (mesh == null) return;

            var host = new GameObject("Island");
            host.transform.SetParent(_root, false);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            host.AddComponent<MeshRenderer>().sharedMaterial = _groundMaterial;
        }

        /// <summary>Клетка касается воды — значит у неё влажный песок.</summary>
        private bool TouchesWater(int room)
        {
            for (int side = 0; side < 4; side++)
            {
                GridPos dir = FacingDirs[side];
                GridPos p = _maze.Rooms[room].Plus(dir);

                if (!_maze.InBounds(p.X, p.Y)) return true;
                if (_maze.IsWater(_maze.IndexOf(p.X, p.Y))) return true;
            }

            return false;
        }

        private void BuildHedges()
        {
            for (int room = 0; room < _maze.RoomCount; room++)
            {
                if (!_maze.IsOpen(room)) continue;

                for (int side = 0; side < 4; side++)
                {
                    if (NeighbourRoom(room, side) >= 0) continue;

                    GridPos dir = FacingDirs[side];
                    GridPos p = _maze.Rooms[room].Plus(dir);
                    if (!_maze.InBounds(p.X, p.Y)) continue;

                    int other = _maze.IndexOf(p.X, p.Y);
                    if (!_maze.IsOpen(other) || other < room) continue;

                    Vector3 offset = new Vector3(dir.X, 0f, dir.Y) * (Spacing * 0.5f);
                    float yaw = dir.X != 0f ? 90f : 0f;

                    var rng = new Rng(room * 131 + side * 17 + 5);
                    string wall = _wallVariants[rng.Next(_wallVariants.Length)];

                    Spawn(wall, _root, RoomPosition(room) + offset, yaw);
                }
            }
        }

        /// <summary>Море вокруг острова: без него плиты висят в небе.</summary>
        /// <summary>Мелкий декор по углам открытых клеток: оживляет песок, но не мешает ходить.</summary>
        private void BuildDecor(Transform parent, int room)
        {
            if (room == _maze.ShipRoom) return;

            var rng = new Rng(room * 31 + 7);

            // Остров должен выглядеть заросшим, а не пустым: декор почти в каждой клетке,
            // иногда по два предмета в разных углах.
            if (rng.NextDouble() > 0.72) return;

            int count = rng.NextDouble() < 0.4 ? 2 : 1;
            int corner = rng.Next(4);

            for (int i = 0; i < count; i++)
            {
                string prefab = rng.Next(3) == 0 ? "Palm" : (rng.Next(2) == 0 ? "Pebble" : "Bush");
                float scale = 0.25f + (float)rng.NextDouble() * 0.25f;

                int index = (corner + i) % 4;

                var offset = new Vector3(
                    index == 0 || index == 2 ? -1.05f : 1.05f,
                    0f,
                    index < 2 ? -1.05f : 1.05f);

                GameObject decor = Spawn(prefab, parent, offset, rng.Next(4) * 90f);
                if (decor != null) decor.transform.localScale = Vector3.one * scale;
            }
        }

        private void BuildSea()
        {
            Vector3 center = new Vector3(
                (_maze.Width - 1) * Spacing * 0.5f,
                -0.45f,
                (_maze.Height - 1) * Spacing * 0.5f);

            GameObject sea = Spawn("Sea", _root, center, 0f);
            if (sea == null) return;

            sea.AddComponent<WaterMotion>();

            var seaRenderer = sea.GetComponentInChildren<Renderer>();
            Texture2D water = Resources.Load<Texture2D>("Textures/water");

            if (seaRenderer != null && water != null)
            {
                Material seaMaterial = seaRenderer.material;
                seaMaterial.SetTexture("_BaseMap", water);
                seaMaterial.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
                seaMaterial.SetColor("_BaseColor", new Color(0.80f, 0.95f, 0.95f));

                sea.AddComponent<UvScroll>().Configure(new Vector2(0.012f, 0.007f));
            }

            float size = Mathf.Max(_maze.Width, _maze.Height) * Spacing * 4f / 120f;
            sea.transform.localScale = new Vector3(size, 1f, size);
        }

        private void BuildObstacle(Transform parent, int room)
        {
            Primitives.Cube(
                parent,
                "Dirt",
                new Vector3(0f, -0.05f, 0f),
                new Vector3(Spacing, 0.2f, Spacing),
                _dirtMaterial);

            var rng = new Rng(room * 7919 + 13);
            int kind = rng.Next(3);

            string model = kind == 0 ? "palm" : (kind == 1 ? "rock" : "bush");
            float height = kind == 0 ? 3.0f : (kind == 1 ? 1.7f : 1.1f);
            float yaw = rng.Next(4) * 90f;

            GameObject view = ModelLibrary.SpawnFitted(parent, model, Vector3.zero, height, true, yaw);

            if (view == null)
            {
                Primitives.Cube(
                    parent,
                    "Rock",
                    new Vector3(0f, 0.6f, 0f),
                    new Vector3(1.7f, 1.2f, 1.7f),
                    _wallMaterial);
            }
        }

        private void BuildWall(Transform parent, int side)
        {
            GridPos dir = FacingDirs[side];
            Vector3 offset = new Vector3(dir.X, 0f, dir.Y) * (Spacing * 0.5f);

            bool alongX = dir.X != 0;

            Vector3 size = alongX
                ? new Vector3(WallThickness, WallHeight, Spacing)
                : new Vector3(Spacing, WallHeight, WallThickness);

            Primitives.Cube(parent, "Wall", offset + new Vector3(0f, WallHeight * 0.5f, 0f), size, _wallMaterial)
                .AddComponent<Blocker>();
        }

        private void BuildPlayer()
        {
            GameObject playerRoot = new GameObject("PirateRoot");
            playerRoot.transform.SetParent(_root, false);
            playerRoot.transform.localPosition = RoomPosition(_run.PlayerRoom);

            if (Spawn("Pirate", playerRoot.transform, Vector3.zero, 0f) == null)
            {
                Primitives.Capsule(
                    playerRoot.transform,
                    "Body",
                    new Vector3(0f, 0.65f, 0f),
                    new Vector3(0.55f, 0.6f, 0.55f),
                    _playerMaterial);
            }

            playerRoot.SetActive(!FirstPerson);
            _player = playerRoot.transform;
            _playerAnimator = playerRoot.GetComponentInChildren<Animator>();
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
                    chestRoot.transform.localPosition = position + new Vector3(0.45f, 0f, 0.35f);

                    GameObject chest = Spawn("Chest", chestRoot.transform, Vector3.zero, 0f);
                    if (chest == null)
                    {
                        Primitives.Cube(
                            chestRoot.transform,
                            "Box",
                            new Vector3(0f, 0.3f, 0f),
                            new Vector3(0.7f, 0.5f, 0.55f),
                            _chestMaterial);
                    }

                    _pickupViews.Add(chestRoot.transform);
                    _pickupIsChest.Add(true);

                    ChestView chestView = chestRoot.GetComponentInChildren<ChestView>();
                    if (chestView != null) _chestViews[pickup.Room] = chestView;

                    continue;
                }

                GameObject cluster = new GameObject("Coins");
                cluster.transform.SetParent(_root, false);
                cluster.transform.localPosition = position;

                for (int coin = 0; coin < 3; coin++)
                {
                    float angle = coin * 2.1f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.34f, 0.02f, Mathf.Sin(angle) * 0.34f);

                    if (Spawn("Coin", cluster.transform, offset, angle * Mathf.Rad2Deg) == null)
                    {
                        Primitives.Sphere(cluster.transform, "Coin", offset, 0.22f, _coinMaterial);
                    }
                }

                _pickupViews.Add(cluster.transform);
                _pickupIsChest.Add(false);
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

                string prefab = i % 2 == 0 ? "MonsterGoblin" : "MonsterSkeleton";
                float yaw = i % 2 == 0 ? 180f : 0f;

                if (Spawn(prefab, monsterRoot.transform, Vector3.zero, yaw) == null)
                {
                    Primitives.Capsule(
                        monsterRoot.transform,
                        "Body",
                        new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.5f, 0.55f, 0.5f),
                        _monsterMaterial);
                }

                _monsterViews.Add(monsterRoot.transform);
                _monsterAnimators.Add(monsterRoot.GetComponentInChildren<Animator>());
            }
        }

        // ---------- каждый кадр ----------

        private void UpdateCamera()
        {
            Vector3 roomPosition = RoomPosition(_run.PlayerRoom);
            Quaternion look = Quaternion.Euler(0f, _facing * 90f, 0f);

            Vector3 targetPosition;
            Quaternion targetRotation;

            if (FirstPerson)
            {
                targetPosition = roomPosition + Vector3.up * EyeHeight;
                targetRotation = look;
            }
            else
            {
                Vector3 head = roomPosition + Vector3.up * ThirdPersonLookAt;
                Vector3 desired = roomPosition + Vector3.up * ThirdPersonHeight + look * Vector3.back * ThirdPersonBack;

                Vector3 delta = desired - head;
                float distance = delta.magnitude;

                RaycastHit hit;
                if (Physics.SphereCast(head, 0.22f, delta.normalized, out hit, distance, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<Blocker>() != null)
                        desired = head + delta.normalized * Mathf.Max(0.35f, hit.distance - 0.05f);
                }

                targetPosition = desired;
                targetRotation = Quaternion.LookRotation(head - targetPosition);
            }

            float speed = CameraLerp * Time.deltaTime;
            _camera.transform.position = Vector3.Lerp(_camera.transform.position, targetPosition, speed);
            _camera.transform.rotation = Quaternion.Slerp(_camera.transform.rotation, targetRotation, speed);

            if (_torch != null) _torch.transform.position = targetPosition + _camera.transform.forward * 0.4f;
        }

        private void UpdateVisuals()
        {
            if (_player != null)
            {
                _player.position = Vector3.Lerp(_player.position, RoomPosition(_run.PlayerRoom), Time.deltaTime * 12f);

                float lean = 0f;

                if (_openTimer > 0f)
                {
                    _openTimer -= Time.deltaTime;
                    float progress = 1f - Mathf.Clamp01(_openTimer / 0.7f);
                    lean = Mathf.Sin(progress * Mathf.PI) * 22f;
                }

                _player.rotation = Quaternion.Euler(0f, _facing * 90f, 0f) * Quaternion.Euler(lean, 0f, 0f);
            }

            for (int i = 0; i < _run.Monsters.Count && i < _monsterViews.Count; i++)
            {
                Monster monster = _run.Monsters[i];
                Transform view = _monsterViews[i];
                if (view == null) continue;

                bool visible = monster.Alive && CanSee(RoomPosition(monster.Room) + Vector3.up * 0.6f);
                view.gameObject.SetActive(visible);
                if (!visible) continue;

                view.position = Vector3.Lerp(view.position, RoomPosition(monster.Room), Time.deltaTime * 10f);

                Vector3 toPlayer = RoomPosition(_run.PlayerRoom) - view.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.001f) view.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            }

            for (int i = 0; i < _run.Pickups.Count && i < _pickupViews.Count; i++)
            {
                Pickup pickup = _run.Pickups[i];
                Transform view = _pickupViews[i];
                if (view == null) continue;

                bool isChest = _pickupIsChest[i];

                // Открытый сундук остаётся на месте: он теперь часть мира.
                bool active = _revealed.Contains(pickup.Room) && (isChest || !pickup.Taken);
                view.gameObject.SetActive(active);
            }

            UpdateAnimators();
        }

        /// <summary>Анимация шага включается, пока персонаж догоняет свою клетку.</summary>
        private void UpdateAnimators()
        {
            if (_playerAnimator != null && _player != null)
            {
                float distance = Vector3.Distance(_player.position, RoomPosition(_run.PlayerRoom));
                _playerAnimator.SetBool("Walking", distance > 0.05f);
            }

            for (int i = 0; i < _monsterViews.Count && i < _monsterAnimators.Count; i++)
            {
                Animator animator = _monsterAnimators[i];
                if (animator == null) continue;

                float distance = Vector3.Distance(_monsterViews[i].position, RoomPosition(_run.Monsters[i].Room));
                animator.SetBool("Walking", distance > 0.05f);
            }
        }

        /// <summary>
        /// Туман скрывает только содержимое комнат. Архитектуру рисуем всегда:
        /// в первом лице стены сами ограничивают обзор, а спрятанная комната
        /// оставляла бы дыру в пустоту в конце коридора.
        /// </summary>
        /// <summary>
        /// Прямая видимость: взгляд перекрывают только стены и потолок.
        /// Скрывать монстра просто по расстоянию нельзя — он пропадал на глазах.
        /// </summary>
        private bool CanSee(Vector3 point)
        {
            if (_camera == null) return false;

            Vector3 eye = _camera.transform.position;
            Vector3 delta = point - eye;
            float distance = delta.magnitude;

            if (distance < 0.01f) return true;
            if (distance > 40f) return false;

            RaycastHit hit;
            if (!Physics.Raycast(eye, delta / distance, out hit, distance)) return true;

            return hit.collider.GetComponentInParent<Blocker>() == null;
        }

        private void UpdateVisibility()
        {
            if (_run.PlayerRoom != _lastPlayerRoom)
            {
                _lastPlayerRoom = _run.PlayerRoom;
                RevealFrom(_lastPlayerRoom);
            }

            if (_map == null) return;

            if (_run.PlayerRoom == _mapSeenRoom && _facing == _mapSeenFacing) return;

            _mapSeenRoom = _run.PlayerRoom;
            _mapSeenFacing = _facing;
            _map.Observe(_maze, _mapSeenRoom, _mapSeenFacing);
        }

        /// <summary>Сундук дальше всех от корабля — на него и указывает карта.</summary>
        private int TreasureHintRoom()
        {
            int best = -1;
            int bestDistance = -1;

            for (int i = 0; i < _run.Pickups.Count; i++)
            {
                Pickup pickup = _run.Pickups[i];
                if (!pickup.IsChest) continue;

                int distance = _maze.DistanceFromShip[pickup.Room];
                if (distance <= bestDistance) continue;

                bestDistance = distance;
                best = pickup.Room;
            }

            if (best >= 0) return best;

            for (int room = 0; room < _maze.RoomCount; room++)
            {
                if (!_maze.IsOpen(room)) continue;
                if (_maze.DistanceFromShip[room] <= bestDistance) continue;

                bestDistance = _maze.DistanceFromShip[room];
                best = room;
            }

            return best;
        }

        private void RevealFrom(int room)
        {
            _revealed.Add(room);

            IReadOnlyList<int> links = _maze.Links(room);
            for (int i = 0; i < links.Count; i++) _revealed.Add(links[i]);
        }

        // ---------- сцена ----------

        private void EnsureCamera()
        {
            _camera = Camera.main;

            if (_camera == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            _camera.orthographic = false;
            _camera.fieldOfView = CameraFov;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 120f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.52f, 0.74f, 0.92f);
        }

        private void EnsureLight()
        {
            Light sun = FindAnyObjectByType<Light>();
            if (sun == null)
            {
                var go = new GameObject("Sun");
                sun = go.AddComponent<Light>();
            }

            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.60f);

            var torchObject = new GameObject("Torch");
            torchObject.transform.SetParent(transform, false);

            _torch = torchObject.AddComponent<Light>();
            _torch.type = LightType.Point;
            _torch.range = 0f;
            _torch.intensity = 0f;
            _torch.color = new Color(1f, 0.86f, 0.66f);
            _torch.shadows = LightShadows.Soft;
        }

        private void CreateMaterials()
        {
            if (_tileMaterial != null) return;

            _tileMaterial = Primitives.CreateMaterial(Color.white);

            Texture2D sand = Resources.Load<Texture2D>("Textures/sand");
            if (sand != null)
            {
                _tileMaterial.SetTexture("_BaseMap", sand);
                _tileMaterial.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
                _tileMaterial.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.78f));
            }

            Texture2D sandNormal = Resources.Load<Texture2D>("Textures/sand_normal");
            if (sandNormal != null)
            {
                _tileMaterial.SetTexture("_BumpMap", sandNormal);
                _tileMaterial.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
                if (_tileMaterial.HasProperty("_BumpScale")) _tileMaterial.SetFloat("_BumpScale", 0.45f);
                _tileMaterial.EnableKeyword("_NORMALMAP");
            }
            _dirtMaterial = Primitives.CreateMaterial(new Color(0.48f, 0.40f, 0.30f));
            _waterMaterial = Primitives.CreateMaterial(new Color(0.16f, 0.42f, 0.56f));
            _wallMaterial = Primitives.CreateMaterial(new Color(0.34f, 0.31f, 0.28f));
            _ceilingMaterial = Primitives.CreateMaterial(new Color(0.18f, 0.17f, 0.17f));
            _shipMaterial = Primitives.CreateMaterial(new Color(0.28f, 0.44f, 0.62f));
            _playerMaterial = Primitives.CreateMaterial(new Color(0.86f, 0.26f, 0.20f));
            _monsterMaterial = Primitives.CreateMaterial(new Color(0.46f, 0.24f, 0.62f));
            _chestMaterial = Primitives.CreateMaterial(new Color(0.96f, 0.76f, 0.16f));
            _coinMaterial = Primitives.CreateMaterial(new Color(1.00f, 0.86f, 0.32f));
            _sailMaterial = Primitives.CreateMaterial(new Color(0.93f, 0.90f, 0.82f));

            _coastMaterial = Primitives.CreateMaterial(Color.white);

            Texture2D wet = Resources.Load<Texture2D>("Textures/sand_wet");
            if (wet != null)
            {
                _coastMaterial.SetTexture("_BaseMap", wet);
                _coastMaterial.SetColor("_BaseColor", Color.white);
            }

            _groundMaterial = Primitives.CreateMaterial(Color.white);

            Texture2D dry = Resources.Load<Texture2D>("Textures/sand_dry");
            if (dry != null)
            {
                _groundMaterial.SetTexture("_BaseMap", dry);
                _groundMaterial.SetColor("_BaseColor", Color.white);
            }

            _foamMaterial = Primitives.CreateTransparent(Color.white, 1f);

            Texture2D foamTex = Resources.Load<Texture2D>("Textures/foam");
            if (foamTex != null)
            {
                _foamMaterial.SetTexture("_BaseMap", foamTex);
                _foamMaterial.SetTextureScale("_BaseMap", new Vector2(2.5f, 1f));
            }

            _shallowMaterial = Primitives.CreateTransparent(new Color(0.45f, 0.90f, 0.88f), 0.35f);

            Texture2D waterTex = Resources.Load<Texture2D>("Textures/water");
            if (waterTex != null)
            {
                _shallowMaterial.SetTexture("_BaseMap", waterTex);
                _shallowMaterial.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            }
        }

        // ---------- действия ----------

        private void DoAction(Func<bool> action)
        {
            if (_run == null || _run.Over) return;
            action();
        }

        /// <summary>Вскрытие сундука: тратится ход, открывается крышка, пират наклоняется.</summary>
        private bool OpenChest()
        {
            int room = _run.PlayerRoom;

            if (!_run.HasChest(room)) return false;
            if (!_run.OpenChestHere()) return false;

            if (_chestViews.TryGetValue(room, out ChestView chest) && chest != null) chest.Open();

            _openTimer = 0.7f;
            return true;
        }

        private bool Escape()
        {
            _run.EscapeByBoat();
            return true;
        }

        private bool NewRun()
        {
            Seed++;
            Build();
            return true;
        }

        /// <summary>Единственный способ создать объект: клонировать префаб из Resources.</summary>
        private GameObject Spawn(string prefabName, Transform parent, Vector3 position, float yaw)
        {
            GameObject prefab = Resources.Load<GameObject>("Prefabs/" + prefabName);
            if (prefab == null)
            {
                Debug.LogWarning("PirateMaze: нет префаба " + prefabName);
                return null;
            }

            GameObject instance = Instantiate(prefab, parent);
            instance.name = prefabName;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            ModelLibrary.Prepare(instance);
            return instance;
        }

        private Vector3 RoomPosition(int room)
        {
            GridPos p = _maze.Rooms[room];
            return new Vector3(p.X * Spacing, 0f, p.Y * Spacing);
        }

        // ---------- интерфейс ----------

        /// <summary>
        /// Интерфейс считается в опорной сетке 1080x1920 и масштабируется под
        /// экран. Так он одинаков на всех телефонах, а в редакторе можно смотреть
        /// честный вертикальный кадр, не меняя разрешение окна.
        /// </summary>
        private const float UiReferenceWidth = 1080f;
        private const float UiReferenceHeight = 1920f;

        private Rect _uiViewport;
        private Rect _topBar;
        private Rect _hpBar;
        private GUIStyle _style;

        [Header("Интерфейс")]
        public bool PortraitPreview = true;

        private void UpdateUiViewport()
        {
            if (Screen.height <= 0) return;

            if (!PortraitPreview)
            {
                _uiViewport = new Rect(0f, 0f, Screen.width, Screen.height);
                return;
            }

            float height = Screen.height;
            float width = height * (UiReferenceWidth / UiReferenceHeight);

            _uiViewport = new Rect((Screen.width - width) * 0.5f, 0f, width, height);
        }

        private float UiScale
        {
            get { return _uiViewport.height > 0f ? _uiViewport.height / UiReferenceHeight : 1f; }
        }

        private float UiWidth
        {
            get { return _uiViewport.width / UiScale; }
        }

        private Rect ToScreen(Rect rect)
        {
            float scale = UiScale;

            return new Rect(
                _uiViewport.x + rect.x * scale,
                _uiViewport.y + rect.y * scale,
                rect.width * scale,
                rect.height * scale);
        }

        private void RebuildHud()
        {
            if (_run == null) return;

            _hudButtons.Clear();

            float margin = 36f;
            float barHeight = 132f;

            _topBar = new Rect(margin, margin, UiWidth - margin * 2f, barHeight);

            float padding = 26f;
            _hpBar = new Rect(_topBar.x + padding, _topBar.y + barHeight * 0.5f - 22f, _topBar.width * 0.46f, 44f);

            float button = 168f;
            float gap = 32f;
            float bx = UiWidth - margin - button;
            float by = UiReferenceHeight - margin - button;

            if (_run.Over)
            {
                AddTextButton(new Rect((UiWidth - 760f) * 0.5f, UiReferenceHeight * 0.64f, 760f, 124f), "Новая вылазка", NewRun);
                return;
            }

            AddIconButton(new Rect(bx, by, button, button), UiIcons.Map, ToggleMap);
            AddIconButton(new Rect(bx - button - gap, by, button, button), UiIcons.Ship, LeaveIsland);

            if (_run.HasChest(_run.PlayerRoom))
            {
                AddTextButton(new Rect((UiWidth - 620f) * 0.5f, by + 14f, 620f, 140f), "Открыть сундук", OpenChest);
            }
        }

        private void AddIconButton(Rect rect, Texture2D icon, Func<bool> action)
        {
            _hudButtons.Add(new HudButton { Rect = rect, Icon = icon, Action = action });
        }

        private void AddTextButton(Rect rect, string label, Func<bool> action)
        {
            _hudButtons.Add(new HudButton { Rect = rect, Label = label, Action = action });
        }

        private bool ToggleMap()
        {
            _showMap = !_showMap;
            return true;
        }

        /// <summary>Уйти с острова: своим ходом, а если пути нет — шлюпкой.</summary>
        private bool LeaveIsland()
        {
            return _run.HasRouteToShip() ? _run.ReturnToShip() : Escape();
        }

        private void HandleHudClick(Vector2 guiPoint)
        {
            for (int i = 0; i < _hudButtons.Count; i++)
            {
                if (!_hudButtons[i].Rect.Contains(guiPoint)) continue;

                // Без DoAction: перезапуск нужен как раз тогда, когда вылазка уже кончена.
                _hudButtons[i].Action();
                return;
            }
        }

        private void OnGUI()
        {
            if (_run == null) return;

            // В предпросмотре заливаем поля по бокам: иначе там висит старый кадр.
            if (PortraitPreview)
            {
                var backdrop = new Color(0.04f, 0.05f, 0.07f, 1f);

                FillScreen(new Rect(0f, 0f, _uiViewport.x, Screen.height), backdrop);
                FillScreen(new Rect(_uiViewport.xMax, 0f, Screen.width - _uiViewport.xMax, Screen.height), backdrop);
            }

            DrawTopScrim();
            DrawTopBar();
            DrawButtons();

            if (_run.Over) DrawOutcome();

            if (_showMap) DrawMap();
        }

        private static void FillScreen(Rect rect, Color color)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;

            if (_white == null) _white = Texture2D.whiteTexture;

            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _white);
            GUI.color = previous;
        }

        /// <summary>Мягкое затемнение сверху вместо панели: текст читается, блока нет.</summary>
        private void DrawTopScrim()
        {
            const int strips = 14;
            const float height = 340f;
            float stripHeight = height / strips;

            for (int i = 0; i < strips; i++)
            {
                float t = 1f - (float)i / strips;
                float alpha = 0.52f * t * t;

                Fill(new Rect(0f, i * stripHeight, UiWidth, stripHeight + 1f), new Color(0.02f, 0.05f, 0.08f, alpha));
            }
        }

        private void DrawTopBar()
        {
            Fill(_hpBar, new Color(0f, 0f, 0f, 0.42f));

            float ratio = _run.MaxHp > 0 ? Mathf.Clamp01((float)_run.Hp / _run.MaxHp) : 0f;

            Color health = ratio > 0.5f
                ? new Color(0.45f, 0.78f, 0.35f)
                : (ratio > 0.25f ? new Color(0.93f, 0.72f, 0.25f) : new Color(0.86f, 0.28f, 0.22f));

            Fill(new Rect(_hpBar.x, _hpBar.y, _hpBar.width * ratio, _hpBar.height), health);

            Label(new Rect(_hpBar.x, _hpBar.y - 6f, _hpBar.width, _hpBar.height + 12f),
                _run.Hp + " / " + _run.MaxHp, 32f, Color.white, TextAnchor.MiddleCenter);

            float rightEdge = _topBar.xMax - 26f;

            Label(new Rect(rightEdge - 460f, _topBar.y + 16f, 460f, 52f),
                "День " + Mathf.Min(_run.Turn + 1, DeadlineTurns) + " / " + DeadlineTurns,
                34f, new Color(0.90f, 0.94f, 0.98f), TextAnchor.MiddleRight);

            var coinRect = new Rect(rightEdge - 56f, _topBar.y + 76f, 56f, 56f);
            GUI.DrawTexture(ToScreen(coinRect), UiIcons.Coin, ScaleMode.ScaleToFit, true);

            Label(new Rect(coinRect.x - 320f, coinRect.y, 300f, 56f),
                _run.Loot.ToString(), 36f, new Color(0.98f, 0.87f, 0.52f), TextAnchor.MiddleRight);
        }

        private void DrawButtons()
        {
            for (int i = 0; i < _hudButtons.Count; i++)
            {
                HudButton button = _hudButtons[i];

                if (button.Icon == null)
                {
                    Fill(button.Rect, new Color(0.06f, 0.12f, 0.17f, 0.78f));
                    Label(button.Rect, button.Label, 44f, Color.white, TextAnchor.MiddleCenter);
                    continue;
                }

                // Иконка и есть кнопка: только она и мягкая тень под ней.
                Color previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.38f);
                GUI.DrawTexture(
                    ToScreen(new Rect(button.Rect.x, button.Rect.y + button.Rect.height * 0.05f, button.Rect.width, button.Rect.height)),
                    button.Icon, ScaleMode.ScaleToFit, true);
                GUI.color = previous;

                GUI.DrawTexture(ToScreen(button.Rect), button.Icon, ScaleMode.ScaleToFit, true);
            }
        }

        private void DrawOutcome()
        {
            float width = 900f;
            float height = 380f;
            var rect = new Rect((UiWidth - width) * 0.5f, UiReferenceHeight * 0.36f, width, height);

            Fill(rect, new Color(0.05f, 0.10f, 0.14f, 0.9f));

            bool win = _run.Success;

            Label(new Rect(rect.x, rect.y + 60f, rect.width, 120f),
                win ? "Клад найден!" : "День закончился",
                88f,
                win ? new Color(0.98f, 0.84f, 0.38f) : new Color(0.95f, 0.62f, 0.50f),
                TextAnchor.MiddleCenter);

            Label(new Rect(rect.x, rect.y + 210f, rect.width, 80f),
                _run.OverReason + "   ·   золота: " + _run.Loot,
                40f, Color.white, TextAnchor.MiddleCenter);
        }

        private void Label(Rect rect, string text, float size, Color color, TextAnchor anchor)
        {
            if (_style == null) _style = new GUIStyle(GUI.skin.label);

            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * UiScale));
            _style.alignment = anchor;
            _style.normal.textColor = color;
            _style.wordWrap = false;

            GUI.Label(ToScreen(rect), text, _style);
        }

        // ---------- карта ----------

        private static Texture2D _white;

        private void Fill(Rect rect, Color color)
        {
            if (_white == null) _white = Texture2D.whiteTexture;

            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(ToScreen(rect), _white);
            GUI.color = previous;
        }

        private void Stroke(Rect rect, float thickness, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        /// <summary>Карта пирата: только то, что он уже видел, и примерное место клада.</summary>
        private void DrawMap()
        {
            if (_map == null || _maze == null) return;

            float available = Mathf.Min(UiWidth * 0.86f, UiReferenceHeight * 0.62f);
            float cell = available / Mathf.Max(_maze.Width, _maze.Height);

            float width = cell * _maze.Width;
            float height = cell * _maze.Height;
            float x = (UiWidth - width) * 0.5f;
            float y = (UiReferenceHeight - height) * 0.5f;

            var parchment = new Color(0.76f, 0.66f, 0.47f);
            var paper = new Color(0.93f, 0.87f, 0.71f);
            var ink = new Color(0.30f, 0.22f, 0.16f);
            var red = new Color(0.72f, 0.16f, 0.11f);

            Fill(new Rect(x - 14f, y - 14f, width + 28f, height + 28f), parchment);

            float thickness = Mathf.Max(2f, cell * 0.09f);

            for (int room = 0; room < _maze.RoomCount; room++)
            {
                if (!_map.IsVisited(room)) continue;

                GridPos pos = _maze.Rooms[room];
                float cx = x + pos.X * cell;
                float cy = y + height - (pos.Y + 1) * cell;

                Fill(new Rect(cx + 1f, cy + 1f, cell - 2f, cell - 2f), paper);

                if (_map.HasWall(room, 0)) Fill(new Rect(cx, cy, cell, thickness), WallColor(room, 0));
                if (_map.HasWall(room, 2)) Fill(new Rect(cx, cy + cell - thickness, cell, thickness), WallColor(room, 2));
                if (_map.HasWall(room, 1)) Fill(new Rect(cx + cell - thickness, cy, thickness, cell), WallColor(room, 1));
                if (_map.HasWall(room, 3)) Fill(new Rect(cx, cy, thickness, cell), WallColor(room, 3));
            }

            if (_map.HintRoom >= 0)
            {
                GridPos hint = _maze.Rooms[_map.HintRoom];
                float size = cell * (_map.HintRadius * 2 + 1);
                float hx = x + hint.X * cell + cell * 0.5f - size * 0.5f;
                float hy = y + height - (hint.Y + 1) * cell + cell * 0.5f - size * 0.5f;

                Stroke(new Rect(hx, hy, size, size), Mathf.Max(1.5f, cell * 0.07f), red);

                // Сам крест: карта врёт только в том, насколько он точен, но он есть.
                float centerX = hx + size * 0.5f;
                float centerY = hy + size * 0.5f;
                float arm = size * 0.17f;
                float stroke = Mathf.Max(3f, cell * 0.13f);

                Line(new Vector2(centerX - arm, centerY - arm), new Vector2(centerX + arm, centerY + arm), stroke, red);
                Line(new Vector2(centerX + arm, centerY - arm), new Vector2(centerX - arm, centerY + arm), stroke, red);
            }

            GridPos me = _maze.Rooms[_run.PlayerRoom];
            float px = x + me.X * cell + cell * 0.5f;
            float py = y + height - me.Y * cell - cell * 0.5f;

            FillDirection(px, py, _facing, cell * 0.5f, thickness, red);
            Fill(new Rect(px - cell * 0.16f, py - cell * 0.16f, cell * 0.32f, cell * 0.32f), red);
        }

        /// <summary>Цвет стены: море и заросли на карте выглядят по-разному.</summary>
        private Color WallColor(int room, int side)
        {
            GridPos cell = _maze.Rooms[room].Plus(GridPos.Directions[side]);

            if (!_maze.InBounds(cell.X, cell.Y)) return new Color(0.20f, 0.46f, 0.58f);

            return _maze.IsWater(_maze.IndexOf(cell.X, cell.Y))
                ? new Color(0.20f, 0.46f, 0.58f)
                : new Color(0.23f, 0.40f, 0.20f);
        }

        private void Line(Vector2 from, Vector2 to, float thickness, Color color)
        {
            float length = (to - from).magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(1f, thickness * 0.5f)));

            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, (float)i / steps);
                Fill(new Rect(point.x - thickness * 0.5f, point.y - thickness * 0.5f, thickness, thickness), color);
            }
        }

        private void FillDirection(float x, float y, int facing, float length, float thickness, Color color)
        {
            float half = thickness * 0.5f;

            if (facing == 0) Fill(new Rect(x - half, y - length, thickness, length), color);
            else if (facing == 2) Fill(new Rect(x - half, y, thickness, length), color);
            else if (facing == 1) Fill(new Rect(x, y - half, length, thickness), color);
            else Fill(new Rect(x - length, y - half, length, thickness), color);
        }
    }
}
