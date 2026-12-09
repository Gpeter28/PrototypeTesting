using Peter28.System.UpgradeTreeSystem;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingUpgradeDemoBuilder
    {
        public const string TreePath = FishingDemoBuilder.Root + "/Data/FishingUpgradeTree.asset";

        [MenuItem("Tools/Peter28/Fishing/安装或打开节点升级树")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("请退出 Play Mode 后安装场景入口。");
            }
            FishingGame game = UnityEngine.Object.FindAnyObjectByType<FishingGame>();
            if (game == null)
            {
                EditorSceneManager.OpenScene(FishingDemoBuilder.ScenePath);
                game = UnityEngine.Object.FindAnyObjectByType<FishingGame>();
            }
            Install(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            AssetDatabase.SaveAssets();
            UpgradeTreeEditorWindow.Open(game.Balance.UpgradeTree);
        }

        public static void Install(FishingGame game)
        {
            game.Balance.UpgradeTree = GetOrCreateTree();
            EditorUtility.SetDirty(game.Balance);
            if (game.UpgradeScreen == null)
            {
                GameObject screen = new GameObject("Upgrade tree screen", typeof(UIDocument), typeof(FishingUpgradeScreen));
                game.UpgradeScreen = screen.GetComponent<FishingUpgradeScreen>();
            }
            UIDocument document = game.UpgradeScreen.GetComponent<UIDocument>();
            document.panelSettings = BuildPanel();
            document.sortingOrder = 2000;
            game.UpgradeScreen.Styles = AssetDatabase.LoadAssetAtPath<StyleSheet>(UpgradeTreeEditorWindow.GraphStyle);
            ReplaceShop(game.Hud);
            EditorUtility.SetDirty(game);
            EditorUtility.SetDirty(game.UpgradeScreen);
            EditorUtility.SetDirty(game.Hud);
        }

        public static UpgradeTreeAsset GetOrCreateTree()
        {
            UpgradeTreeAsset existing = AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(TreePath);
            if (existing != null)
            {
                return existing;
            }
            UpgradeTreeAsset tree = ScriptableObject.CreateInstance<UpgradeTreeAsset>();
            tree.Title = "潮汐钓场 · 钓手成长图";
            tree.RootId = "origin";
            Add(tree, "origin", "初学钓手", "从码头出发。扩充鱼群，并搭配钓具和伙伴提升收获。", "钓", Vector2.zero, null, 0, 1, null, 0f).StartsUnlocked = true;
            Add(tree, "efficient_hook", "轻巧鱼钩", "让每一次咬钩都少消耗一点能量。", "钩", new Vector2(-180f, -115f), "origin", 45, 3, "efficiency", 1f);
            Add(tree, "polished_hook", "精磨钩尖", "钩尖越锋利，鱼饵越耐用。", "钩", new Vector2(-360f, -235f), "efficient_hook", 135, 3, "efficiency", 1f, 2);
            Add(tree, "tide_hook", "潮汐轻钩", "第二章解锁的节能工艺。", "钩", new Vector2(-555f, -295f), "polished_hook", 320, 2, "efficiency", 1f, 2, 2);
            Add(tree, "rich_bait", "浓香鱼饵", "给每份鱼饵增加能量储备。", "饵", new Vector2(-505f, -90f), "efficient_hook", 110, 3, "energy", 15f);
            Add(tree, "fast_reel", "顺滑卷线", "缩短等待咬钩的时间。", "速", new Vector2(180f, -115f), "origin", 45, 3, "speed", 1f);
            Add(tree, "precision_reel", "精密齿轮", "更快填满咬钩进度。", "速", new Vector2(360f, -235f), "fast_reel", 135, 3, "speed", 1f, 2);
            Add(tree, "tide_reel", "潮汐卷线器", "第二章的进阶卷线技术。", "速", new Vector2(555f, -295f), "precision_reel", 320, 2, "speed", 1f, 2, 2);
            UpgradeNode bait = Add(tree, "spare_case", "备用饵盒", "携带更多备用鱼饵，延长每轮钓鱼时间。", "盒", new Vector2(505f, -90f), "fast_reel", 180, 2, "bait", 1f);
            bait.Conditions.Add(Counter("total_fish", 20, "累计钓起鱼类"));
            Add(tree, "helper_one", "码头伙伴", "雇一位自动钓手。咬钩消耗共享鱼饵能量。", "伴", new Vector2(-180f, 115f), "origin", 100, 1, "helpers", 1f);
            Add(tree, "helper_two", "双人搭档", "第二章再招募一位钓手。", "伴", new Vector2(-360f, 235f), "helper_one", 260, 1, "helpers", 1f, 1, 2);
            Add(tree, "helper_three", "海湾小队", "第三章组成三人钓手队伍。", "伴", new Vector2(-555f, 295f), "helper_two", 520, 1, "helpers", 1f, 1, 3);
            UpgradeNode supplies = Add(tree, "shared_supplies", "伙伴补给", "为共享能量池补充更充足的鱼饵。", "饵", new Vector2(-505f, 90f), "helper_one", 150, 2, "energy", 20f);
            supplies.Conditions.Add(Counter("completed_trips", 2, "完成钓鱼轮次"));
            Add(tree, "scent_cloud", "诱鱼香气", "扩大鱼钩周围的诱鱼范围。", "域", new Vector2(180f, 115f), "origin", 45, 3, "radius", 1f);
            Add(tree, "wide_scent", "扩散香气", "更容易覆盖游动中的鱼群。", "域", new Vector2(360f, 235f), "scent_cloud", 135, 3, "radius", 1f, 2);
            Add(tree, "ocean_scent", "海湾回响", "第三章解锁的大范围诱鱼能力。", "域", new Vector2(555f, 295f), "wide_scent", 320, 2, "radius", 1f, 2, 3);
            UpgradeNode blend = Add(tree, "secret_blend", "复合鱼饵", "范围与速度路线任一入门，且到达第二章后即可研发。", "合", new Vector2(505f, 90f), "scent_cloud", 220, 2, "radius", 0.5f, 1, 2);
            blend.PrerequisiteMode = UpgradeRequirementMode.Any;
            blend.Prerequisites.Add(new UpgradePrerequisite
            {
                NodeId = "fast_reel",
                Level = 1
            });
            blend.Effects.Add(new UpgradeEffect
            {
                Stat = "speed",
                Amount = 0.5f
            });
            AddPopulationBranch(tree);
            AssetDatabase.CreateAsset(tree, TreePath);
            return tree;
        }

        public static void AddPopulationBranch(UpgradeTreeAsset tree)
        {
            // Explicit migration for existing trees; never replace a designer's edited node.
            Vector2 origin = tree.Find(tree.RootId).Position;
            if (tree.Find("fish_school") == null)
            {
                Add(tree, "fish_school", "撒饵聚鱼", "每级永久增加 6 尾鱼。鱼群更密集，减少寻找目标的时间。", "鱼", origin + new Vector2(0f, -180f), tree.RootId, 30, 3, "population", 6f);
            }
            if (tree.Find("fish_migration") == null)
            {
                Add(tree, "fish_migration", "鱼群迁入", "第二章吸引更多鱼群。搭配范围和自动钓手，让密度转化为收获。", "群", origin + new Vector2(0f, -340f), "fish_school", 120, 3, "population", 10f, 3, 2);
            }
            if (tree.Find("abundant_bay") == null)
            {
                Add(tree, "abundant_bay", "丰饶海湾", "第三章继续扩充鱼群，让整片海湾热闹起来。", "海", origin + new Vector2(0f, -500f), "fish_migration", 380, 2, "population", 15f, 3, 3);
            }
            if (tree.Find("living_water") == null)
            {
                Add(tree, "living_water", "活水循环", "加快钓起后的鱼群补充，减少高效率钓手等待新鱼的时间。", "潮", origin + new Vector2(-180f, -410f), "fish_school", 90, 3, "restock", 0.25f, 2);
            }
        }

        private static UpgradeNode Add(UpgradeTreeAsset tree, string id, string title, string description, string symbol, Vector2 position, string parent, int cost, int maximum, string stat, float amount, int requiredLevel = 1, int chapter = 0)
        {
            UpgradeNode node = new UpgradeNode
            {
                Id = id,
                Title = title,
                Description = description,
                Symbol = symbol,
                Position = position,
                Cost = cost,
                MaxLevel = maximum,
                CostGrowth = 1.65f
            };
            if (!string.IsNullOrEmpty(parent))
            {
                node.Prerequisites.Add(new UpgradePrerequisite
                {
                    NodeId = parent,
                    Level = requiredLevel
                });
            }
            if (!string.IsNullOrEmpty(stat))
            {
                node.Effects.Add(new UpgradeEffect
                {
                    Stat = stat,
                    Amount = amount
                });
            }
            if (chapter > 0)
            {
                node.Conditions.Add(new UpgradeCondition
                {
                    Kind = UpgradeConditionKind.StoryChapter,
                    Amount = chapter
                });
            }
            tree.Nodes.Add(node);
            return node;
        }

        private static UpgradeCondition Counter(string key, int amount, string label)
        {
            return new UpgradeCondition
            {
                Kind = UpgradeConditionKind.Counter,
                Key = key,
                Amount = amount,
                Label = label
            };
        }

        private static PanelSettings BuildPanel()
        {
            string root = FishingDemoBuilder.Root + "/Data/";
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(root + "UpgradePanel.asset");
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, root + "UpgradePanel.asset");
            }
            PanelTextSettings text = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(root + "UpgradeTextSettings.asset");
            if (text == null)
            {
                text = ScriptableObject.CreateInstance<PanelTextSettings>();
                Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/SwarmDemo/Art/DemoChinese.ttf");
                FontAsset font = FontAsset.CreateFontAsset(source);
                font.name = "Upgrade Chinese";
                AssetDatabase.CreateAsset(font, root + "UpgradeChinese.asset");
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (Texture2D atlas in font.atlasTextures)
                {
                    AssetDatabase.AddObjectToAsset(atlas, font);
                }
                text.defaultFontAsset = font;
                text.fallbackFontAssets = new global::System.Collections.Generic.List<FontAsset>
                {
                    font
                };
                AssetDatabase.CreateAsset(text, root + "UpgradeTextSettings.asset");
            }
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.textSettings = text;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Scripts/System/UpgradeTreeSystem/Runtime/UI/UpgradeTheme.tss");
            panel.sortingOrder = 2000f;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static void ReplaceShop(FishingHud hud)
        {
            RectTransform menu = hud.MenuRoot.GetComponent<RectTransform>();
            if (hud.TreeButton != null)
            {
                return;
            }
            foreach (UnityEngine.UI.Button button in hud.UpgradeButtons)
            {
                if (button != null)
                {
                    UnityEngine.Object.DestroyImmediate(button.transform.parent.gameObject);
                }
            }
            hud.UpgradeButtons = new UnityEngine.UI.Button[0];
            hud.UpgradeLevels = new TMP_Text[0];
            hud.UpgradeDescriptions = new TMP_Text[0];
            hud.UpgradeCosts = new TMP_Text[0];
            FishingHudBuilder.SetFont(hud.MenuTitle.font);
            TMP_Text[] existing = menu.GetComponentsInChildren<TMP_Text>();
            foreach (TMP_Text label in existing)
            {
                if (label.text == "码头工坊")
                {
                    label.text = "一张属于你的成长图";
                    label.rectTransform.sizeDelta = new Vector2(640f, 42f);
                }
                if (label.text == "好装备，让下一竿更值得。")
                {
                    label.text = "不止是一件装备，而是一条新的路线。";
                }
            }
            Color gold = FishingArtBuilder.ColorOf("F7CF7A");
            Color muted = FishingArtBuilder.ColorOf("A5C7C2");
            Color ink = FishingArtBuilder.ColorOf("163F49");
            hud.TreeSummary = FishingHudBuilder.Text(menu, "", 677f, 125f, 670f, 105f, 18f, muted);
            string[] labels = new string[]
            {
                "起点", "节能", "速度", "钓手", "范围"
            };
            Vector2[] points = new Vector2[]
            {
                new Vector2(1020f, 320f),
                new Vector2(820f, 255f),
                new Vector2(1220f, 255f),
                new Vector2(820f, 385f),
                new Vector2(1220f, 385f)
            };
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 delta = points[i] - points[0];
                RectTransform line = FishingHudBuilder.Panel(menu, "Tree route", points[0].x, points[0].y, delta.magnitude, 2f, muted);
                line.pivot = new Vector2(0f, 0.5f);
                line.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>(FishingArtBuilder.ArtPath + "/Circle.png");
            for (int i = 0; i < points.Length; i++)
            {
                RectTransform node = FishingHudBuilder.Panel(menu, "Route " + labels[i], points[i].x - 34f, points[i].y - 34f, 68f, 68f, i == 0 ? gold : ink);
                node.GetComponent<UnityEngine.UI.Image>().sprite = circle;
                TMP_Text label = FishingHudBuilder.Text(node, labels[i], 0f, 0f, 68f, 68f, 19f, i == 0 ? ink : gold);
                label.alignment = TextAlignmentOptions.Center;
            }
            hud.TreeButton = FishingHudBuilder.Button(menu, "打开升级树    [U]    →", 675f, 476f, 695f, 61f, gold, ink, 24f, out TMP_Text buttonLabel);
        }
    }
}
