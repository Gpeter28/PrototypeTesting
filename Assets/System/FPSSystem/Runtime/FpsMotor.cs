using UnityEngine;

namespace Peter28.System.FPSSystem
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FpsMotor : MonoBehaviour
    {
        [Header("Movement / metres per second")]
        public float WalkSpeed = 6.2f;
        public float SprintSpeed = 10.5f;
        public float CrouchSpeed = 3.2f;
        public float GroundAcceleration = 48f;
        public float AirAcceleration = 24f;
        public float AirWishSpeed = 9.5f;
        public float MaxAirSpeed = 15f;
        public float JumpHeight = 1.6f;
        public float Gravity = 26f;
        [Header("Slide")]
        public float SlideBoost = 2.2f;
        public float SlideFriction = 5.5f;
        public float SlideDuration = 0.95f;
        public float SlideSteering = 95f;
        public float SlideCooldown = 0.35f;
        [Header("Forgiving input")]
        public float JumpBufferSeconds = 0.15f;
        public float SlideBufferSeconds = 0.2f;
        public float CoyoteSeconds = 0.12f;
        [Header("View")]
        public Camera View;
        public float MouseSensitivity = 0.085f;
        public float StandingHeight = 1.85f;
        public float CrouchingHeight = 1.05f;
        public bool InputEnabled;
        public bool ReadHardwareInput = true;

        private CharacterController controller;
        private readonly FpsInputBuffer jumpBuffer = new FpsInputBuffer();
        private readonly FpsInputBuffer slideBuffer = new FpsInputBuffer();
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float clock;
        private float lastGrounded = float.NegativeInfinity;
        private float slideEnds;
        private float nextSlide;
        private float pitch;
        private float recoil;
        private float cameraHeight = 1.65f;
        private bool jumpLocked;
        private readonly Collider[] ceilingHits = new Collider[12];

        public Vector3 Velocity
        {
            get; private set;
        }
        public bool Grounded
        {
            get; private set;
        }
        public bool Sliding
        {
            get; private set;
        }
        public bool Crouching
        {
            get; private set;
        }
        public bool Sprinting
        {
            get; private set;
        }
        public bool Aiming
        {
            get; private set;
        }
        public int JumpCount
        {
            get; private set;
        }
        public int SlideCount
        {
            get; private set;
        }
        public FpsInputFrame CurrentInput
        {
            get; private set;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.height = StandingHeight;
            controller.center = Vector3.up * (StandingHeight * 0.5f);
        }

        private void Update()
        {
            if (!InputEnabled || !ReadHardwareInput || Time.timeScale == 0f)
            {
                return;
            }
            Simulate(FpsInput.Read(), Time.deltaTime);
        }

        public void Simulate(FpsInputFrame frame, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            clock += deltaTime;
            CurrentInput = frame;
            Aiming = frame.Aim;
            transform.Rotate(0f, frame.Look.x * MouseSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - frame.Look.y * MouseSensitivity, -85f, 85f);
            recoil = Mathf.MoveTowards(recoil, 0f, deltaTime * 14f);
            if (frame.JumpPressed)
            {
                jumpBuffer.Push(clock, JumpBufferSeconds);
            }
            if (frame.SlidePressed)
            {
                slideBuffer.Push(clock, SlideBufferSeconds);
            }

            RaycastHit groundHit;
            bool groundProbe = Physics.SphereCast(transform.position + Vector3.up * 0.3f,
                controller.radius * 0.85f, Vector3.down, out groundHit, 0.16f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Grounded = verticalVelocity <= 0f && (controller.isGrounded || groundProbe);
            if (Grounded)
            {
                lastGrounded = clock;
                jumpLocked = false;
                verticalVelocity = -3f;
            }

            Vector3 wish = transform.right * frame.Move.x + transform.forward * frame.Move.y;
            Sprinting = frame.Sprint && frame.Move.y > 0.1f && !frame.Aim && !frame.Crouch && Grounded;
            if (!Sliding && Grounded && clock >= nextSlide && planarVelocity.magnitude >= 6.5f && slideBuffer.Consume(clock))
            {
                Sliding = true;
                slideEnds = clock + SlideDuration;
                planarVelocity += planarVelocity.normalized * SlideBoost;
                SlideCount++;
            }
            if (Sliding && (clock >= slideEnds || planarVelocity.magnitude < 3f || !Grounded))
            {
                StopSlide();
            }
            Crouching = Sliding || frame.Crouch || !CanStand();
            float desiredHeight = Crouching ? CrouchingHeight : StandingHeight;
            controller.height = desiredHeight;
            controller.center = Vector3.up * (desiredHeight * 0.5f);

            if (Sliding)
            {
                if (wish.sqrMagnitude > 0.01f)
                {
                    planarVelocity = Vector3.RotateTowards(planarVelocity, wish.normalized * planarVelocity.magnitude,
                        SlideSteering * Mathf.Deg2Rad * deltaTime, 0f);
                }
                planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, SlideFriction * deltaTime);
                if (groundProbe)
                {
                    Vector3 slope = Vector3.ProjectOnPlane(Vector3.down * Gravity, groundHit.normal);
                    planarVelocity += new Vector3(slope.x, 0f, slope.z) * deltaTime;
                }
            }
            else if (Grounded)
            {
                float speed = Crouching ? CrouchSpeed : (Sprinting ? SprintSpeed : WalkSpeed);
                if (frame.Aim)
                {
                    speed *= 0.65f;
                }
                planarVelocity = Vector3.MoveTowards(planarVelocity, wish * speed, GroundAcceleration * deltaTime);
            }
            else if (wish.sqrMagnitude > 0.01f)
            {
                Vector3 direction = wish.normalized;
                float addSpeed = AirWishSpeed - Vector3.Dot(planarVelocity, direction);
                if (addSpeed > 0f)
                {
                    planarVelocity += direction * Mathf.Min(addSpeed, AirAcceleration * deltaTime);
                }
                planarVelocity = Vector3.ClampMagnitude(planarVelocity, MaxAirSpeed);
            }

            if (!jumpLocked && clock - lastGrounded <= CoyoteSeconds && CanStand() && jumpBuffer.Consume(clock))
            {
                verticalVelocity = Mathf.Sqrt(2f * Gravity * JumpHeight);
                Grounded = false;
                jumpLocked = true;
                lastGrounded = float.NegativeInfinity;
                JumpCount++;
                if (Sliding)
                {
                    StopSlide();
                }
            }
            verticalVelocity = Mathf.Max(verticalVelocity - Gravity * deltaTime, -45f);
            Vector3 motion = planarVelocity + Vector3.up * verticalVelocity;
            Vector3 previousPosition = transform.position;
            CollisionFlags flags = controller.Move(motion * deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }
            Velocity = (transform.position - previousPosition) / deltaTime;
            UpdateView(frame, deltaTime);
        }

        private bool CanStand()
        {
            int count = Physics.OverlapCapsuleNonAlloc(transform.position + Vector3.up * 0.9f,
                transform.position + Vector3.up * (StandingHeight - controller.radius),
                controller.radius * 0.96f, ceilingHits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!ceilingHits[i].transform.IsChildOf(transform))
                {
                    return false;
                }
            }
            return count < ceilingHits.Length;
        }

        private void StopSlide()
        {
            Sliding = false;
            nextSlide = clock + SlideCooldown;
        }

        private void UpdateView(FpsInputFrame frame, float deltaTime)
        {
            if (View == null)
            {
                return;
            }
            float blend = 1f - Mathf.Exp(-14f * deltaTime);
            cameraHeight = Mathf.Lerp(cameraHeight, Crouching ? 0.87f : 1.65f, blend);
            float bob = Grounded && !Sliding ? Mathf.Sin(clock * (Sprinting ? 17f : 12f)) * Mathf.Min(planarVelocity.magnitude, 10f) * 0.0025f : 0f;
            View.transform.localPosition = new Vector3(0f, cameraHeight + bob, 0f);
            float roll = Sliding ? -frame.Move.x * 5f : -frame.Move.x * 1.5f;
            View.transform.localRotation = Quaternion.Euler(pitch - recoil, 0f, roll);
            float fov = frame.Aim ? 60f : (Sliding ? 94f : (Sprinting ? 92f : 82f));
            View.fieldOfView = Mathf.Lerp(View.fieldOfView, fov, blend);
        }

        public void AddRecoil(float amount)
        {
            recoil = Mathf.Min(recoil + amount, 8f);
        }

        public void ResetAt(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.height = StandingHeight;
            controller.center = Vector3.up * StandingHeight * 0.5f;
            controller.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            Velocity = Vector3.zero;
            Sliding = false;
            Grounded = false;
            Crouching = false;
            Sprinting = false;
            Aiming = false;
            jumpLocked = false;
            clock = 0f;
            nextSlide = 0f;
            lastGrounded = float.NegativeInfinity;
            pitch = 0f;
            recoil = 0f;
            cameraHeight = 1.65f;
            if (View != null)
            {
                View.transform.localPosition = Vector3.up * cameraHeight;
                View.transform.localRotation = Quaternion.identity;
                View.fieldOfView = 82f;
            }
            CurrentInput = new FpsInputFrame();
            jumpBuffer.Clear();
            slideBuffer.Clear();
        }
    }
}
