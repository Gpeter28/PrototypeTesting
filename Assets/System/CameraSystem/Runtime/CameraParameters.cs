using UnityEngine;

namespace Peter28.System.CameraSystem
{
    [global::System.Serializable]
    public struct CameraParameters
    {
        [Range(1f, 179f)] public float FieldOfView;
        [Min(0.01f)] public float NearClip;
        [Min(0.02f)] public float FarClip;
        [Min(0.01f)] public float OrthographicSize;
        public bool Orthographic;
        public Vector2 LensShift;

        public static CameraParameters Capture(Camera camera)
        {
            return new CameraParameters
            {
                FieldOfView = camera.fieldOfView,
                NearClip = camera.nearClipPlane,
                FarClip = camera.farClipPlane,
                OrthographicSize = camera.orthographicSize,
                Orthographic = camera.orthographic,
                LensShift = camera.lensShift
            };
        }

        public void Apply(Camera camera)
        {
            camera.fieldOfView = Mathf.Clamp(FieldOfView, 1f, 179f);
            camera.nearClipPlane = Mathf.Max(0.01f, NearClip);
            camera.farClipPlane = Mathf.Max(camera.nearClipPlane + 0.01f, FarClip);
            camera.orthographicSize = Mathf.Max(0.01f, OrthographicSize);
            camera.orthographic = Orthographic;
            camera.lensShift = LensShift;
        }

        public static CameraParameters Lerp(CameraParameters from, CameraParameters to, float t)
        {
            return new CameraParameters
            {
                FieldOfView = Mathf.Lerp(from.FieldOfView, to.FieldOfView, t),
                NearClip = Mathf.Lerp(from.NearClip, to.NearClip, t),
                FarClip = Mathf.Lerp(from.FarClip, to.FarClip, t),
                OrthographicSize = Mathf.Lerp(from.OrthographicSize, to.OrthographicSize, t),
                Orthographic = t < 1f ? from.Orthographic : to.Orthographic,
                LensShift = Vector2.Lerp(from.LensShift, to.LensShift, t)
            };
        }
    }
}
