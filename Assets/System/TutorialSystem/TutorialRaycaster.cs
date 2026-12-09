using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Peter28.System.TutorialSystem
{
    internal sealed class TutorialRaycaster : BaseRaycaster
    {
        internal TutorialGuide Guide { get; set; }
        internal GameObject Blocker { get; set; }

        public override Camera eventCamera
        {
            get
            {
                return null;
            }
        }

        public override int sortOrderPriority
        {
            get
            {
                return int.MaxValue;
            }
        }

        public override int renderOrderPriority
        {
            get
            {
                return int.MaxValue;
            }
        }

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            if (Guide == null || Blocker == null || !Guide.BlocksScreenPoint(eventData.position))
            {
                return;
            }
            resultAppendList.Add(new RaycastResult
            {
                gameObject = Blocker,
                module = this,
                distance = 0f,
                index = resultAppendList.Count,
                depth = int.MaxValue,
                sortingOrder = short.MaxValue,
                screenPosition = eventData.position
            });
        }
    }
}
