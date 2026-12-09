using Peter28.System.UILayoutSystem;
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

        public void Initialize(DemoGame owner, UILayoutManager layouts)
        {
            game = owner;
            layouts.Register(nameof(RunPhase.Town), townPanel, UILayoutMode.StackCover);
            returnButton.onClick.AddListener(game.ReturnToBattle);
        }

        private void Update()
        {
            if (!game)
            {
                return;
            }
            gateHint.SetActive(game.Running && game.AllowsInput(CitadelTutorial.FreeBattle));
        }
    }
}
