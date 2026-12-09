using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SupportHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text summary;
        [SerializeField] private GameObject rosterPanel;
        [SerializeField] private Button recruitButton;
        private DemoGame game;

        private void Start()
        {
            game = FindAnyObjectByType<DemoGame>();
            recruitButton.onClick.AddListener(game.OfferSupportCards);
        }

        private void Update()
        {
            if (!game || !game.supportDirector)
            {
                return;
            }
            var support = game.supportDirector;
            int infantry = 0;
            int archers = 0;
            int generals = 0;
            foreach (var ally in support.Allies)
            {
                if (!ally || !ally.Alive)
                {
                    continue;
                }
                switch (ally.Kind)
                {
                    case UpgradeKind.InfantryCamp:
                        infantry++;
                        break;
                    case UpgradeKind.ArcherCamp:
                        archers++;
                        break;
                    case UpgradeKind.GeneralCamp:
                        generals++;
                        break;
                }
            }
            summary.text = $"驻营 {support.CampCount}/{support.CampCapacity}   箭塔 {support.Rank(UpgradeKind.ArrowTower)}  炮塔 {support.Rank(UpgradeKind.CannonTower)}  雷塔 {support.Rank(UpgradeKind.LightningTower)}\n我方  步兵 {infantry}  弓兵 {archers}  将军 {generals}";
            var roster = rosterPanel ? rosterPanel : summary.gameObject;
            roster.SetActive(game.Running);
            recruitButton.gameObject.SetActive(game.Running);
            recruitButton.interactable = game.AllowsInput(CitadelTutorial.FreeBattle);
        }
    }
}
