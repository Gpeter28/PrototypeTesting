using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.OrbitRogue
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class OrbitHud : MonoBehaviour
    {
        public OrbitGame Game;
        private Label status;
        private Label title;
        private Label subtitle;
        private Label compass;
        private ProgressBar health;
        private VisualElement choices;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            VisualElement header = new VisualElement();
            header.AddToClassList("header");
            header.pickingMode = PickingMode.Ignore;
            Label brand = new Label("ORBIT / ROGUE");
            brand.AddToClassList("brand");
            header.Add(brand);
            status = new Label();
            header.Add(status);
            root.Add(header);
            VisualElement message = new VisualElement();
            message.AddToClassList("message");
            message.pickingMode = PickingMode.Ignore;
            title = new Label();
            title.AddToClassList("title");
            subtitle = new Label();
            message.Add(title);
            message.Add(subtitle);
            root.Add(message);
            compass = new Label();
            compass.AddToClassList("compass");
            root.Add(compass);
            VisualElement bottom = new VisualElement();
            bottom.AddToClassList("bottom");
            bottom.pickingMode = PickingMode.Ignore;
            health = new ProgressBar();
            bottom.Add(health);
            bottom.Add(new Label("WASD  Move     LMB  Slash     SPACE  Dash\nHold RMB  Orbit     Wheel  Zoom     C  Reset camera     R  Restart"));
            root.Add(bottom);
            choices = new VisualElement();
            choices.AddToClassList("choices");
            string[] names =
            {
                "1  /  SHARPEN\n+12 slash damage",
                "2  /  SWIFTNESS\n+1.3 movement speed",
                "3  /  VITALITY\n+30 maximum health"
            };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Button button = new Button(() => Game.Choose(index));
                button.text = names[i];
                choices.Add(button);
            }
            root.Add(choices);
            ShowChoices(false);
        }

        private void Update()
        {
            if (Game == null || Game.Player == null)
            {
                return;
            }
            health.highValue = Game.Player.MaxHealth;
            health.value = Game.Player.Health;
            health.title = "VITALITY  " + Game.Player.Health + " / " + Game.Player.MaxHealth;
            status.text = "WAVE  " + Game.Wave + " / 3     GUARDIANS  " + Game.Enemies.Count + "     SLASH  " + Game.Player.Damage;
            compass.text = "ORBIT  " + Mathf.Repeat(Game.CameraRig.Yaw, 360f).ToString("000") + "°\n" + (Game.Player.DashRemaining <= 0f ? "DASH READY" : "DASH  " + Game.Player.DashRemaining.ToString("0.0") + "s");
        }

        public void Message(string heading, string description)
        {
            title.text = heading;
            subtitle.text = description;
        }

        public void ShowChoices(bool visible)
        {
            choices.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
