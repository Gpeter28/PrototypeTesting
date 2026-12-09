using Peter28.System.TutorialSystem;
using Peter28.System.UILayoutSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 布局、静态文字、字体和样式来自 Hud.prefab，此脚本只更新状态和响应按钮。
    public sealed class DemoHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text health;
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text timer;
        [SerializeField] private TMP_Text progress;
        [SerializeField] private TMP_Text experience;
        [SerializeField] private Image experienceFill;
        [SerializeField] private TMP_Text weapon;
        [SerializeField] private TMP_Text sound;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text upgradeLevel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultStats;
        [SerializeField] private Button startButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private UpgradeCardView[] cards;
        private DemoGame game;
        private readonly UILayoutManager layouts = new UILayoutManager();
        private RunPhase? displayedPhase;
        private int displayedLevel;
        private int displayedChoiceRevision;
        public TutorialGuide Guide { get; private set; }

        public void Initialize(DemoGame owner)
        {
            game = owner;
            layouts.Register(nameof(RunPhase.Ready), readyPanel, UILayoutMode.StackCover);
            layouts.Register(nameof(RunPhase.Upgrade), upgradePanel, UILayoutMode.StackCover);
            layouts.Register(nameof(RunPhase.Paused), pausePanel, UILayoutMode.StackCover);
            layouts.Register("Result", resultPanel, UILayoutMode.StackCover);
            var town = GetComponentInChildren<TownHud>(true);
            if (town != null)
            {
                town.Initialize(owner, layouts);
            }
            startButton.onClick.AddListener(game.StartRun);
            resumeButton.onClick.AddListener(game.TogglePause);
            restartButton.onClick.AddListener(game.Restart);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Initialize(game, i);
            }
            var tutorial = GetComponentInChildren<CitadelTutorial>(true);
            if (tutorial)
            {
                tutorial.gameObject.SetActive(game.battlefield != null);
                if (game.battlefield)
                {
                    Guide = tutorial.Initialize(game);
                }
            }
            Refresh();
        }

        private void Update()
        {
            if (game && game.Weapon != null)
            {
                Refresh();
            }
        }

        public void Refresh()
        {
            health.text = $"生命  {game.Player.Health} / 100";
            healthFill.fillAmount = game.Player.Health / 100f;
            int remaining = Mathf.CeilToInt(Mathf.Max(0, game.runDuration - game.Elapsed));
            timer.text = $"{remaining / 60:00}:{remaining % 60:00}";
            progress.text = $"LV {game.Level:00}    击败 {game.Kills:000}";
            experience.text = $"经验 {game.Experience} / {game.NextLevel}";
            experienceFill.fillAmount = Mathf.Clamp01((float)game.Experience / game.NextLevel);
            weapon.text = $"弹幕 {game.Weapon.ShotCount} 发    穿透 +{game.Weapon.PierceCount}    分裂 {game.Weapon.SplitCount}    伤害 {game.Weapon.Damage:0}    追击 {game.Weapon.FollowUpShots} 发 × {game.Weapon.FollowUpDamage:0.#}";
            sound.text = game.Muted ? "声音：关" : "声音：开";
            if (displayedPhase == game.Phase && displayedLevel == game.Level && displayedChoiceRevision == game.ChoiceRevision)
            {
                return;
            }
            displayedPhase = game.Phase;
            displayedLevel = game.Level;
            displayedChoiceRevision = game.ChoiceRevision;
            switch (game.Phase)
            {
                case RunPhase.Ready:
                case RunPhase.Upgrade:
                case RunPhase.Paused:
                case RunPhase.Town:
                    layouts.Replace(game.Phase.ToString());
                    break;
                case RunPhase.Won:
                case RunPhase.Lost:
                    layouts.Replace("Result");
                    break;
                default:
                    layouts.CloseTop();
                    break;
            }
            if (game.Phase == RunPhase.Upgrade)
            {
                upgradeLevel.text = game.SupportSelection ? "城防征募 / 支援卡测试 · 按 1 / 2 / 3 或点击选择"
                    : $"LEVEL {game.Level:00}   /   三选一 · 按 1 / 2 / 3 或点击选择";
                for (int i = 0; i < cards.Length; i++)
                {
                    cards[i].gameObject.SetActive(i < game.Choices.Count);
                    if (i < game.Choices.Count)
                    {
                        cards[i].Display(game.Choices[i]);
                    }
                }
                if (Gamepad.current != null && game.Choices.Count > 0)
                {
                    cards[0].GetComponentInChildren<Button>().Select();
                }
            }
            resultTitle.text = game.Phase == RunPhase.Won ? "城门仍在 / 守城成功" : "守卫倒下 / 本局结束";
            resultStats.text = $"存活 {Mathf.FloorToInt(game.Elapsed)} 秒    击败 {game.Kills}    等级 {game.Level}";
        }
    }
}
