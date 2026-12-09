using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class TownVisitController : MonoBehaviour
    {
        [SerializeField] private Transform battleView;
        [SerializeField] private Transform townView;
        [SerializeField] private SpriteRenderer gateMap;
        [SerializeField] private SpriteRenderer townMap;
        [SerializeField, Min(.1f)] private float travelDuration = .85f;
        private DemoGame game;
        private Vector3 origin;
        private Vector3 destination;
        private float travelTime;
        private bool moving;

        public void Initialize(DemoGame owner)
        {
            game = owner;
            destination = battleView.position;
            game.arenaCamera.transform.position = destination;
            CitadelCityView.Attach(gateMap, game, false);
            CitadelCityView.Attach(townMap, game, true);
        }

        public void MoveToTown()
        {
            BeginTravel(townView.position);
        }

        public void MoveToBattle()
        {
            BeginTravel(battleView.position);
        }

        private void BeginTravel(Vector3 target)
        {
            origin = game.arenaCamera.transform.position;
            destination = target;
            travelTime = 0;
            moving = true;
        }

        private void LateUpdate()
        {
            if (!game)
            {
                return;
            }
            // 与 HUD 的 1280×720 布局使用同一有效画面，宽屏和窄屏均不裁掉战场。
            float screenAspect = (float)Screen.width / Screen.height;
            float targetAspect = 16f / 9;
            if (screenAspect > targetAspect)
            {
                float width = targetAspect / screenAspect;
                game.arenaCamera.rect = new Rect((1 - width) / 2, 0, width, 1);
            }
            else
            {
                float height = screenAspect / targetAspect;
                game.arenaCamera.rect = new Rect(0, (1 - height) / 2, 1, height);
            }
            game.arenaCamera.orthographicSize = 10;
            if (!moving)
            {
                game.arenaCamera.transform.position = destination;
                return;
            }
            travelTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(travelTime / travelDuration);
            float eased = progress * progress * (3 - 2 * progress);
            game.arenaCamera.transform.position = Vector3.Lerp(origin, destination, eased);
            if (progress >= 1)
            {
                moving = false;
                game.CompleteTownTravel();
            }
        }
    }
}
