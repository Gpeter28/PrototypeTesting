using UnityEngine;

namespace Peter28.System.CameraSystem
{
    public interface ICameraDirector
    {
        CameraState Capture();
        void Restore(CameraState state);
        CameraTransition MoveTo(Vector3 position, Quaternion rotation, float duration);
        CameraTransition ChangeParameters(CameraParameters parameters, float duration);
        void StopTransitions();
    }
}
