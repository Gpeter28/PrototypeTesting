using TMPro;
using UnityEngine;
using Peter28.System.UpgradeTreeSystem;
using Peter28.System.UILayoutSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingHud : MonoBehaviour
    {
        internal const string FishingPage = "Fishing";
        internal const string TownPage = "Town";
        internal UILayoutManager Layouts { get; } = new UILayoutManager();
        public RectTransform CanvasRoot;
        public GameObject MenuRoot;
        public GameObject RunRoot;
        public TMP_Text Wallet;
        public TMP_Text EnergyLabel;
        public UnityEngine.UI.Image EnergyFill;
        public TMP_Text BaitLabel;
        public TMP_Text HaulLabel;
        public TMP_Text DepthLabel;
        public TMP_Text PromptLabel;
        public TMP_Text MenuEyebrow;
        public TMP_Text MenuTitle;
        public TMP_Text MenuDescription;
        public TMP_Text CatchList;
        public TMP_Text StartLabel;
        public TMP_Text CollectionLabel;
        public TMP_Text Toast;
        public TMP_Text SoundLabel;
        public UnityEngine.UI.Button StartButton;
        public UnityEngine.UI.Button ReelButton;
        public UnityEngine.UI.Button BaitButton;
        public UnityEngine.UI.Button SoundButton;
        public UnityEngine.UI.Button TreeButton;
        public TMP_Text TreeSummary;
        public UnityEngine.UI.Button[] UpgradeButtons;
        public TMP_Text[] UpgradeLevels;
        public TMP_Text[] UpgradeDescriptions;
        public TMP_Text[] UpgradeCosts;
        public FishingPopup[] Popups;
        private FishingGame game;
        private float notificationUntil;
        private float nextRefresh;
        private int popupIndex;
        private TMP_Text autoBaitLabel;
        private TMP_Text continuousLabel;
        private TMP_Text goalLabel;
        public UnityEngine.UI.Button AutoBaitButton { get; private set; }
        public UnityEngine.UI.Button ContinuousButton { get; private set; }

        public void Initialize(FishingGame owner)
        {
            game = owner;
            Layouts.Register(FishingPage, GetComponent<Canvas>(), UILayoutMode.StackCover);
            if (game.Town != null)
            {
                Layouts.Register(TownPage, game.Town.Hud.GetComponent<Canvas>(), UILayoutMode.StackCover);
            }
            if (game.UpgradeScreen != null)
            {
                game.UpgradeScreen.RegisterLayout(Layouts);
            }
            Layouts.Register(nameof(MenuRoot), MenuRoot);
            Layouts.Register(nameof(RunRoot), RunRoot);
            Layouts.Replace(game.Town != null ? TownPage : FishingPage);
            BuildAssistControls();
            StartButton.onClick.AddListener(game.StartTrip);
            ReelButton.onClick.AddListener(game.ReelIn);
            BaitButton.onClick.AddListener(game.ReplaceBait);
            SoundButton.onClick.AddListener(game.ToggleSound);
            if (TreeButton != null)
            {
                TreeButton.onClick.AddListener(() =>
                {
                    game.UpgradeScreen.Open(game);
                });
            }
            for (int i = 0; i < UpgradeButtons.Length; i++)
            {
                int index = i;
                UpgradeButtons[i].onClick.AddListener(() =>
                {
                    game.BuyUpgrade(index);
                });
            }
            Refresh();
        }

        public void Refresh()
        {
            float fill = game.Session.Energy / game.Session.MaximumEnergy;
            EnergyFill.fillAmount = Mathf.Lerp(EnergyFill.fillAmount, fill, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }
            nextRefresh = Time.unscaledTime + 0.08f;
            FishingSession session = game.Session;
            FishingProgress progress = game.Progress;
            bool inWater = session.Phase == FishingPhase.Fishing || session.Phase == FishingPhase.Casting;
            Layouts.SetVisible(nameof(MenuRoot), !inWater);
            CollectionLabel.gameObject.SetActive(!inWater);
            Layouts.SetVisible(nameof(RunRoot), inWater);
            Wallet.text = $"{progress.Coins:N0}  金币";
            SoundLabel.text = game.Sound.Muted ? "声音  关  [M]" : "声音  开  [M]";
            Toast.gameObject.SetActive(Time.unscaledTime < notificationUntil);
            if (inWater)
            {
                EnergyFill.color = fill < 0.2f ? new Color(1f, 0.48f, 0.34f) : new Color(0.99f, 0.79f, 0.4f);
                autoBaitLabel.text = "[B] 自动换饵  " + (progress.AutoReplaceBait ? "开" : "关");
                continuousLabel.text = "[F] 持续诱鱼  " + (game.ContinuousLure ? "开" : "关");
                goalLabel.text = "鱼群 " + game.AvailableFishCount + " / " + game.ActiveFishPopulation + " 尾  ·  补充 ×" + session.RestockSpeed.ToString("0.00") + "\n本轮 " + session.GoldPerMinute.ToString("0") + " 金币/分钟\n\n" + NextUpgradeGoal();
                EnergyLabel.text = $"鱼饵能量<pos=220>{Mathf.CeilToInt(session.Energy):000} / {session.MaximumEnergy:0}";
                BaitLabel.text = $"备用鱼饵   {session.SpareBaits} / {session.StartingBaits}";
                HaulLabel.text = $"{session.FishCount:00} 尾  ·  {session.HaulValue:N0} 金币";
                float depth = Mathf.Max(0f, FishingWorldView.Waterline - game.World.PlayerHook.transform.position.y);
                DepthLabel.text = $"水深  {depth * 2f:00.0} m";
                BaitButton.interactable = session.Phase == FishingPhase.Fishing && session.SpareBaits > 0 && session.Energy < session.MaximumEnergy;
                if (session.Phase == FishingPhase.Casting)
                {
                    PromptLabel.text = "正在抛竿…";
                }
                else if (session.Energy <= 0f)
                {
                    PromptLabel.text = progress.AutoReplaceBait ? "鱼饵耗尽 · 正在自动换饵…" : "鱼饵耗尽 · 按 SPACE 换饵，或 B 开启自动换饵";
                }
                else if (game.PlayerTarget != null && game.PlayerTarget.Available)
                {
                    FishingFishView target = game.PlayerTarget;
                    string action = game.IsLuring ? $"咬钩 {target.BiteProgress:P0}" : "按住左键 / F 持续诱鱼";
                    PromptLabel.text = $"{target.Species.DisplayName} · {target.Species.Value} 金币    {action}";
                }
                else
                {
                    PromptLabel.text = "移动到鱼群旁 · 目标亮圈后按住左键，或按 F 持续诱鱼";
                }
                if (game.Tutorial != null && game.Tutorial.Guide.IsActive)
                {
                    autoBaitLabel.text = "自动换饵  ·  教程中暂停";
                    continuousLabel.text = "持续诱鱼  ·  教程中暂停";
                    if (game.Tutorial.Guide.StepIndex == 2)
                    {
                        PromptLabel.text = "渔获已装好，可以收竿。";
                    }
                    else if (session.Phase == FishingPhase.Fishing)
                    {
                        PromptLabel.text = game.IsLuring && game.PlayerTarget != null ? $"练习鱼  ·  咬钩 {game.PlayerTarget.BiteProgress:P0}" : "练习鱼在金框内";
                    }
                }
                return;
            }
            bool result = session.Phase == FishingPhase.Results;
            MenuEyebrow.text = result ? "TRIP COMPLETE  /  本轮结算" : "A LITTLE FURTHER, EVERY CAST  /  钓得更远一点";
            MenuTitle.text = result ? $"+ {session.HaulValue:N0} <size=25>金币</size>" : "潮起了，去钓鱼。";
            MenuDescription.text = result ? $"{session.EndReason} · {session.GoldPerMinute:0} 金币/分钟\n{session.Elapsed:0} 秒 · {session.FishCount} 尾渔获 · 钓手贡献 {session.HelperFishCount} 尾" : $"鱼群容量 {session.FishPopulation} 尾 · 每轮 {session.StartingBaits + 1} 份鱼饵。\n钓鱼赚金币，扩大鱼群，再提升捕获效率。";
            StartLabel.text = result ? "再次抛竿    →" : "抛竿出发    →";
            if (result)
            {
                global::System.Text.StringBuilder summary = new global::System.Text.StringBuilder();
                for (int i = 0; i < game.Balance.Species.Length; i++)
                {
                    FishSpecies species = game.Balance.Species[i];
                    summary.Append(species.DisplayName).Append("   × ").Append(session.CatchCounts[i]).Append("     ");
                    summary.Append(session.CatchCounts[i] * species.Value).Append(" 金币\n");
                }
                CatchList.text = summary.ToString();
            }
            else
            {
                CatchList.text = "01   移动鼠标，亮圈标出目标鱼\n02   按住左键诱鱼，或按 F 持续诱鱼\n03   空格换饵 / B 自动换饵，R 收竿\n\n短暂松手保留进度，深水鱼价值更高。";
            }
            CollectionLabel.text = $"已出竿 {progress.CompletedTrips} 次    ·    累计 {progress.TotalFish} 尾    ·    最佳 {progress.BestHaul} 金币";
            if (TreeSummary != null)
            {
                TreeSummary.text = "鱼群容量 " + session.FishPopulation + " 尾 · 补充速度 ×" + session.RestockSpeed.ToString("0.00") + "\n剧情第 " + progress.UpgradeState.StoryChapter + " 章\n\n扩大鱼群，再配合钓速、范围和自动钓手。";
            }
            for (int i = 0; i < UpgradeButtons.Length; i++)
            {
                FishingUpgrade upgrade = (FishingUpgrade)i;
                int level = progress.Levels[i];
                int maximum = game.Balance.MaximumLevel(upgrade);
                int cost = game.Balance.UpgradeCost(upgrade, level);
                UpgradeLevels[i].text = $"LV. {level:00} / {maximum:00}";
                UpgradeCosts[i].text = level >= maximum ? "已满级" : $"{cost:N0} 金币  +";
                UpgradeButtons[i].interactable = level < maximum && progress.Coins >= cost;
                UpgradeDescriptions[i].text = UpgradeDescription(i, level);
            }
        }

        public void Notify(string message)
        {
            Toast.text = message;
            notificationUntil = Time.unscaledTime + 2.8f;
        }

        public void CatchPopup(Vector3 position, int value, bool helper, string fishName = "")
        {
            Vector2 screen = game.World.WorldCamera.WorldToScreenPoint(position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRoot, screen, game.World.WorldCamera, out Vector2 local);
            Popups[popupIndex].Show(local, helper ? $"钓手 +{value}" : $"<size=17>{fishName}</size>\n+{value} 金币");
            popupIndex = (popupIndex + 1) % Popups.Length;
        }

        private void BuildAssistControls()
        {
            RectTransform panel = (RectTransform)BaitButton.transform.parent;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 224f);
            AutoBaitButton = AssistButton(panel, "Auto bait", 124f, game.ToggleAutoBait, out autoBaitLabel);
            ContinuousButton = AssistButton(panel, "Continuous lure", 171f, game.ToggleContinuousLure, out continuousLabel);
            GameObject goalPanel = new GameObject("Next upgrade backdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform goalRect = goalPanel.GetComponent<RectTransform>();
            goalRect.SetParent(RunRoot.transform, false);
            goalRect.anchorMin = Vector2.one;
            goalRect.anchorMax = Vector2.one;
            goalRect.pivot = Vector2.one;
            goalRect.anchoredPosition = new Vector2(-32f, -355f);
            goalRect.sizeDelta = new Vector2(344f, 162f);
            UnityEngine.UI.Image goalImage = goalPanel.GetComponent<UnityEngine.UI.Image>();
            goalImage.sprite = BaitButton.image.sprite;
            goalImage.type = BaitButton.image.type;
            goalImage.color = BaitButton.image.color;
            goalImage.raycastTarget = false;
            goalLabel = Instantiate(DepthLabel, RunRoot.transform);
            goalLabel.name = "Next upgrade goal";
            goalLabel.fontSize = 16f;
            goalLabel.color = new Color(0.97f, 0.81f, 0.48f);
            goalLabel.rectTransform.anchoredPosition = new Vector2(-48f, -355f);
            goalLabel.rectTransform.sizeDelta = new Vector2(312f, 162f);
            goalLabel.raycastTarget = false;
        }

        private UnityEngine.UI.Button AssistButton(Transform parent, string title, float y, UnityEngine.Events.UnityAction action, out TMP_Text label)
        {
            UnityEngine.UI.Button button = Instantiate(BaitButton, parent);
            button.name = title;
            RectTransform rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(20f, -y);
            rect.sizeDelta = new Vector2(303f, 34f);
            button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            label = button.GetComponentInChildren<TMP_Text>();
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = Vector2.one * 0.5f;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private string NextUpgradeGoal()
        {
            UpgradeTreeRules rules = game.Session.Upgrades;
            if (rules == null || rules.ValidationErrors.Count > 0)
            {
                return "收竿后，将渔获换成装备";
            }
            UpgradeNode next = null;
            int price = int.MaxValue;
            foreach (UpgradeNode node in rules.Tree.Nodes)
            {
                int rank = rules.Level(node);
                if (rank < node.MaxLevel && rules.RequirementsMet(node) && node.Price(rank) < price)
                {
                    next = node;
                    price = node.Price(rank);
                }
            }
            if (next == null)
            {
                return "继续钓鱼，探索后续成长路线";
            }
            int missing = Mathf.Max(0, price - game.Progress.Coins - game.Session.HaulValue);
            string status = missing == 0 ? "收竿后回小镇工坊升级" : "还差 " + missing + " 金币（含本轮）";
            return "下一步 · " + next.Title + "\n" + status;
        }

        private string UpgradeDescription(int index, int level)
        {
            if (index == 0)
            {
                return $"咬钩耗能 ×{game.Balance.EnergyMultiplier(level):0.00}  →  ×{game.Balance.EnergyMultiplier(Mathf.Min(level + 1, 8)):0.00}";
            }
            if (index == 1)
            {
                return $"钓鱼速度 ×{game.Balance.CatchSpeed(level):0.00}  →  ×{game.Balance.CatchSpeed(Mathf.Min(level + 1, 8)):0.00}";
            }
            if (index == 2)
            {
                return $"自动钓手 {level} / 3 人 · 咬钩共享鱼饵能量";
            }
            return $"诱鱼半径 {game.Balance.Radius(level):0.0}  →  {game.Balance.Radius(Mathf.Min(level + 1, 8)):0.0} 米";
        }
    }
}
