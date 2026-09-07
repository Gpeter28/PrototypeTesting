using UnityEngine;

namespace SwarmDemo
{
    public sealed class DemoHud : MonoBehaviour
    {
        DemoGame game;
        Font font;
        GUIStyle text;
        GUIStyle heading;
        GUIStyle small;
        GUIStyle button;
        readonly Color ink = new Color(.86f, .94f, .94f);
        readonly Color muted = new Color(.46f, .61f, .65f);
        readonly Color panel = new Color(.025f, .055f, .075f, .97f);
        public void Initialize(DemoGame owner)
        {
            game = owner;
        }

        void Setup()
        {
            font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei",
                "Noto Sans CJK SC",
                "Arial"
            }, 20);
            text = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 20,
                wordWrap = true
            };
            text.normal.textColor = ink;
            small = new GUIStyle(text)
            {
                fontSize = 15
            };
            small.normal.textColor = muted;
            heading = new GUIStyle(text)
            {
                fontSize = 44,
                fontStyle = FontStyle.Bold
            };
            button = new GUIStyle(text)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 20
            };
        }

        void Box(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void Label(float x, float y, float w, float h, string value, GUIStyle style = null)
        {
            GUI.Label(new Rect(x, y, w, h), value, style ?? text);
        }

        bool Button(Rect rect, string value)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Box(rect, hover ? new Color(.13f, .36f, .36f) : new Color(.065f, .20f, .23f));
            Box(new Rect(rect.x, rect.yMax - 2, rect.width, 2), DemoVisuals.Cyan);
            return GUI.Button(rect, value, button);
        }

        void OnGUI()
        {
            if (!game || game.Player == null)
            {
                return;
            }

            if (text == null)
            {
                Setup();
            }

            var previous = GUI.matrix;
            // Letterboxed logical coordinates keep all controls visible at narrow aspect ratios.
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Box(new Rect(0, 0, 1280, 92), new Color(.015f, .035f, .05f, .94f));
            Label(30, 17, 310, 32, "裂变协议  /  FISSION");
            Label(30, 51, 240, 24, "俯视角生存试验 · DEMO 01", small);
            Label(430, 17, 200, 32, $"生命  {game.Player.Health} / 100");
            Box(new Rect(432, 57, 180, 5), new Color(.15f, .22f, .25f));
            Box(new Rect(432, 57, 180 * game.Player.Health / 100f, 5), DemoVisuals.Cyan);
            int remaining = Mathf.CeilToInt(Mathf.Max(0, game.runDuration - game.Elapsed));
            Label(717, 5, 210, 72, $"{remaining / 60:00}:{remaining % 60:00}", new GUIStyle(heading)
            {
                fontSize = 36
            });
            Label(967, 19, 280, 28, $"LV {game.Level:00}    击败 {game.Kills:000}");
            Label(967, 52, 280, 24, $"经验 {game.Experience} / {game.NextLevel}", small);
            Box(new Rect(0, 90, 1280, 3), new Color(.12f, .2f, .22f));
            Box(new Rect(0, 90, 1280 * Mathf.Clamp01((float)game.Experience / game.NextLevel), 3), DemoVisuals.Cyan);
            Box(new Rect(0, 652, 1280, 68), new Color(.015f, .035f, .05f, .94f));
            Label(30, 660, 1090, 30, $"弹幕 {game.Weapon.ShotCount} 发    穿透 +{game.Weapon.Pierce}    分裂 {(game.Weapon.Split == 0 ? 0 : game.Weapon.Split + 1)}    伤害 {game.Weapon.Damage:0}    追击 {game.Weapon.FollowUpCount} 发 × {game.Weapon.FollowUpDamage:0.#}");
            Label(30, 691, 1000, 24, "WASD / 方向键 移动     自动瞄准射击     ESC 暂停     M 静音     F1 体验强化组合", small);
            Label(1120, 677, 150, 26, game.Muted ? "声音：关" : "声音：开", small);
            if (game.Phase == RunPhase.Ready)
            {
                Overlay();
                Label(210, 162, 700, 28, "SURVIVAL PROTOCOL  /  001", small);
                Label(205, 212, 880, 75, "裂变协议", new GUIStyle(heading)
                {
                    fontSize = 64
                });
                Label(210, 307, 850, 55, "在持续涌来的敌群中，生存 3 分钟。");
                Label(210, 360, 850, 60, "移动躲避 · 自动开火 · 拾取青色经验\n升级选择强化，让每一发子弹发生变化。", small);
                if (Button(new Rect(210, 457, 350, 60), "开始生存  →  ENTER"))
                {
                    game.StartRun();
                }

                Label(210, 544, 860, 28, "想先看组合效果？开局后按 F1：三发散射 + 穿透 2 + 命中分裂。", small);
            }
            else if (game.Phase == RunPhase.Upgrade)
            {
                DrawUpgrades();
            }
            else if (game.Phase == RunPhase.Paused)
            {
                Overlay();
                Label(230, 240, 850, 70, "已暂停", heading);
                Label(233, 328, 850, 40, "喘口气，再回到战场。");
                if (Button(new Rect(233, 411, 350, 60), "继续  /  ESC"))
                {
                    game.TogglePause();
                }
            }
            else if (game.Phase == RunPhase.Won || game.Phase == RunPhase.Lost)
            {
                Overlay();
                Label(230, 208, 850, 70, game.Phase == RunPhase.Won ? "协议完成 / 生存成功" : "信号中断 / 本局结束", heading);
                Label(233, 310, 850, 50, $"存活 {Mathf.FloorToInt(game.Elapsed)} 秒    击败 {game.Kills}    等级 {game.Level}");
                Label(233, 372, 850, 45, "换一种强化组合，再试一次。", small);
                if (Button(new Rect(233, 447, 350, 60), "重新开始  /  R"))
                {
                    game.Restart();
                }
            }

            GUI.matrix = previous;
        }

        void Overlay()
        {
            Box(new Rect(0, 94, 1280, 558), new Color(.015f, .035f, .05f, .94f));
        }

        void DrawUpgrades()
        {
            Overlay();
            Label(100, 133, 800, 65, "选择强化", heading);
            Label(103, 200, 1050, 30, $"LEVEL {game.Level:00}   /   三选一 · 按 1 / 2 / 3 或点击选择", small);
            for (int i = 0; i < game.Choices.Count; i++)
            {
                var kind = game.Choices[i];
                var rect = new Rect(100 + i * 365, 266, 345, 290);
                bool hover = rect.Contains(Event.current.mousePosition);
                Box(rect, hover ? new Color(.08f, .23f, .26f) : panel);
                Box(new Rect(rect.x, rect.y, rect.width, 3), DemoVisuals.Cyan);
                Label(rect.x + 22, rect.y + 23, 290, 35, $"0{i + 1}  /  {Title(kind)}");
                Label(rect.x + 22, rect.y + 88, 293, 130, Description(kind), new GUIStyle(text)
                {
                    fontSize = 18
                });
                Label(rect.x + 22, rect.y + 220, 293, 35, kind == UpgradeKind.Repair ? "立即恢复" : $"强化等级  {game.Rank(kind)} → {game.Rank(kind) + 1}", small);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    game.Choose(i);
                    break;
                }
            }
        }

        public static string Title(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Multishot:
                    return "扇形弹幕";
                case UpgradeKind.Pierce:
                    return "贯穿弹头";
                case UpgradeKind.Split:
                    return "裂变弹头";
                case UpgradeKind.Power:
                    return "高能弹药";
                case UpgradeKind.Haste:
                    return "快速装填";
                case UpgradeKind.Mobility:
                    return "轻量驱动";
                case UpgradeKind.FollowUpCount:
                    return "命中追击";
                case UpgradeKind.FollowUpPower:
                    return "追击增伤";
                default:
                    return "应急修复";
            }
        }

        public static string Description(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Multishot:
                    return "每次射击增加 2 发子弹，扩大扇形覆盖角度。";
                case UpgradeKind.Pierce:
                    return "原始子弹额外穿透 1 个敌人，攻击更深处的目标。";
                case UpgradeKind.Split:
                    return "首次命中生成分裂弹；首次 2 发，之后每级 +1 发。分裂弹造成 50% 伤害。";
                case UpgradeKind.Power:
                    return "增加 25% 基础伤害，也会增强后续产生的分裂弹。";
                case UpgradeKind.Haste:
                    return "增加 20% 基础射击频率，更快形成火力覆盖。";
                case UpgradeKind.Mobility:
                    return "移动速度 +0.8，更灵活地穿行于敌群之间。";
                case UpgradeKind.FollowUpCount:
                    return "原始子弹命中后，向附近最近的其他敌人射出追击弹。每级 +1 发，基础伤害 7。";
                case UpgradeKind.FollowUpPower:
                    return "每颗追击弹伤害 +3.5。数量不变，主弹伤害不变。";
                default:
                    return "立即恢复 30 点生命。生命值上限为 100。";
            }
        }

        void OnDestroy()
        {
            if (font)
            {
                Destroy(font);
            }
        }
    }
}
