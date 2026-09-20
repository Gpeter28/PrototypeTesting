using global::System;
using UnityEngine;

namespace Peter28.System.CameraSystem
{
    public static class VerifyCameraSystem
    {
        public static string Run()
        {
            GameObject test = new GameObject("Camera verification", typeof(CameraDirector));
            try
            {
                CameraDirector director = test.GetComponent<CameraDirector>();
                CameraState original = director.Capture();
                CameraTransition move = director.MoveTo(new Vector3(4f, 2f, 1f), Quaternion.Euler(10f, 50f, 15f), 2f);
                move.Tick(1f);
                Require(Vector3.Distance(test.transform.position, new Vector3(2f, 1f, 0.5f)) < 0.001f, "Halfway movement");
                CameraParameters target = original.Parameters;
                target.FieldOfView = 35f;
                target.NearClip = 0.1f;
                target.FarClip = 400f;
                target.OrthographicSize = 8f;
                target.Orthographic = true;
                target.LensShift = new Vector2(0.1f, 0.2f);
                CameraTransition lens = director.ChangeParameters(target, 2f);
                lens.Tick(1f);
                Require(Mathf.Abs(director.TargetCamera.fieldOfView - (original.Parameters.FieldOfView + 35f) * 0.5f) < 0.01f, "Parameter interpolation");
                Require(!move.IsCancelled, "Movement and parameters are independent");
                CameraTransition replacement = director.MoveTo(Vector3.one, Quaternion.identity, 0f);
                Require(move.IsCancelled && replacement.IsComplete, "Replace movement and zero duration");
                lens.Tick(1f);
                Require(director.TargetCamera.orthographic && director.TargetCamera.orthographicSize == 8f, "Projection mode and size");
                director.Restore(original);
                Require(test.transform.position == original.Position && director.TargetCamera.fieldOfView == original.Parameters.FieldOfView, "Snapshot restore");
                Require(director.TargetCamera.orthographic == original.Parameters.Orthographic && director.TargetCamera.lensShift == original.Parameters.LensShift, "Lens restore");
                return "PASS: camera movement, rotation, independent lens interpolation, replacement, zero duration, projection and restore.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(test);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
