using UnityEngine;

namespace Peter28.System.LoopScrollSystem
{
    public sealed class LoopDemoTabs : MonoBehaviour
    {
        public GameObject Vertical;
        public GameObject Horizontal;

        public void ShowVertical()
        {
            Horizontal.SetActive(false);
            Vertical.SetActive(true);
        }

        public void ShowHorizontal()
        {
            Vertical.SetActive(false);
            Horizontal.SetActive(true);
        }
    }
}
