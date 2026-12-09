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
        public FishingVfx Vfx;
        public FishingTown Town;
        private FishingFishView[] fish;
        private readonly FishingFishView[] targets = new FishingFishView[4];
        private float castElapsed;
        private bool resultsSaved;
        private Vector3 hookVelocity;
        private float emptyBaitTime;
        private bool lowBaitNotified;
        private bool hasFocus = true;
        private float nextContactEffect;

        public FishingProgress Progress { get; private set; }
        public FishingSession Session { get; private set; }
        public FishingTutorial Tutorial { get; private set; }
        public bool IsLuring { get; private set; }
        public bool ContinuousLure { get; private set; }
        public FishingFishView PlayerTarget { get; private set; }
        public int ActiveFishPopulation { get; private set; }

        public int AvailableFishCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ActiveFishPopulation; i++)
                {
                    if (fish[i].Available)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private void Start()
        {
            Progress = FishingProgress.Load();
            Session = new FishingSession(Balance, Progress);
            RefreshFishPopulation(true);
            Hud.Initialize(this);
            if (Town != null)
            {
                Town.Initialize(this);
            }
            Tutorial = gameObject.AddComponent<FishingTutorial>();
            Tutorial.Initialize(this);
        }

        public bool CanAct(string action)
        {
            return Tutorial == null || Tutorial.Guide.AllowsAction(action);
        }

        public void ToggleSound()
        {
            if (CanAct(FishingTutorial.Free))
            {
                Sound.ToggleMute();
            }
        }

        private void RefreshFishPopulation(bool refill)
        {
            int population = Session.FishPopulation;
            if (fish == null)
            {
                fish = new FishingFishView[population];
            }
            else if (fish.Length < population)
            {
                global::System.Array.Resize(ref fish, population);
            }
            for (int i = 0; i < fish.Length; i++)
            {
                if (i >= population)
                {
                    fish[i].gameObject.SetActive(false);
                    continue;
                }
                int index = i % Balance.Species.Length;
                bool created = fish[i] == null;
                if (created)
                {
                    fish[i] = Instantiate(World.FishPrefab, World.FishRoot);
                    fish[i].name = Balance.Species[index].DisplayName + " " + i;
                    fish[i].Body.sprite = Balance.Species[index].Sprite;
                    fish[i].Body.sharedMaterial = Balance.Species[index].Material;
                    fish[i].Body.transform.localScale = Vector3.one * Balance.Species[index].Size;
                    fish[i].Initialize(Balance.Species[index], index, World.SwimBounds);
                }
                fish[i].GraceSeconds = Balance.BiteGraceSeconds;
                fish[i].RespawnDelayMultiplier = 1f / Session.RestockSpeed;
                bool wasInactive = !fish[i].gameObject.activeSelf;
                fish[i].gameObject.SetActive(true);
                if (!created && (refill || wasInactive))
                {
                    fish[i].Restock();
                }
            }
            ActiveFishPopulation = population;
        }

        public void StartTrip()
        {
            if (!CanAct(FishingTutorial.Sail))
            {
                return;
            }
            if (Town != null && Town.IsVisible && !Town.AtDock)
            {
                Town.VisitDock();
                return;
            }
            if (!Session.Cast())
            {
                return;
            }
            if (UpgradeScreen != null)
            {
                UpgradeScreen.Close();
            }
            if (Town != null)
            {
                Town.Leave();
            }
            castElapsed = 0f;
            hookVelocity = Vector3.zero;
            emptyBaitTime = 0f;
            lowBaitNotified = false;
            ContinuousLure = false;
            PlayerTarget = null;
            resultsSaved = false;
            nextContactEffect = 0f;
            if (Vfx != null)
            {
                Vfx.Clear();
            }
            global::System.Array.Clear(targets, 0, targets.Length);
            RefreshFishPopulation(true);
            World.PlayerHook.transform.position = World.PlayerHook.RodTip;
            Sound.PlayCast();
            Hud.Notify("准备下钩 · 移动鼠标寻找鱼群");
            Tutorial.OnCast(fish[0]);
        }

        public void ReelIn()
        {
            if (CanAct(FishingTutorial.Reel) && Session.Finish("主动收竿，渔获已售出"))
            {
                SaveResults();
            }
        }

        public void ReplaceBait()
        {
            if (CanAct(FishingTutorial.Free) && Session.ReplaceBait())
            {
                emptyBaitTime = 0f;
                lowBaitNotified = false;
                Hud.Notify("新鱼饵已装好 · 能量回满");
                Sound.PlayCast();
                if (Vfx != null)
                {
                    Vfx.ReplaceBait(World.PlayerHook.transform.position);
                }
            }
        }

        public void BuyUpgrade(int index)
        {
            if (CanAct(FishingTutorial.Free) && Session.Buy((FishingUpgrade)index))
            {
                Progress.Save();
                Sound.PlayPurchase();
                Hud.Notify("装备升级成功 · 下次出竿生效");
            }
        }

        public void ToggleAutoBait()
        {
            if (!CanAct(FishingTutorial.Free))
            {
                return;
            }
            Progress.AutoReplaceBait = !Progress.AutoReplaceBait;
            Hud.Notify(Progress.AutoReplaceBait ? "自动换饵开启 · 耗尽后使用一份备用饵" : "手动换饵 · 按 SPACE 使用备用饵");
        }

        public void ToggleContinuousLure()
        {
            if (CanAct(FishingTutorial.Free) && (Session.Phase == FishingPhase.Fishing || Session.Phase == FishingPhase.Casting))
            {
                ContinuousLure = !ContinuousLure;
                Hud.Notify(ContinuousLure ? "持续诱鱼开启 · 移动鼠标找鱼，F 关闭" : "持续诱鱼关闭 · 按住左键诱鱼");
            }
        }

        public bool BuyUpgradeNode(string id)
        {
            if (!CanAct(FishingTutorial.Free) || (Town != null && !Town.CanUpgrade))
            {
                return false;
            }
            int previousPopulation = Session.FishPopulation;
            if (!Session.BuyNode(id, out string reason))
            {
                Hud.Notify(reason);
                return false;
            }
            Progress.Save();
            RefreshFishPopulation(false);
            if (Session.FishPopulation > previousPopulation)
            {
                Hud.Notify("鱼群扩容 " + previousPopulation + " → " + Session.FishPopulation + " 尾 · 下水看看");
            }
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
            if (!hasFocus)
            {
                IsLuring = false;
                return;
            }
            float deltaTime = Time.deltaTime;
            Tutorial.Refresh();
            if (Town != null && Town.IsVisible)
            {
                IsLuring = false;
                Town.Tick(deltaTime);
                return;
            }
            for (int i = 0; i < ActiveFishPopulation; i++)
            {
                fish[i].Swim(deltaTime);
            }
            Tutorial.PositionPracticeFish();
            HandleInput();
            IsLuring = false;
            if (Session.Phase == FishingPhase.Casting)
            {
                castElapsed += deltaTime;
                float t = Mathf.Clamp01(castElapsed / Mathf.Max(0.1f, Balance.CastDuration));
                Vector3 position = Vector3.Lerp(World.PlayerHook.RodTip, new Vector3(0f, 2.4f, 0f), t);
                position.y += Mathf.Sin(t * Mathf.PI) * 2f;
                if (World.PlayerHook.transform.position.y > FishingWorldView.Waterline && position.y <= FishingWorldView.Waterline && Vfx != null)
                {
                    Vfx.Splash(new Vector3(position.x, FishingWorldView.Waterline, 0f));
                }
                World.PlayerHook.transform.position = position;
                if (t >= 1f)
                {
                    Session.LandHook();
                    Hud.Notify("鱼钩已入水 · 亮圈标出目标鱼");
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
            World.PlayerHook.ShowTarget(active ? PlayerTarget : null, IsLuring);
            Hud.Refresh();
        }

        private void HandleInput()
        {
            if (!CanAct(FishingTutorial.Free))
            {
                return;
            }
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
                if (UpgradeScreen.IsOpen)
                {
                    return;
                }
            }
            if (keyboard.bKey.wasPressedThisFrame)
            {
                ToggleAutoBait();
            }
            if (keyboard.fKey.wasPressedThisFrame)
            {
                ToggleContinuousLure();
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
            if (deltaTime <= 0f || !hasFocus)
            {
                IsLuring = false;
                return;
            }
            IsLuring = false;
            Mouse mouse = Mouse.current;
            bool guided = Tutorial.Guide.IsActive;
            bool onUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool lure = mouse != null && Tutorial.ReadLure(pointer, mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed);
            if (mouse != null && Tutorial.Guide.AllowsPointer(FishingTutorial.Lure, pointer) && (guided || !onUi))
            {
                Vector3 destination = World.ScreenToWater(pointer);
                World.PlayerHook.transform.position = Vector3.SmoothDamp(World.PlayerHook.transform.position, destination, ref hookVelocity, Balance.HookSmoothTime, Balance.HookMoveSpeed, deltaTime);
                bool overWater = pointer.x >= 0f && pointer.x <= Screen.width && pointer.y >= 0f && pointer.y < Screen.height * 0.8f;
                IsLuring = lure && Session.Energy > 0f && overWater;
            }
            else
            {
                hookVelocity = Vector3.zero;
            }
            PlayerTarget = ResolveTarget(0, World.PlayerHook, Session.CatchRadius);
            Session.Tick(deltaTime, IsLuring && PlayerTarget != null, !guided);
            if (IsLuring)
            {
                WorkHook(0, World.PlayerHook, deltaTime, 1f);
            }
            if (guided)
            {
                return;
            }
            for (int i = 0; i < Session.HelperCount; i++)
            {
                FishingHookView helper = World.HelperHooks[i];
                float x = -9f + i * 8f + Mathf.Sin(Time.time * 0.3f + i) * 2.2f;
                float y = -1.8f + Mathf.Sin(Time.time * 0.22f + i * 2f) * 3.3f;
                helper.transform.position = new Vector3(Mathf.Clamp(x, World.SwimBounds.xMin, World.SwimBounds.xMax), y, 0f);
                WorkHook(i + 1, helper, deltaTime, 0.65f);
            }
            UpdateBaitAssist(deltaTime);
        }

        private void UpdateBaitAssist(float deltaTime)
        {
            if (Session.Phase != FishingPhase.Fishing)
            {
                return;
            }
            if (!lowBaitNotified && Session.Energy <= Session.MaximumEnergy * 0.2f)
            {
                lowBaitNotified = true;
                Hud.Notify(Session.SpareBaits > 0 ? "鱼饵余量不足 20% · SPACE 换饵 / B 自动换饵" : "最后一份鱼饵 · 耗尽后自动结算");
                Sound.PlayCast();
            }
            emptyBaitTime = Session.Energy <= 0f ? emptyBaitTime + deltaTime : 0f;
            if (Progress.AutoReplaceBait && Session.SpareBaits > 0 && emptyBaitTime >= Balance.AutoBaitDelay)
            {
                ReplaceBait();
            }
        }

        private void WorkHook(int index, FishingHookView hook, float deltaTime, float speedMultiplier)
        {
            if (Session.Phase != FishingPhase.Fishing || Session.Energy <= 0f)
            {
                return;
            }
            float radius = Session.CatchRadius * (index == 0 ? 1f : 0.8f);
            FishingFishView target = ResolveTarget(index, hook, radius);
            if (target == null)
            {
                return;
            }
            float previousProgress = target.BiteProgress;
            bool complete = target.Attract(hook.transform.position, deltaTime, Session.CatchSpeed * speedMultiplier);
            if (!complete && previousProgress < 0.25f && target.BiteProgress >= 0.25f && Vfx != null)
            {
                Vfx.Nibble(target.transform.position, index > 0);
            }
            if (complete && Session.Catch(target.SpeciesIndex, index > 0))
            {
                if (Vfx != null)
                {
                    Vfx.Catch(target.transform.position, index > 0);
                }
                Hud.CatchPopup(target.transform.position, target.Species.Value, index > 0, target.Species.DisplayName);
                target.Caught(hook.transform.position);
                hook.PlayCatchFeedback();
                targets[index] = null;
                if (index == 0)
                {
                    PlayerTarget = null;
                    Tutorial.OnPlayerCatch();
                }
                Sound.PlayCatch(target.SpeciesIndex);
            }
        }

        private FishingFishView ResolveTarget(int index, FishingHookView hook, float radius)
        {
            if (index == 0 && Tutorial.PracticeFish != null)
            {
                FishingFishView practice = Tutorial.PracticeFish;
                return practice.Available && !practice.Claimed && Vector3.Distance(practice.transform.position, hook.transform.position) <= radius ? practice : null;
            }
            FishingFishView target = targets[index];
            FishingFishView previous = target;
            if (target == null || !target.Available || target.Claimed || Vector3.Distance(target.transform.position, hook.transform.position) > radius * 1.25f)
            {
                target = FindFish(hook.transform.position, radius);
                targets[index] = target;
            }
            if (index == 0 && target != null && target != previous && Time.time >= nextContactEffect && Vfx != null)
            {
                nextContactEffect = Time.time + 0.3f;
                Vfx.Contact(target.transform.position);
            }
            return target;
        }

        private FishingFishView FindFish(Vector3 hook, float radius)
        {
            FishingFishView nearest = null;
            float bestDistance = radius * radius;
            for (int i = 0; i < ActiveFishPopulation; i++)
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
            if (Town != null)
            {
                Town.Enter(true);
            }
            Tutorial.OnReturn();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Progress != null)
            {
                Progress.Save();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            hookVelocity = Vector3.zero;
            if (!focused)
            {
                IsLuring = false;
                if (Tutorial != null)
                {
                    Tutorial.ResetHold();
                }
                if (Town != null)
                {
                    Town.StopWalking();
                }
            }
        }
    }
}
