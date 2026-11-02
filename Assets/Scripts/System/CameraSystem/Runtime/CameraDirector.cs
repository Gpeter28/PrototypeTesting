using UnityEngine;

namespace Peter28.System.CameraSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraDirector : MonoBehaviour, ICameraDirector
    {
        private Camera targetCamera;
        private CameraTransition movement;
        private CameraTransition parameters;

        public Camera TargetCamera
        {
            get
            {
                if (targetCamera == null)
                {
                    targetCamera = GetComponent<Camera>();
                }
                return targetCamera;
            }
        }

        private void Update()
        {
            movement?.Tick(Time.unscaledDeltaTime);
            parameters?.Tick(Time.unscaledDeltaTime);
        }

        public CameraState Capture()
        {
            return new CameraState
            {
                Position = transform.position,
                Rotation = transform.rotation,
                Parameters = CameraParameters.Capture(TargetCamera)
            };
        }

        public void Restore(CameraState state)
        {
            StopTransitions();
            transform.SetPositionAndRotation(state.Position, state.Rotation);
            state.Parameters.Apply(TargetCamera);
        }

        public CameraTransition MoveTo(Vector3 position, Quaternion rotation, float duration)
        {
            movement?.Cancel();
            Vector3 startPosition = transform.position;
            Quaternion startRotation = transform.rotation;
            movement = new CameraTransition(duration, t =>
            {
                transform.SetPositionAndRotation(Vector3.Lerp(startPosition, position, t), Quaternion.Slerp(startRotation, rotation, t));
            });
            return movement;
        }

        public CameraTransition ChangeParameters(CameraParameters value, float duration)
        {
            parameters?.Cancel();
            CameraParameters start = CameraParameters.Capture(TargetCamera);
            parameters = new CameraTransition(duration, t =>
            {
                CameraParameters.Lerp(start, value, t).Apply(TargetCamera);
            });
            return parameters;
        }

        public void StopTransitions()
        {
            movement?.Cancel();
            parameters?.Cancel();
            movement = null;
            parameters = null;
        }

        private void OnDisable()
        {
            StopTransitions();
        }
    }
}
