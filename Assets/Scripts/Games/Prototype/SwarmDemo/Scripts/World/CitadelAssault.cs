using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelAssault
    {
        public const int WaveCount = 4;
        private const float AssaultFraction = .82f;

        private static readonly string[] Titles =
        {
            "前哨试探", "疾兵突袭", "重甲推进", "决战合围"
        };

        private static readonly string[] Tactics =
        {
            "跟随步兵，拾取青色经验",
            "侧移避开金色冲锋线",
            "撤出橙圈，躲开重甲震击",
            "借助箭塔，先清两翼疾兵"
        };

        private static readonly string[] RallyHints =
        {
            "经验回收中 · 下波注意疾兵冲锋",
            "经验回收中 · 下波注意重甲震击",
            "经验回收中 · 准备迎击合围"
        };

        private readonly DemoGame game;
        private float spawnTimer;
        private int formation;

        public int Wave { get; private set; } = 1;
        public bool Regrouping { get; private set; }
        public float SecondsRemaining { get; private set; }

        public string Title
        {
            get
            {
                return Titles[Wave - 1];
            }
        }

        public string Hint
        {
            get
            {
                return Regrouping ? RallyHints[Wave - 1] : Tactics[Wave - 1];
            }
        }

        public CitadelAssault(DemoGame owner)
        {
            game = owner;
            SecondsRemaining = owner.runDuration / WaveCount * AssaultFraction;
        }

        public void Begin()
        {
            Tick(0);
        }

        public void Tick(float deltaTime)
        {
            float length = Mathf.Max(.01f, game.runDuration / WaveCount);
            int nextWave = Mathf.Clamp(Mathf.FloorToInt(game.Elapsed / length) + 1, 1, WaveCount);
            float age = game.Elapsed - (nextWave - 1) * length;
            float activeLength = nextWave == WaveCount ? length : length * AssaultFraction;
            bool regroup = nextWave < WaveCount && age >= activeLength;
            SecondsRemaining = Mathf.Max(0, (regroup ? length : activeLength) - age);
            if (Wave != nextWave)
            {
                Wave = nextWave;
                formation = 0;
                spawnTimer = 0;
                game.Sound(360, .24f, .12f);
            }

            if (regroup && !Regrouping)
            {
                game.RallyExperience();
                game.Sound(840, .2f, .08f);
            }
            Regrouping = regroup;
            if (Regrouping)
            {
                return;
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0)
            {
                SpawnFormation();
                formation++;
                spawnTimer = 3.2f - Wave * .25f;
            }
        }

        private void SpawnFormation()
        {
            Rect bounds = game.battlefield.playerBounds;
            int flankInterval = Wave == WaveCount ? 2 : 3;
            if (Wave >= 2 && formation % flankInterval == 1)
            {
                SpawnFlank(bounds, formation / flankInterval);
                return;
            }
            const float spacing = 1.15f;
            int count = Wave + 1;
            float halfWidth = (count - 1) * spacing * .5f;
            float center = Random.Range(bounds.yMin + halfWidth, bounds.yMax - halfWidth);

            for (int i = 0; i < count && game.Enemies.Count < 130; i++)
            {
                float offset = center + i * spacing - halfWidth;
                Vector2 position = new Vector2(bounds.xMax + 1.7f, offset);
                game.SpawnEnemy(position, FormationKind(i));
            }
        }

        private void SpawnFlank(Rect bounds, int party)
        {
            const float spacing = 1.65f;
            float halfWidth = (Wave - 1) * spacing * .5f;
            float center = Mathf.Clamp(game.Player.Position.x, bounds.xMin + halfWidth + .6f, bounds.xMax - halfWidth);
            for (int i = 0; i < Wave && game.Enemies.Count < 130; i++)
            {
                bool north = party % 2 == 0;
                if (Wave == WaveCount && i % 2 == 1)
                {
                    north = !north;
                }
                float x = center + i * spacing - halfWidth;
                float y = north ? bounds.yMax + 2.7f : bounds.yMin - 2.7f;
                var raider = game.SpawnEnemy(new Vector2(x, y), 1);
                raider.AssignFlank(Wave);
            }
        }

        private int FormationKind(int slot)
        {
            if (Wave >= 3 && slot == 0 && (Wave == WaveCount || formation % 2 == 0))
            {
                return 2;
            }
            if (Wave >= 2 && (slot + formation) % 3 == 0)
            {
                return 1;
            }
            return 0;
        }
    }
}
