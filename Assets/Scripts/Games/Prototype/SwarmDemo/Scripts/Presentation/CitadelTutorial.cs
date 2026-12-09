using Peter28.System.TutorialSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelTutorial : MonoBehaviour
    {
        private const string DismissedKey = "SwarmDemo.CitadelTutorial.Dismissed.v1";
        private const int LastLesson = 4;
        internal const string Move = "move";
        internal const string Dash = "dash";
        internal const string Aim = "aim";
        internal const string FreeBattle = "free-battle";
        private const string Toggle = "toggle-guide";

        [SerializeField] private GameObject lessonPanel;
        [SerializeField] private TMP_Text lessonTitle;
        [SerializeField] private TMP_Text lessonInstruction;
        [SerializeField] private Button toggleButton;
        [SerializeField] private TMP_Text toggleLabel;
        [SerializeField] private TMP_Text waveLabel;
        [SerializeField] private TMP_Text tacticalHint;
        [SerializeField] private TMP_Text dashLabel;

        private DemoGame game;
        private TutorialGuide guide;
        private float startDistance;
        private int startDashes;
        private int startVolleys;
        private int startExperience;
        private float completionUntil = -1f;
        private string idleSubtitle;
        private string idleControls;
        private bool showingBattle;
        private int displayedWave;
        private bool displayedRegroup;
        private int displayedSeconds = -1;
        private int displayedDash = -1;

        public TutorialGuide Initialize(DemoGame owner)
        {
            game = owner;
            idleSubtitle = waveLabel.text;
            idleControls = tacticalHint.text;
            toggleButton.onClick.AddListener(ToggleLesson);
            var navigation = toggleButton.navigation;
            navigation.mode = Navigation.Mode.None;
            toggleButton.navigation = navigation;
            toggleButton.gameObject.SetActive(false);
            dashLabel.gameObject.SetActive(false);
            guide = gameObject.AddComponent<TutorialGuide>();
            guide.Configure(DismissedKey,
                new TutorialStep("walk", new TutorialTarget(Move)),
                new TutorialStep("charge", new TutorialTarget(Move), new TutorialTarget(Dash)),
                new TutorialStep("shoot", new TutorialTarget(Aim, AimArea)),
                new TutorialStep("collect", new TutorialTarget(Move)));
            guide.SetPersistentTargets(TutorialTarget.ForRect(Toggle, () => (RectTransform)toggleButton.transform, false));
            guide.Changed += RefreshLesson;
            RefreshLesson();
            return guide;
        }

        private Rect AimArea()
        {
            // Reserve a firing lane between the top status bar and the lesson and recruitment controls.
            var camera = game.arenaCamera;
            Rect pixels = camera.pixelRect;
            Rect bounds = game.battlefield.playerBounds;
            Vector2 min = camera.WorldToScreenPoint(bounds.min);
            Vector2 max = camera.WorldToScreenPoint(bounds.max);
            return Rect.MinMaxRect(Mathf.Max(min.x, pixels.xMin + pixels.width * .27f),
                Mathf.Max(min.y, pixels.yMin + pixels.height * .29f),
                Mathf.Min(max.x, pixels.xMin + pixels.width * .91f),
                Mathf.Min(max.y, pixels.yMin + pixels.height * .72f));
        }

        private void Update()
        {
            if (!game)
            {
                return;
            }

            if (showingBattle != game.Running)
            {
                showingBattle = game.Running;
                toggleButton.gameObject.SetActive(showingBattle);
                lessonPanel.SetActive(showingBattle && (guide.IsActive || completionUntil > game.Elapsed));
                dashLabel.gameObject.SetActive(showingBattle && (!guide.IsActive || guide.StepIndex == 1));
                if (!showingBattle)
                {
                    waveLabel.text = idleSubtitle;
                    tacticalHint.text = idleControls;
                    displayedSeconds = -1;
                }
            }

            if (!showingBattle)
            {
                return;
            }

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.hKey.wasPressedThisFrame)
                || (pad != null && pad.leftStickButton.wasPressedThisFrame))
            {
                ToggleLesson();
            }

            UpdateBattleStatus();
            if (guide.IsActive && IsLessonComplete())
            {
                if (guide.StepIndex == LastLesson - 1)
                {
                    completionUntil = game.Elapsed + 4f;
                }
                guide.Advance();
            }
            else if (!guide.IsActive && completionUntil >= 0f && game.Elapsed >= completionUntil)
            {
                completionUntil = -1f;
                lessonPanel.SetActive(false);
            }
        }

        private void UpdateBattleStatus()
        {
            var assault = game.Assault;
            if (assault != null)
            {
                int seconds = Mathf.CeilToInt(assault.SecondsRemaining);
                if (displayedSeconds != seconds || displayedWave != assault.Wave || displayedRegroup != assault.Regrouping)
                {
                    displayedWave = assault.Wave;
                    displayedRegroup = assault.Regrouping;
                    displayedSeconds = seconds;
                    string stage = assault.Regrouping ? "整备" : assault.Title;
                    waveLabel.text = $"第 {assault.Wave} / {CitadelAssault.WaveCount} 波    {stage}    {seconds} 秒";
                    tacticalHint.text = guide.IsActive ? "守卫训练中     H / L3 跳过教学"
                        : $"{assault.Hint}      ·      T / View 入城     Esc / Menu 暂停     M 静音";
                }
            }

            int tenths = Mathf.CeilToInt(game.Player.DashCooldownRemaining * 10f);
            if (tenths != displayedDash)
            {
                displayedDash = tenths;
                dashLabel.text = tenths == 0 ? "冲刺就绪   Shift / RB" : $"冲刺冷却   {tenths * 0.1f:0.0}s";
            }
        }

        private void ToggleLesson()
        {
            if (!game.Running || !guide.AllowsAction(Toggle))
            {
                return;
            }

            completionUntil = -1f;
            if (guide.IsActive)
            {
                guide.Skip();
            }
            else
            {
                guide.Begin();
            }
        }

        private bool IsLessonComplete()
        {
            switch (guide.StepIndex + 1)
            {
                case 1:
                    return game.Player.DistanceMoved - startDistance >= 2f;
                case 2:
                    return game.Player.DashCount > startDashes;
                case 3:
                    return game.Player.ManualVolleyCount > startVolleys;
                case 4:
                    return game.Experience > startExperience;
                default:
                    return false;
            }
        }

        private void RefreshLesson()
        {
            displayedSeconds = -1;
            lessonPanel.SetActive(game.Running && (guide.IsActive || completionUntil > game.Elapsed));
            dashLabel.gameObject.SetActive(game.Running && (!guide.IsActive || guide.StepIndex == 1));
            toggleLabel.text = guide.IsActive ? "跳过教学   H / L3" : "重看教学   H / L3";
            switch (guide.StepIndex + 1)
            {
                case 1:
                    completionUntil = -1f;
                    startDistance = game.Player.DistanceMoved;
                    SetPrompt("走位迎敌", "用 WASD、方向键或左摇杆走两步。弩会自动射击附近的敌人。");
                    break;
                case 2:
                    startDashes = game.Player.DashCount;
                    SetPrompt("冲过敌阵", "朝想去的方向移动，按 Shift 或手柄 RB 冲刺。冲刺途中可避开伤害。");
                    break;
                case 3:
                    startVolleys = game.Player.ManualVolleyCount;
                    SetPrompt("瞄准射击", "在战场亮框内按住鼠标右键，或拨动右摇杆，直到射出一箭。");
                    break;
                case 4:
                    startExperience = game.Experience;
                    SetPrompt("拾取经验", "用 WASD、方向键或左摇杆靠近青色经验石，拾到一颗即可完成训练。");
                    break;
                default:
                    if (completionUntil > game.Elapsed)
                    {
                        lessonTitle.text = "守卫训练完成";
                        lessonInstruction.text = "现在可入城、征募和暂停。升级时用 1 / 2 / 3、鼠标或手柄选强化。";
                    }
                    break;
            }
        }

        private void SetPrompt(string title, string instruction)
        {
            lessonTitle.text = $"守卫训练  {guide.StepIndex + 1} / {LastLesson}     {title}";
            lessonInstruction.text = instruction;
        }

        private void OnDestroy()
        {
            if (guide)
            {
                guide.Changed -= RefreshLesson;
            }
        }
    }
}
