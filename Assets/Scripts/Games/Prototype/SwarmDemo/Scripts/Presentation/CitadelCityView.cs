using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelCityView : MonoBehaviour
    {
        private DemoGame game;
        private CitadelMapMotion cloth;
        private CitadelHearthEffects hearth;
        private bool interior;
        private float elapsed;

        public static void Attach(SpriteRenderer map, DemoGame owner, bool interior)
        {
            if (!map || !map.sprite || map.TryGetComponent<CitadelCityView>(out _))
            {
                return;
            }

            var view = map.gameObject.AddComponent<CitadelCityView>();
            view.game = owner;
            view.interior = interior;
            view.cloth = new CitadelMapMotion(map, interior);
            view.hearth = map.gameObject.AddComponent<CitadelHearthEffects>();
            view.hearth.Initialize(map, interior);
            view.Draw();
        }

        private void Update()
        {
            if (!game)
            {
                return;
            }

            float delta;
            switch (game.Phase)
            {
                case RunPhase.Playing when !interior:
                    delta = Time.deltaTime;
                    break;
                case RunPhase.Town when interior:
                case RunPhase.EnteringTown:
                case RunPhase.LeavingTown:
                    delta = Time.unscaledDeltaTime;
                    break;
                default:
                    return;
            }

            elapsed += delta;
            Draw();
        }

        private void Draw()
        {
            cloth.SetTime(elapsed);
            hearth.SetTime(elapsed);
        }

        private void OnDestroy()
        {
            cloth?.Dispose();
        }
    }
}
