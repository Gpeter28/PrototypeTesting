using TMPro;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingHud : MonoBehaviour
    {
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

        public void Initialize(FishingGame owner)
        {
            game = owner;
            StartButton.onClick.AddListener(game.StartTrip);
            ReelButton.onClick.AddListener(game.ReelIn);
            BaitButton.onClick.AddListener(game.ReplaceBait);
            SoundButton.onClick.AddListener(game.Sound.ToggleMute);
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
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }
            nextRefresh = Time.unscaledTime + 0.08f;
            FishingSession session = game.Session;
            FishingProgress progress = game.Progress;
            bool inWater = session.Phase == FishingPhase.Fishing || session.Phase == FishingPhase.Casting;
            MenuRoot.SetActive(!inWater);
            CollectionLabel.gameObject.SetActive(!inWater);
            RunRoot.SetActive(inWater);
            Wallet.text = $"{progress.Coins:N0}  金币";
            SoundLabel.text = game.Sound.Muted ? "声音  关  [M]" : "声音  开  [M]";
            Toast.gameObject.SetActive(Time.unscaledTime < notificationUntil);
            if (inWater)
            {
                EnergyFill.fillAmount = session.Energy / session.MaximumEnergy;
                EnergyFill.color = session.Energy < 22f ? new Color(1f, 0.48f, 0.34f) : new Color(0.99f, 0.79f, 0.4f);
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
                    PromptLabel.text = "当前鱼饵已耗尽 · 按 SPACE 换上新鱼饵";
                }
                else
                {
                    PromptLabel.text = game.IsLuring ? "正在诱鱼 · 留在范围内，等待咬钩" : "鼠标移动鱼钩   ·   靠近鱼群，按住左键诱鱼";
                }
                return;
            }
            bool result = session.Phase == FishingPhase.Results;
            MenuEyebrow.text = result ? "TRIP COMPLETE  /  本轮结算" : "A LITTLE FURTHER, EVERY CAST  /  钓得更远一点";
            MenuTitle.text = result ? $"+ {session.HaulValue:N0} <size=25>金币</size>" : "潮起了，去钓鱼。";
            MenuDescription.text = result ? $"{session.EndReason}\n{session.Elapsed:0} 秒 · {session.FishCount} 尾渔获 · 钓手贡献 {session.HelperFishCount} 尾" : $"把鱼钩送进鱼群，带回第一桶金。\n每轮 {session.StartingBaits + 1} 份鱼饵，收获换成下一次的好装备。";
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
                CatchList.text = "01   移动鼠标，把鱼钩靠近鱼群\n02   按住左键诱鱼，填满咬钩进度\n03   空格换饵，R 收竿并出售渔获\n\n越深处的鱼，价值越高，也更费饵。";
            }
            CollectionLabel.text = $"已出竿 {progress.CompletedTrips} 次    ·    累计 {progress.TotalFish} 尾    ·    最佳 {progress.BestHaul} 金币";
            if (TreeSummary != null)
            {
                TreeSummary.text = "剧情第 " + progress.UpgradeState.StoryChapter + " 章\n从中心出发，选择你的成长方向。\n\n节能鱼钩 · 快速卷线 · 自动钓手 · 扩散诱饵";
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

        public void CatchPopup(Vector3 position, int value, bool helper)
        {
            Vector2 screen = game.World.WorldCamera.WorldToScreenPoint(position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRoot, screen, game.World.WorldCamera, out Vector2 local);
            Popups[popupIndex].Show(local, helper ? $"钓手 +{value}" : $"+{value}");
            popupIndex = (popupIndex + 1) % Popups.Length;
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
