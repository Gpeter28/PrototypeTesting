using global::System.Collections.Generic;
using Peter28.System.SkillSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.DungeonPrototype
{
    public sealed class DungeonRun : MonoBehaviour
    {
        public DungeonSettings Settings;
        public SkillDefinition Slash;
        public SkillDefinition Pulse;
        public Material PaletteMaterial;
        public Camera View;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
        };
        private static readonly Color FloorColor = new Color(0.21f, 0.28f, 0.32f);
        private static readonly Color WallColor = new Color(0.34f, 0.42f, 0.45f);
        private static readonly Color Gold = new Color(0.94f, 0.65f, 0.29f);
        private static readonly Vector3 ViewOffset = new Vector3(0f, 17f, -13f);
        private const float GateWidth = 3f;
        private const float CorridorLength = 4f;

        private DungeonLayout layout;
        private DungeonRoom encounter;
        private DungeonRoom rewardRoom;
        private GameObject level;
        private CharacterController player;
        private SkillCaster caster;
        private global::System.Random random;
        private MaterialPropertyBlock tint;
        private int seed;
        private int alive;
        private float size;
        private float health;
        private float nextHurt;
        private float nextAttack;
        private float nextPulse;
        private float nextDash;
        private float dashUntil;
        private float bonusDamage;
        private Vector3 dashDirection;
        private bool won;
        private DungeonHud hud;
        private DungeonVfx vfx;
        private float nextWard;
        private float wardUntil;
        private float dashTrailAt;
        private int depth;
        private int cleared;
        private bool frostCast;

        internal DungeonVfx Effects
        {
            get
            {
                return vfx;
            }
        }
        public bool Fighting
        {
            get
            {
                return encounter != null && health > 0f && !won;
            }
        }
        public Vector3 PlayerPosition
        {
            get
            {
                return player.transform.position;
            }
        }

        private void Start()
        {
            tint = new MaterialPropertyBlock();
            vfx = gameObject.AddComponent<DungeonVfx>();
            hud = gameObject.AddComponent<DungeonHud>();
            hud.Initialize(View, ChooseReward, Restart);
            Restart();
        }

        private void Restart()
        {
            if (level != null)
            {
                level.SetActive(false);
                Destroy(level);
            }
            level = new GameObject("Generated dungeon");
            level.transform.SetParent(transform);
            seed = Settings.RandomSeed ? Random.Range(int.MinValue, int.MaxValue) : Settings.Seed;
            random = new global::System.Random(seed);
            size = Mathf.Max(8f, Settings.RoomSize);
            layout = new DungeonLayout(Mathf.Clamp(Settings.RoomCount, 4, 20), random);
            encounter = null;
            rewardRoom = null;
            alive = 0;
            health = 100f;
            nextHurt = 0f;
            nextAttack = 0f;
            nextPulse = 0f;
            nextDash = 0f;
            dashUntil = 0f;
            bonusDamage = 0f;
            won = false;
            nextWard = 0f;
            wardUntil = 0f;
            dashTrailAt = 0f;
            depth = 0;
            cleared = 0;
            frostCast = false;
            vfx.Clear();
            foreach (DungeonRoom room in layout.Rooms)
            {
                BuildRoom(room);
            }
            var hero = new GameObject("Explorer");
            hero.transform.SetParent(level.transform);
            player = hero.AddComponent<CharacterController>();
            player.center = new Vector3(0f, 0.8f, 0f);
            player.height = 1.6f;
            player.radius = 0.36f;
            var body = Shape(PrimitiveType.Capsule, "Explorer silhouette", new Vector3(0f, 0.8f, 0f), new Vector3(0.75f, 0.8f, 0.75f), new Color(0.22f, 0.84f, 0.76f), false);
            body.transform.SetParent(hero.transform, false);
            var marker = Shape(PrimitiveType.Cube, "Facing", new Vector3(0f, 0.48f, 0.53f), new Vector3(0.22f, 0.18f, 0.58f), Color.white, false);
            marker.transform.SetParent(hero.transform, false);
            caster = hero.AddComponent<SkillCaster>();
            caster.HitFrameReached += ShowStrike;
            View.transform.SetPositionAndRotation(ViewOffset, Quaternion.LookRotation(-ViewOffset));
        }

        private Vector3 Center(DungeonRoom room)
        {
            return Direction(room.Cell) * (size + CorridorLength);
        }

        private static Vector3 Direction(Vector2Int cell)
        {
            return new Vector3(cell.x, 0f, cell.y);
        }

        private void BuildRoom(DungeonRoom room)
        {
            Vector3 center = Center(room);
            Color floor = room == layout.Boss ? new Color(0.36f, 0.22f, 0.28f) : FloorColor;
            Shape(PrimitiveType.Cube, "Room floor", center + Vector3.down * 0.2f, new Vector3(size, 0.4f, size), floor);
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    Shape(PrimitiveType.Cube, "Floor inset", center + new Vector3(x * size / 3f, 0.015f, z * size / 3f),
                        new Vector3(size / 3f - 0.12f, 0.025f, size / 3f - 0.12f), floor * 1.12f, false);
                }
            }
            foreach (Vector2Int step in Directions)
            {
                Vector3 normal = Direction(step);
                Vector3 across = new Vector3(normal.z, 0f, normal.x);
                Vector3 edge = center + normal * (size / 2f);
                if (!room.Exits.Contains(step))
                {
                    Barrier("Wall", edge, across, size + 0.3f, WallColor);
                    continue;
                }
                float side = (size - GateWidth) / 2f;
                float offset = (size + GateWidth) / 4f;
                Barrier("Wall", edge + across * offset, across, side + 0.2f, WallColor);
                Barrier("Wall", edge - across * offset, across, side + 0.2f, WallColor);
                GameObject gate = Barrier("Encounter gate", edge, across, GateWidth, Gold);
                gate.SetActive(false);
                room.Gates.Add(gate);
                if (step.x + step.y < 0)
                {
                    continue;
                }
                Vector3 bridge = edge + normal * (CorridorLength / 2f);
                Shape(PrimitiveType.Cube, "Corridor", bridge + Vector3.down * 0.19f,
                    across * GateWidth + normal * (CorridorLength + 0.04f) + Vector3.up * 0.4f, FloorColor);
                Barrier("Corridor rail", bridge + across * (GateWidth / 2f), normal, CorridorLength, WallColor);
                Barrier("Corridor rail", bridge - across * (GateWidth / 2f), normal, CorridorLength, WallColor);
            }
        }

        private GameObject Barrier(string name, Vector3 position, Vector3 widthAxis, float width, Color color)
        {
            Vector3 depthAxis = new Vector3(widthAxis.z, 0f, widthAxis.x);
            return Shape(PrimitiveType.Cube, name, position + Vector3.up * 0.57f,
                widthAxis * width + depthAxis * 0.32f + Vector3.up * 1.14f, color);
        }

        private GameObject Shape(PrimitiveType kind, string objectName, Vector3 position, Vector3 scale, Color color, bool solid = true)
        {
            GameObject shape = GameObject.CreatePrimitive(kind);
            shape.name = objectName;
            shape.transform.SetParent(level.transform);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            Collider collider = shape.GetComponent<Collider>();
            collider.enabled = solid;
            Renderer renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = PaletteMaterial;
            tint.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(tint);
            return shape;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null || player == null)
            {
                return;
            }
            if (keys.rKey.wasPressedThisFrame)
            {
                Restart();
                return;
            }
            if (won || health <= 0f)
            {
                return;
            }
            if (rewardRoom != null)
            {
                if (keys.digit1Key.wasPressedThisFrame)
                {
                    ChooseReward(1);
                }
                else if (keys.digit2Key.wasPressedThisFrame)
                {
                    ChooseReward(2);
                }
                return;
            }

            Vector3 move = new Vector3(
                KeyAxis(keys.aKey.isPressed, keys.dKey.isPressed), 0f,
                KeyAxis(keys.sKey.isPressed, keys.wKey.isPressed));
            move = Vector3.ClampMagnitude(move, 1f);
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Ray ray = View.ScreenPointToRay(mouse.position.ReadValue());
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit))
                {
                    Vector3 aim = ray.GetPoint(hit) - PlayerPosition;
                    aim.y = 0f;
                    if (aim.sqrMagnitude > 0.02f)
                    {
                        player.transform.rotation = Quaternion.LookRotation(aim);
                    }
                }
            }
            if (keys.spaceKey.wasPressedThisFrame && Time.time >= nextDash)
            {
                dashDirection = move.sqrMagnitude > 0f ? move.normalized : player.transform.forward;
                dashUntil = Time.time + 0.16f;
                nextDash = Time.time + 1.05f;
                dashTrailAt = 0f;
                vfx.Arc(PlayerPosition + Vector3.up * 0.11f, 0.52f, 0f, 360f, DungeonVfx.Ice, 0.07f, 0.26f, 2.1f);
            }
            Vector3 velocity = Time.time < dashUntil ? dashDirection * 14f : move * 5.5f;
            Vector3 previous = PlayerPosition;
            player.Move((velocity + Vector3.down * 3f) * Time.deltaTime);
            if (Time.time < dashUntil && Time.time >= dashTrailAt)
            {
                dashTrailAt = Time.time + 0.025f;
                Vector3 lift = Vector3.up * 0.43f;
                Vector3 side = Vector3.Cross(Vector3.up, dashDirection) * 0.28f;
                vfx.Trail(previous + lift - dashDirection * 0.72f + side, PlayerPosition + lift + side, DungeonVfx.Ice, 0.16f, 0.25f);
                vfx.Trail(previous + lift - dashDirection * 0.6f - side, PlayerPosition + lift - side, DungeonVfx.Ice, 0.11f, 0.24f);
            }
            if (keys.eKey.wasPressedThisFrame)
            {
                ActivateWard();
            }
            EnterRoom();
            if (!Fighting || caster.IsPlaying)
            {
                return;
            }
            if (keys.qKey.wasPressedThisFrame && Time.time >= nextPulse &&
                CastAttack(Pulse))
            {
                nextPulse = Time.time + 3.0f;
            }
            else if (mouse != null && mouse.leftButton.isPressed && Time.time >= nextAttack &&
                CastAttack(Slash))
            {
                nextAttack = Time.time + 0.32f;
            }
        }

        private static float KeyAxis(bool negative, bool positive)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private void LateUpdate()
        {
            if (player != null)
            {
                Vector3 target = PlayerPosition + ViewOffset;
                View.transform.position = Vector3.Lerp(View.transform.position, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
                hud.Refresh(health, seed, depth, cleared, layout.Rooms.Count - 1, alive, encounter != null && encounter == layout.Boss,
                    rewardRoom != null, won, Time.time < wardUntil, Mathf.Max(0f, nextAttack - Time.time), Mathf.Max(0f, nextPulse - Time.time),
                    Mathf.Max(0f, nextWard - Time.time), Mathf.Max(0f, nextDash - Time.time));
            }
        }

        private void EnterRoom()
        {
            if (Fighting)
            {
                return;
            }
            foreach (DungeonRoom room in layout.Rooms)
            {
                if (room.Cleared)
                {
                    continue;
                }
                Vector3 delta = PlayerPosition - Center(room);
                float limit = size * 0.5f - 1.25f;
                if (Mathf.Abs(delta.x) > limit || Mathf.Abs(delta.z) > limit)
                {
                    continue;
                }
                encounter = room;
                depth = room.Depth;
                SetGates(room, true);
                SpawnEncounter(room);
                return;
            }
        }

        private void SpawnEncounter(DungeonRoom room)
        {
            bool boss = room == layout.Boss;
            var points = new List<Vector2>();
            float limit = size * 0.5f - 1f;
            foreach (Vector2 point in Settings.SpawnPoints ?? global::System.Array.Empty<Vector2>())
            {
                if (Mathf.Abs(point.x) <= limit && Mathf.Abs(point.y) <= limit && !points.Contains(point))
                {
                    points.Add(point);
                }
            }
            int count = boss ? 1 : Mathf.Clamp(Settings.EnemiesPerRoom, 1, 10);
            for (int i = 0; points.Count < count; i++)
            {
                Vector2 point = new Vector2((i % 5 - 2) * limit / 2f, (i / 5 - 1) * limit / 2f);
                if (!points.Contains(point))
                {
                    points.Add(point);
                }
            }
            alive = count;
            for (int i = 0; i < count; i++)
            {
                int index = Settings.RandomSpawnPositions ? random.Next(points.Count) : 0;
                Vector2 point = points[index];
                points.RemoveAt(index);
                float scale = boss ? 1.75f : 0.95f;
                GameObject unit = Shape(PrimitiveType.Capsule, boss ? "Vault guardian" : "Stalker",
                    Center(room) + new Vector3(point.x, scale, point.y), Vector3.one * scale,
                    boss ? Gold : new Color(0.86f, 0.27f, 0.35f));
                unit.GetComponent<Collider>().isTrigger = true;
                unit.AddComponent<DungeonEnemy>().Initialize(this, boss);
            }
        }

        public void EnemyDown()
        {
            alive--;
            if (alive > 0)
            {
                return;
            }
            DungeonRoom room = encounter;
            room.Cleared = true;
            cleared++;
            vfx.Arc(PlayerPosition + Vector3.up * 0.13f, 0.85f, 0f, 360f, DungeonVfx.Brass, 0.11f, 0.48f, 3f);
            encounter = null;
            if (room == layout.Boss)
            {
                SetGates(room, false);
                won = true;
            }
            else
            {
                rewardRoom = room;
            }
        }

        private void FinishReward()
        {
            SetGates(rewardRoom, false);
            rewardRoom = null;
        }

        private static void SetGates(DungeonRoom room, bool closed)
        {
            foreach (GameObject gate in room.Gates)
            {
                gate.SetActive(closed);
            }
        }

        public void Hurt(float damage)
        {
            if (Time.time >= nextHurt && Time.time >= dashUntil)
            {
                if (Time.time < wardUntil)
                {
                    wardUntil = 0f;
                    vfx.Arc(PlayerPosition + Vector3.up * 0.2f, 0.7f, 0f, 360f, new Color(0.46f, 0.61f, 1f), 0.14f, 0.46f, 2.7f);
                    vfx.Burst(PlayerPosition + Vector3.up * 0.3f, DungeonVfx.Ice, 1.5f, 8);
                    return;
                }
                health = Mathf.Max(0f, health - damage);
                hud.FlashDamage();
                nextHurt = Time.time + 0.39f;
                if (health <= 0f)
                {
                    caster.Cancel();
                }
            }
        }

        private bool CastAttack(SkillDefinition skill)
        {
            frostCast = skill == Pulse;
            return caster.Cast(skill, player.transform.rotation, bonusDamage);
        }

        internal bool IsFrostHit(SkillCaster source)
        {
            return source == caster && frostCast;
        }

        private void ShowStrike(SkillHitFrame hit, Vector3 point)
        {
            point.y = 0.17f;
            Vector3 birth = PlayerPosition + Vector3.up * 0.18f;
            if (frostCast)
            {
                vfx.Arc(point, hit.Radius * 0.64f, 0f, 360f, DungeonVfx.Ice, 0.17f, 0.55f, 1.58f);
                vfx.Arc(point, hit.Radius, 0f, 360f, new Color(0.55f, 0.89f, 1f, 0.65f), 0.062f, 0.56f);
                vfx.Burst(point, DungeonVfx.Ice, hit.Radius * 0.98f, 12);
                return;
            }
            float yaw = caster.CastRotation.eulerAngles.y;
            vfx.Arc(birth, hit.Offset.magnitude + hit.Radius * 0.65f, yaw, 120f, DungeonVfx.Brass, 0.24f, 0.36f, 1.11f);
            vfx.Arc(birth + Vector3.up * 0.04f, hit.Offset.magnitude + hit.Radius * 0.48f, yaw + 12f, 105f,
                new Color(1f, 0.94f, 0.78f), 0.10f, 0.28f, 1.16f);
        }

        private void ActivateWard()
        {
            if (Time.time < nextWard)
            {
                return;
            }
            wardUntil = Time.time + 2.2f;
            nextWard = Time.time + 7f;
            vfx.Arc(PlayerPosition + Vector3.up * 0.16f, 0.76f, 0f, 360f, new Color(0.49f, 0.64f, 1f), 0.12f,
                0.52f, 1.62f, player.transform);
        }

        private void ChooseReward(int choice)
        {
            if (rewardRoom == null)
            {
                return;
            }
            if (choice == 1)
            {
                bonusDamage += 8f;
            }
            else
            {
                health = Mathf.Min(100f, health + 40f);
            }
            vfx.Arc(PlayerPosition + Vector3.up * 0.12f, 0.75f, 0f, 360f,
                choice == 1 ? DungeonVfx.Brass : DungeonVfx.Ice, 0.13f, 0.52f, 2.8f);
            FinishReward();
        }

    }
}
