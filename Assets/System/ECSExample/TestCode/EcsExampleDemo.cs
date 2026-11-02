using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Peter28.System.ECSExample
{
    // 教学界面只读取 ECS 数据画小方块；小方块没有对应的 GameObject。
    public sealed class EcsExampleDemo : MonoBehaviour
    {
        private readonly List<Entity> ownedEntities = new List<Entity>();
        private World world;
        private EntityManager manager;
        private EntityArchetype normalArchetype;
        private EntityArchetype fastArchetype;
        private EntityQuery normalQuery;
        private EntityQuery fastQuery;
        private Entity selected;
        private Unity.Mathematics.Random random;
        private Font font;
        private GUIStyle textStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private string lastAction = "点击按钮，观察组件组合和 Chunk 的变化。";

        private void Start()
        {
            world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                Debug.LogError("[ECSExample] 默认 ECS World 尚未创建。请确认 Entities 已安装。", this);
                enabled = false;
                return;
            }

            manager = world.EntityManager;
            normalArchetype = manager.CreateArchetype(typeof(EcsPosition), typeof(EcsVelocity));
            fastArchetype = manager.CreateArchetype(typeof(EcsPosition), typeof(EcsVelocity), typeof(FastTag));
            normalQuery = manager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<EcsPosition>(),
                    ComponentType.ReadOnly<EcsVelocity>()
                },
                None = new[]
                {
                    ComponentType.ReadOnly<FastTag>()
                }
            });
            fastQuery = manager.CreateEntityQuery(
                ComponentType.ReadOnly<EcsPosition>(),
                ComponentType.ReadOnly<EcsVelocity>(),
                ComponentType.ReadOnly<FastTag>());

            font = Font.CreateDynamicFontFromOSFont(
                new[]
                {
                    "Microsoft YaHei",
                    "Noto Sans CJK SC",
                    "Arial Unicode MS"
                }, 18);
            ResetDemo();
        }

        private void Spawn(bool fast, int count)
        {
            EntityArchetype archetype = fast ? fastArchetype : normalArchetype;
            float speed = fast ? 0.18f : 0.09f;

            for (int i = 0; i < count; i++)
            {
                Entity entity = manager.CreateEntity(archetype);
                manager.SetComponentData(entity, new EcsPosition
                {
                    Value = random.NextFloat2(0.05f, 0.95f)
                });
                manager.SetComponentData(entity, new EcsVelocity
                {
                    Value = random.NextFloat2Direction() * speed
                });
                ownedEntities.Add(entity);

                if (selected == Entity.Null && !fast)
                {
                    selected = entity;
                }
            }
        }

        private void ResetDemo()
        {
            DestroyOwnedEntities();
            random = new Unity.Mathematics.Random(28);
            selected = Entity.Null;
            Spawn(false, 64);
            Spawn(true, 64);
            lastAction = "初始：A 和 B 各 64 个实体。白框标出了选中实体。";
        }

        private void ToggleTag()
        {
            // 在 System 的 foreach 之外执行结构变化；循环内批量操作应使用 ECB。
            ArchetypeChunk before = manager.GetChunk(selected);
            bool wasFast = manager.HasComponent<FastTag>(selected);

            if (wasFast)
            {
                manager.RemoveComponent<FastTag>(selected);
            }
            else
            {
                manager.AddComponent<FastTag>(selected);
            }

            EcsVelocity velocity = manager.GetComponentData<EcsVelocity>(selected);
            velocity.Value *= wasFast ? 0.5f : 2;
            manager.SetComponentData(selected, velocity);
            bool moved = !before.Equals(manager.GetChunk(selected));
            lastAction = $"{(wasFast ? "移除" : "添加")} FastTag：Archetype {(wasFast ? "B → A" : "A → B")}；Chunk 已迁移：{moved}";
        }

        private void ChangeVelocityOnly()
        {
            ArchetypeChunk before = manager.GetChunk(selected);
            EcsVelocity velocity = manager.GetComponentData<EcsVelocity>(selected);
            velocity.Value = -velocity.Value;
            manager.SetComponentData(selected, velocity);
            bool sameChunk = before.Equals(manager.GetChunk(selected));
            lastAction = $"只改变速度数值：方向反转；Archetype 不变；仍在原 Chunk：{sameChunk}";
        }

        private void OnGUI()
        {
            if (world == null || !world.IsCreated || selected == Entity.Null)
            {
                return;
            }

            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = 18,
                    wordWrap = true
                };
                titleStyle = new GUIStyle(textStyle)
                {
                    fontSize = 28,
                    fontStyle = FontStyle.Bold
                };
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    font = font,
                    fontSize = 17
                };
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));

            DrawRect(new Rect(0, 0, 1280, 720), new Color(0.06f, 0.08f, 0.12f));
            GUI.Label(new Rect(30, 20, 1200, 45), "ECS 入门 · Entity / Component / System", titleStyle);
            GUI.Label(new Rect(30, 72, 1200, 30), "同一个移动 System，通过位置和速度查询，更新下面两组实体。", textStyle);
            DrawGroup(new Rect(30, 125, 390, 365), normalQuery, false);
            DrawGroup(new Rect(440, 125, 390, 365), fastQuery, true);

            GUI.Label(new Rect(860, 125, 390, 365),
                "Entity：一个身份 ID\n\nComponent：纯数据，例如位置和速度\n\nSystem：处理符合查询条件的实体\n\nArchetype：完全相同的组件类型组合\n\nChunk：实际存放这些组件数组的内存块", textStyle);

            GUI.Label(new Rect(30, 510, 1200, 32),
                $"选中 Entity：{selected.Index}:{selected.Version}，当前属于 {(manager.HasComponent<FastTag>(selected) ? "B" : "A")}", textStyle);

            if (GUI.Button(new Rect(30, 553, 260, 44), "给选中实体增删 FastTag", buttonStyle))
            {
                ToggleTag();
            }

            if (GUI.Button(new Rect(305, 553, 230, 44), "只改变速度数值", buttonStyle))
            {
                ChangeVelocityOnly();
            }

            if (GUI.Button(new Rect(550, 553, 270, 44), "每组增加 256 个实体", buttonStyle))
            {
                if (ownedEntities.Count < 4096)
                {
                    Spawn(false, 256);
                    Spawn(true, 256);
                    lastAction = "组件组合不变，Archetype 不变；原 Chunk 满后会分配新的 Chunk。";
                }
                else
                {
                    lastAction = "教学显示已达到数量上限，请重置后继续观察。";
                }
            }

            if (GUI.Button(new Rect(835, 553, 150, 44), "重置", buttonStyle))
            {
                ResetDemo();
            }

            GUI.Label(new Rect(30, 615, 1220, 40), lastAction, textStyle);
            GUI.Label(new Rect(30, 662, 1220, 36),
                "方块由教学界面读取 ECS 数据绘制；没有逐实体 GameObject。这是原理演示，不是性能测试。", textStyle);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void DrawGroup(Rect area, EntityQuery query, bool fast)
        {
            Color color = fast ? new Color(1, 0.63f, 0.26f) : new Color(0.27f, 0.74f, 1);
            DrawRect(area, new Color(0.10f, 0.14f, 0.20f));
            GUI.Label(new Rect(area.x + 12, area.y + 8, area.width - 24, 65),
                fast ? "B：位置 + 速度 + FastTag\n橙色，初始速度更快" : "A：位置 + 速度\n蓝色，普通速度", textStyle);

            using (NativeArray<ArchetypeChunk> chunks = query.ToArchetypeChunkArray(Allocator.Temp))
            {
                int capacity = chunks.Length > 0 ? chunks[0].Capacity : 0;
                GUI.Label(new Rect(area.x + 12, area.y + 80, area.width - 24, 52),
                    $"实体 {query.CalculateEntityCount()} · Chunk {chunks.Length}\n每块容量 {capacity} 个实体（真实 API 数值）", textStyle);

                int shownChunks = Mathf.Min(chunks.Length, 8);
                for (int i = 0; i < shownChunks; i++)
                {
                    Rect bar = new Rect(area.x + 12 + i * 45, area.y + 144, 37, 14);
                    DrawRect(bar, new Color(0.20f, 0.25f, 0.31f));
                    bar.width *= (float)chunks[i].Count / chunks[i].Capacity;
                    DrawRect(bar, color);
                }
            }

            Rect field = new Rect(area.x + 12, area.y + 176, area.width - 24, area.height - 190);
            using (NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    float2 position = manager.GetComponentData<EcsPosition>(entity).Value;
                    Rect dot = new Rect(field.x + position.x * (field.width - 6),
                        field.y + position.y * (field.height - 6), 6, 6);

                    if (entity == selected)
                    {
                        DrawRect(new Rect(dot.x - 3, dot.y - 3, 12, 12), Color.white);
                    }

                    DrawRect(dot, color);
                }
            }
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DestroyOwnedEntities()
        {
            foreach (Entity entity in ownedEntities)
            {
                if (manager.Exists(entity))
                {
                    manager.DestroyEntity(entity);
                }
            }

            ownedEntities.Clear();
        }

        private void OnDestroy()
        {
            if (world != null && world.IsCreated)
            {
                DestroyOwnedEntities();
                normalQuery.Dispose();
                fastQuery.Dispose();
            }

            if (font != null)
            {
                Destroy(font);
            }
        }
    }
}
