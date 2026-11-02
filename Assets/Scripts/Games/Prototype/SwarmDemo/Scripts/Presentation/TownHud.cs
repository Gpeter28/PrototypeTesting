using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class TownHud : MonoBehaviour
    {
        [SerializeField] private GameObject gateHint;
        [SerializeField] private GameObject townPanel;
        [SerializeField] private Button returnButton;
        private DemoGame game;

        private void Start()
        {
            game = FindAnyObjectByType<DemoGame>();
            returnButton.onClick.AddListener(game.ReturnToBattle);
        }

        private void Update()
        {
            if (!game)
            {
                return;
            }
            gateHint.SetActive(game.Running);
            townPanel.SetActive(game.Phase == RunPhase.Town);
        }
    }
}
