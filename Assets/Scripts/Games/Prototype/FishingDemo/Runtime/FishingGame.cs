using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingGame : MonoBehaviour
    {
        public FishingBalance Balance;
        public FishingWorldView World;
        public FishingHud Hud;
        public FishingSound Sound;
        public FishingUpgradeScreen UpgradeScreen;
        private FishingFishView[] fish;
        private readonly FishingFishView[] targets = new FishingFishView[4];
        private float castElapsed;
        private bool resultsSaved;

        public FishingProgress Progress { get; private set; }
        public FishingSession Session { get; private set; }
        public bool IsLuring { get; private set; }

        private void Start()
        {
            Progress = FishingProgress.Load();
            Session = new FishingSession(Balance, Progress);
            fish = new FishingFishView[Balance.FishPopulation];
            for (int i = 0; i < fish.Length; i++)
            {
                int index = i % Balance.Species.Length;
                fish[i] = Instantiate(World.FishPrefab, World.FishRoot);
                fish[i].name = Balance.Species[index].DisplayName + " " + i;
                fish[i].Body.sprite = Balance.Species[index].Sprite;
                fish[i].Body.sharedMaterial = Balance.Species[index].Material;
                fish[i].Body.transform.localScale = Vector3.one * Balance.Species[index].Size;
                fish[i].Initialize(Balance.Species[index], index, World.SwimBounds);
            }
            Hud.Initialize(this);
        }

        public void StartTrip()
        {
            if (!Session.Cast())
            {
                return;
            }
            if (UpgradeScreen != null)
            {
                UpgradeScreen.Close();
            }
            castElapsed = 0f;
            resultsSaved = false;
            global::System.Array.Clear(targets, 0, targets.Length);
            World.PlayerHook.transform.position = World.PlayerHook.RodTip;
            Sound.PlayCast();
            Hud.Notify("准备下钩 · 移动鼠标寻找鱼群");
        }

        public void ReelIn()
        {
            if (Session.Finish("主动收竿，渔获已售出"))
            {
                SaveResults();
            }
        }

        public void ReplaceBait()
        {
            if (Session.ReplaceBait())
            {
                global::System.Array.Clear(targets, 0, targets.Length);
                Hud.Notify("新鱼饵已装好 · 能量回满");
                Sound.PlayCast();
            }
        }

        public void BuyUpgrade(int index)
        {
            if (Session.Buy((FishingUpgrade)index))
            {
                Progress.Save();
                Sound.PlayPurchase();
                Hud.Notify("装备升级成功 · 下次出竿生效");
            }
        }

        public bool BuyUpgradeNode(string id)
        {
            if (!Session.BuyNode(id, out string reason))
            {
                Hud.Notify(reason);
                return false;
            }
            Progress.Save();
            Sound.PlayPurchase();
            return true;
        }

        public void ReachStoryChapter(int chapter)
        {
            if (Progress != null)
            {
                Progress.UpgradeState.StoryChapter = Mathf.Max(Progress.UpgradeState.StoryChapter, chapter);
                Progress.Save();
            }
        }

        public void CompleteStoryFlag(string flag)
        {
            if (Progress != null && !string.IsNullOrWhiteSpace(flag) && !Progress.UpgradeState.StoryFlags.Contains(flag))
            {
                Progress.UpgradeState.StoryFlags.Add(flag);
                Progress.Save();
            }
        }

        private void Update()
        {
            if (Session == null)
            {
                return;
            }
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < fish.Length; i++)
            {
                fish[i].Swim(deltaTime);
            }
            HandleInput();
            IsLuring = false;
            if (Session.Phase == FishingPhase.Casting)
            {
                castElapsed += deltaTime;
                float t = Mathf.Clamp01(castElapsed / 1.05f);
                Vector3 position = Vector3.Lerp(World.PlayerHook.RodTip, new Vector3(0f, 2.4f, 0f), t);
                position.y += Mathf.Sin(t * Mathf.PI) * 2f;
                World.PlayerHook.transform.position = position;
                if (t >= 1f)
                {
                    Session.LandHook();
                }
            }
            else if (Session.Phase == FishingPhase.Fishing)
            {
                TickFishing(deltaTime);
            }
            bool active = Session.Phase == FishingPhase.Fishing || Session.Phase == FishingPhase.Casting;
            World.PlayerHook.Refresh(Session.CatchRadius, IsLuring, active);
            for (int i = 0; i < World.HelperHooks.Length; i++)
            {
                World.HelperHooks[i].Refresh(Session.CatchRadius * 0.8f, active && Session.Energy > 0f, active && i < Session.HelperCount);
            }
            if (Session.Phase == FishingPhase.Results && !resultsSaved)
            {
                SaveResults();
            }
            Hud.Refresh();
        }

        private void HandleInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }
            if (UpgradeScreen != null && UpgradeScreen.IsOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.uKey.wasPressedThisFrame)
                {
                    UpgradeScreen.Close();
                }
                return;
            }
            if (keyboard.uKey.wasPressedThisFrame && UpgradeScreen != null)
            {
                UpgradeScreen.Open(this);
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (Session.Phase == FishingPhase.Fishing)
                {
                    ReplaceBait();
                }
                else if (Session.Phase == FishingPhase.Harbor || Session.Phase == FishingPhase.Results)
                {
                    StartTrip();
                }
            }
            if (keyboard.rKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                ReelIn();
            }
            if (keyboard.mKey.wasPressedThisFrame)
            {
                Sound.ToggleMute();
            }
        }

        private void TickFishing(float deltaTime)
        {
            Mouse mouse = Mouse.current;
            bool onUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (mouse != null && !onUi && Application.isFocused)
            {
                Vector3 destination = World.ScreenToWater(mouse.position.ReadValue());
                World.PlayerHook.transform.position = Vector3.MoveTowards(World.PlayerHook.transform.position, destination, deltaTime * 12f);
                IsLuring = mouse.leftButton.isPressed && Session.Energy > 0f && mouse.position.ReadValue().y < Screen.height * 0.8f;
            }
            Session.Tick(deltaTime, IsLuring);
            if (IsLuring)
            {
                WorkHook(0, World.PlayerHook, deltaTime, 1f);
            }
            for (int i = 0; i < Session.HelperCount; i++)
            {
                FishingHookView helper = World.HelperHooks[i];
                float x = -9f + i * 8f + Mathf.Sin(Time.time * 0.3f + i) * 2.2f;
                float y = -1.8f + Mathf.Sin(Time.time * 0.22f + i * 2f) * 3.3f;
                helper.transform.position = new Vector3(Mathf.Clamp(x, World.SwimBounds.xMin, World.SwimBounds.xMax), y, 0f);
                WorkHook(i + 1, helper, deltaTime, 0.65f);
            }
        }

        private void WorkHook(int index, FishingHookView hook, float deltaTime, float speedMultiplier)
        {
            if (Session.Phase != FishingPhase.Fishing || Session.Energy <= 0f)
            {
                return;
            }
            float radius = Session.CatchRadius * (index == 0 ? 1f : 0.8f);
            FishingFishView target = targets[index];
            if (target == null || !target.Available || target.Claimed || Vector3.Distance(target.transform.position, hook.transform.position) > radius * 1.25f)
            {
                target = FindFish(hook.transform.position, radius);
                targets[index] = target;
            }
            if (target == null)
            {
                return;
            }
            bool complete = target.Attract(hook.transform.position, deltaTime, Session.CatchSpeed * speedMultiplier);
            if (complete && Session.Catch(target.SpeciesIndex, index > 0))
            {
                Hud.CatchPopup(target.transform.position, target.Species.Value, index > 0);
                target.Caught();
                targets[index] = null;
                Sound.PlayCatch(target.SpeciesIndex);
            }
        }

        private FishingFishView FindFish(Vector3 hook, float radius)
        {
            FishingFishView nearest = null;
            float bestDistance = radius * radius;
            for (int i = 0; i < fish.Length; i++)
            {
                float distance = (fish[i].transform.position - hook).sqrMagnitude;
                if (fish[i].Available && !fish[i].Claimed && distance < bestDistance)
                {
                    nearest = fish[i];
                    bestDistance = distance;
                }
            }
            return nearest;
        }

        private void SaveResults()
        {
            resultsSaved = true;
            Progress.Save();
            Sound.PlayPurchase();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Progress != null)
            {
                Progress.Save();
            }
        }
    }
}
