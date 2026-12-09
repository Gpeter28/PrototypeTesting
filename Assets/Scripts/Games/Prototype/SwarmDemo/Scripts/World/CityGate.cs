using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CityGate : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D clickArea;
        [SerializeField] private SpriteRenderer highlight;
        private DemoGame game;
        private Color normalColor;

        private void Start()
        {
            game = FindAnyObjectByType<DemoGame>();
            normalColor = highlight.color;
        }

        private void Update()
        {
            bool hovered = false;
            var mouse = Mouse.current;
            if (game && game.Running && mouse != null
                && (!game.hud.Guide || game.hud.Guide.AllowsPointer(CitadelTutorial.FreeBattle, mouse.position.ReadValue()))
                && (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject(mouse.deviceId)))
            {
                var point = game.arenaCamera.ScreenToWorldPoint(mouse.position.ReadValue());
                hovered = clickArea.OverlapPoint(point);
                if (hovered && mouse.leftButton.wasPressedThisFrame)
                {
                    game.EnterTown();
                }
            }
            highlight.color = Color.Lerp(highlight.color, hovered ? new Color(1, .86f, .43f) : normalColor,
                1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
        }
    }
}
