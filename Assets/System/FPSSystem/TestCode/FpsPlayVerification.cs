using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Peter28.System.FPSSystem
{
    public sealed class FpsPlayVerification : MonoBehaviour
    {
        private readonly List<string> checks = new List<string>();
        public string ReportPath = "Logs/FPSVerification.txt";
        public bool QuitWhenFinished;
        public string Result { get; private set; } = "RUNNING";

        private IEnumerator Start()
        {
            yield return null;
            FpsSession session = FindAnyObjectByType<FpsSession>();
            FpsMotor motor = session.Player;
            FpsWeapon weapon = session.Weapon;
            session.Restart();
            motor.ReadHardwareInput = false;
            float originalHealth = session.PlayerHealth.MaxHealth;
            session.PlayerHealth.MaxHealth = 100000f;
            session.PlayerHealth.ResetHealth();
            yield return null;
            FpsInputBuffer buffer = new FpsInputBuffer();
            buffer.Push(1f, 0.15f);
            Check(buffer.Consume(1.1f) && !buffer.Consume(1.11f), "Input buffer consumes exactly once");
            buffer.Push(2f, 0.15f);
            Check(!buffer.Consume(2.16f), "Expired input is discarded");

            Vector3 clear = new Vector3(24f, 0.06f, -19f);
            motor.ResetAt(clear, Quaternion.identity);
            Physics.SyncTransforms();
            Step(motor, new FpsInputFrame(), 10);
            Check(motor.Grounded, "Character settles onto ground");
            FpsInputFrame sprint = new FpsInputFrame();
            sprint.Move = Vector2.up;
            sprint.Sprint = true;
            Step(motor, sprint, 25);
            Check(motor.Velocity.z > 9f, "Sprint accelerates above walk speed");
            sprint.SlidePressed = true;
            sprint.Crouch = true;
            motor.Simulate(sprint, 1f / 60f);
            Check(motor.Sliding && motor.GetComponent<CharacterController>().height < 1.1f, "Sprint to slide lowers capsule");
            float slideSpeed = new Vector2(motor.Velocity.x, motor.Velocity.z).magnitude;
            sprint.SlidePressed = false;
            sprint.Crouch = false;
            sprint.JumpPressed = true;
            motor.Simulate(sprint, 1f / 60f);
            Check(!motor.Sliding && !motor.Grounded && motor.Velocity.y > 5f && motor.Velocity.z > slideSpeed - 1f, "Slide jump preserves momentum");
            FpsInputFrame air = new FpsInputFrame();
            air.Move = Vector2.right;
            Step(motor, air, 12);
            Check(motor.Velocity.x > 3f && !motor.Grounded, "Air strafe redirects movement");

            motor.ResetAt(new Vector3(24f, 0.8f, -18f), Quaternion.identity);
            Physics.SyncTransforms();
            int jumpsBefore = motor.JumpCount;
            FpsInputFrame idle = new FpsInputFrame();
            bool queuedJump = false;
            for (int i = 0; i < 90; i++)
            {
                FpsInputFrame tick = idle;
                if (!queuedJump && motor.transform.position.y < 0.13f)
                {
                    tick.JumpPressed = true;
                    queuedJump = true;
                }
                motor.Simulate(tick, 1f / 120f);
            }
            Check(queuedJump && motor.JumpCount == jumpsBefore + 1, "Jump buffered before landing fires once");

            motor.ResetAt(new Vector3(24f, 1.6f, -18f), Quaternion.identity);
            Physics.SyncTransforms();
            int slidesBefore = motor.SlideCount;
            bool queuedSlide = false;
            for (int i = 0; i < 90; i++)
            {
                FpsInputFrame tick = new FpsInputFrame();
                tick.Move = Vector2.up;
                tick.Sprint = true;
                if (!queuedSlide && motor.transform.position.y < 0.15f)
                {
                    tick.SlidePressed = true;
                    queuedSlide = true;
                }
                motor.Simulate(tick, 1f / 120f);
            }
            Check(queuedSlide && motor.SlideCount == slidesBefore + 1, "Slide buffered before landing fires once");

            GameObject ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledge.name = "Verification ledge";
            ledge.transform.position = new Vector3(24f, 0.5f, -19f);
            ledge.transform.localScale = new Vector3(2f, 1f, 1.5f);
            motor.ResetAt(new Vector3(24f, 1.06f, -19f), Quaternion.identity);
            Physics.SyncTransforms();
            Step(motor, idle, 10);
            FpsInputFrame walkOff = new FpsInputFrame();
            walkOff.Move = Vector2.up;
            for (int i = 0; i < 60; i++)
            {
                motor.Simulate(walkOff, 1f / 120f);
                if (!motor.Grounded)
                {
                    break;
                }
            }
            Step(motor, idle, 2);
            jumpsBefore = motor.JumpCount;
            walkOff.JumpPressed = true;
            motor.Simulate(walkOff, 1f / 60f);
            Check(motor.JumpCount == jumpsBefore + 1 && motor.Velocity.y > 5f, "Coyote jump works just after leaving a ledge");
            Destroy(ledge);
            yield return null;

            GameObject ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Verification ceiling";
            ceiling.transform.position = new Vector3(24f, 1.45f, -18f);
            ceiling.transform.localScale = new Vector3(3f, 0.5f, 3f);
            motor.ResetAt(new Vector3(24f, 0.06f, -18f), Quaternion.identity);
            Physics.SyncTransforms();
            FpsInputFrame crouch = new FpsInputFrame();
            crouch.Crouch = true;
            Step(motor, crouch, 5);
            Step(motor, idle, 5);
            Check(motor.Crouching && motor.GetComponent<CharacterController>().height < 1.1f, "Low ceiling prevents standing");
            Destroy(ceiling);
            yield return null;
            Step(motor, idle, 5);
            Check(!motor.Crouching, "Standing resumes when ceiling clears");

            motor.ResetAt(new Vector3(0f, 0.06f, -12f), Quaternion.identity);
            Physics.SyncTransforms();
            Step(motor, idle, 5);
            FpsEnemy target = Instantiate(session.EnemyPrefab, new Vector3(0f, 0.06f, -5f), Quaternion.identity);
            target.name = "Verification target";
            target.Target = motor;
            target.GetComponent<NavMeshAgent>().speed = 0f;
            Physics.SyncTransforms();
            weapon.ResetWeapon();
            motor.View.transform.rotation = Quaternion.LookRotation(target.transform.position + Vector3.up * 1.2f - motor.View.transform.position);
            Check(weapon.TryFire() && weapon.Ammo == weapon.MagazineSize - 1 && target.Health.Health < target.Health.MaxHealth, "Hitscan damages enemy and consumes ammo");
            Check(!weapon.TryFire(), "Fire cadence rejects a same-frame second shot");
            Check(weapon.BeginReload(), "Partial magazine starts reload");
            yield return new WaitForSeconds(weapon.ReloadDuration + 0.1f);
            Check(!weapon.Reloading && weapon.Ammo == weapon.MagazineSize, "Reload completes after duration");
            yield return new WaitForSeconds(2.4f);
            Check(target.ShotsFired > 0, "Enemy acquires visible player and fires");
            Check(session.PlayerHealth.Health < session.PlayerHealth.MaxHealth, "Enemy projectile damages player");
            Destroy(target.gameObject);

            NavMeshPath path = new NavMeshPath();
            bool route = NavMesh.CalculatePath(new Vector3(-22f, 0f, 15f), new Vector3(0f, 0f, -18f), NavMesh.AllAreas, path);
            Check(route && path.status == NavMeshPathStatus.PathComplete && path.corners.Length > 2, "NavMesh finds complete route around cover");
            session.SetPaused(true);
            Check(Time.timeScale == 0f && !motor.InputEnabled, "Pause freezes simulation and releases control");
            session.SetPaused(false);
            Check(Time.timeScale == 1f && motor.InputEnabled, "Resume restores simulation");
            for (int wave = 1; wave <= session.TotalWaves; wave++)
            {
                foreach (FpsEnemy enemy in FindObjectsByType<FpsEnemy>())
                {
                    enemy.Health.Damage(10000f);
                }
                if (wave < session.TotalWaves)
                {
                    yield return new WaitForSeconds(3.2f);
                    Check(session.Wave == wave + 1, "Wave " + (wave + 1) + " spawns after clear");
                }
            }
            Check(session.Finished && session.Victory && session.Kills == 21, "Three-wave victory counts 21 eliminations");
            session.PlayerHealth.Damage(200000f);
            Check(session.Finished && session.Victory, "Late damage cannot change an already-won round");
            session.PlayerHealth.MaxHealth = originalHealth;
            session.Restart();
            yield return null;
            Check(!session.Finished && session.Wave == 1 && session.Kills == 0 && session.EnemiesRemaining == 5 && weapon.Ammo == 30, "Restart resets combat session");
            session.PlayerHealth.Damage(1000f);
            Check(session.Finished && !session.Victory && !motor.InputEnabled, "Player death ends round");
            session.Restart();
            session.SetPaused(true);
            motor.ReadHardwareInput = true;
            int failures = checks.FindAll(IsFailure).Count;
            Result = failures == 0 ? "PASS" : "FAIL: " + failures;
            string report = Result + "\n" + string.Join("\n", checks);
            global::System.IO.Directory.CreateDirectory("Logs");
            global::System.IO.File.WriteAllText(ReportPath, report);
            Debug.Log(report);
            if (QuitWhenFinished)
            {
                Application.Quit(failures == 0 ? 0 : 1);
            }
        }

        private bool IsFailure(string check)
        {
            return check.StartsWith("FAIL");
        }

        private void Check(bool condition, string label)
        {
            checks.Add((condition ? "PASS: " : "FAIL: ") + label);
        }

        private void Step(FpsMotor motor, FpsInputFrame input, int count)
        {
            for (int i = 0; i < count; i++)
            {
                motor.Simulate(input, 1f / 60f);
            }
        }
    }
}
