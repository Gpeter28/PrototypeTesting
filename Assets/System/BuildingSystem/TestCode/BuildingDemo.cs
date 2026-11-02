using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    public sealed class BuildingDemo : MonoBehaviour
    {
        public BuildingController Controller;

        private void Start()
        {
            Application.runInBackground = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Controller.TryPlace(new BuildRecord(BuildKind.Floor, new Vector3Int(-2, 0, 1), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Floor, new Vector3Int(-1, 0, 1), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Wall, new Vector3Int(-2, 0, 1), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Wall, new Vector3Int(-1, 0, 1), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Ramp, new Vector3Int(-2, 0, 2), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Floor, new Vector3Int(-2, 1, 2), 0));
            Controller.TryPlace(new BuildRecord(BuildKind.Floor, new Vector3Int(-1, 1, 2), 0));
            Controller.Select(BuildKind.Floor);
        }
    }
}
