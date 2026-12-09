using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingTownHud : MonoBehaviour
    {
        public TMP_Text Wallet;
        public TMP_Text Progress;
        public TMP_Text Prompt;
        public TMP_Text WorkshopLabel;
        public TMP_Text DockLabel;
        public TMP_Text ReceiptText;
        public TMP_Text SoundLabel;
        public Button WorkshopButton;
        public Button DockButton;
        public Button InteractButton;
        public Button SoundButton;
        public CanvasGroup Receipt;
        public Color NearbyColor;
        public Color DistantColor;
        private FishingTown town;
        private FishingGame game;
        private float receiptUntil;
        private Color actionColor;

        public void Initialize(FishingTown owner, FishingGame fishing)
        {
            town = owner;
            game = fishing;
            actionColor = InteractButton.image.color;
            WorkshopButton.onClick.AddListener(town.VisitWorkshop);
            DockButton.onClick.AddListener(town.VisitDock);
            InteractButton.onClick.AddListener(town.Interact);
            SoundButton.onClick.AddListener(game.ToggleSound);
            Receipt.alpha = 0f;
            Receipt.blocksRaycasts = false;
        }

        public void ShowReceipt()
        {
            receiptUntil = Time.unscaledTime + 7f;
            ReceiptText.text = "渔获已售出   + " + game.Session.HaulValue.ToString("N0") + " 金币\n" + game.Session.FishCount + " 尾 · " + game.Session.Elapsed.ToString("0") + " 秒 · " + game.Session.GoldPerMinute.ToString("0") + " 金币/分钟";
        }

        public void Refresh(bool walkingToDock = false)
        {
            if (game == null || !town.IsVisible)
            {
                return;
            }
            Wallet.text = game.Progress.Coins.ToString("N0") + "  金币";
            Progress.text = "鱼群 " + game.Session.FishPopulation + " 尾  ·  钓手 " + game.Session.HelperCount + " 人  ·  第 " + game.Progress.UpgradeState.StoryChapter + " 章";
            SoundLabel.text = game.Sound.Muted ? "声音 关 [M]" : "声音 开 [M]";
            WorkshopLabel.text = town.AtWorkshop ? "装备工坊   [E]" : "装备工坊   →";
            DockLabel.text = town.AtDock ? "出海钓鱼   [E]" : "出海码头   →";
            WorkshopButton.image.color = town.AtWorkshop ? NearbyColor : DistantColor;
            DockButton.image.color = town.AtDock ? NearbyColor : DistantColor;
            Prompt.text = town.AtWorkshop ? "[E] 进入工坊 · 升级科技树" : town.AtDock ? "[E] 抛竿出发 · 开始下一轮" : "沿着步道逛逛，去工坊升级或到码头钓鱼";
            bool canInteract = town.AtWorkshop || town.AtDock;
            if (game.Tutorial != null && game.Tutorial.Guide.IsActive)
            {
                WorkshopLabel.text = "装备工坊";
                DockLabel.text = "出海码头   →";
                Prompt.text = walkingToDock ? "正在前往码头…" : "点击高亮的码头标签出海";
                canInteract = false;
            }
            InteractButton.image.color = canInteract ? actionColor : DistantColor;
            Prompt.color = canInteract ? DistantColor : WorkshopLabel.color;
            Receipt.alpha = Mathf.Clamp01(receiptUntil - Time.unscaledTime);
            PlaceMarker(WorkshopButton.GetComponent<RectTransform>(), town.WorkshopX, -0.45f);
            PlaceMarker(DockButton.GetComponent<RectTransform>(), town.DockX, -1.45f);
        }

        private void PlaceMarker(RectTransform marker, float x, float y)
        {
            Vector3 world = town.Scenery.transform.TransformPoint(new Vector3(x, y, 0f));
            Vector3 viewport = town.TownCamera.WorldToViewportPoint(world);
            marker.anchorMin = new Vector2(viewport.x, viewport.y);
            marker.anchorMax = marker.anchorMin;
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = Vector2.zero;
        }
    }
}
