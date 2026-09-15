using global::System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public sealed class LoopScrollExExample : MonoBehaviour
    {
        [Min(0)]
        public int ItemCount = 1000;

        public GameObject rectGo;

        private readonly Dictionary<GameObject, Dictionary<string, Component>> cellViews =
            new Dictionary<GameObject, Dictionary<string, Component>>();

        private void Start()
        {
            GameObject target = rectGo != null ? rectGo : gameObject;
            LoopVScrollRectEx vertical = target.GetComponent<LoopVScrollRectEx>();
            if (vertical != null)
            {
                vertical.SetInitCallback(InitCell);
                vertical.SetRefreshCallback(RefreshCell);
                vertical.totalCount = ItemCount;
                vertical.RefillCells();
                return;
            }
            LoopHScrollRectEx horizontal = target.GetComponent<LoopHScrollRectEx>();
            if (horizontal != null)
            {
                horizontal.SetInitCallback(InitCell);
                horizontal.SetRefreshCallback(RefreshCell);
                horizontal.totalCount = ItemCount;
                horizontal.RefillCells();
            }
        }

        // 感觉以后用一个类来处理更好，  不然在RefreshCells时， 每次都要把这个UI给 转义出来。
        // 而这一步转义 其实在InitCells已经处理过了

        //  刷新对应的UI
        // 所以要在Cell 这里拿到对应的路径 然后去刷
        private void RefreshCell(GameObject cell, int index)
        {
            Dictionary<string, Component> ui = cellViews[cell];
            ((TMP_Text)ui["name"]).text = "Item ";
            ((TMP_Text)ui["idx"]).text = (index + 1).ToString();
        }

        // 每个新克隆只解析一次路径；回收时保留缓存，复用时直接读取。
        private void InitCell(string key, GameObject cell)
        {
            // 当前默认模板：Label 是子节点，Image 在 Cell 根节点。
            cellViews[cell] = new Dictionary<string, Component>
            {
                ["name"] = cell.transform.Find("name").GetComponent<TMP_Text>(),
                ["idx"] = cell.transform.Find("Idx").GetComponent<TMP_Text>(),
            };
        }

        // Func1
        // 多个子Go的情况下  直接使用


        // private void RefreshCell(GameObject cell, int index)
        // {
        //     TMP_Text amount = cell.transform
        //         .Find("ItemAmount")
        //         .GetComponent<TMP_Text>();

        //     TMP_Text ownerName = cell.transform
        //         .Find("EquipOwnerInfo/Name")
        //         .GetComponent<TMP_Text>();

        //     Image icon = cell.transform
        //         .Find("ItemIcon")
        //         .GetComponent<Image>();

        //     Image quality = cell.transform
        //         .Find("QualityFrame")
        //         .GetComponent<Image>();

        //     amount.text = (index + 1).ToString();
        //     ownerName.text = "物品 " + (index + 1);

        //     icon.color = Color.white;
        //     quality.color = Color.yellow;
        // }





        // Func2 用Dictionary 缓存
        // private readonly Dictionary<GameObject, Dictionary<string, Component>>
        //     cellViews = new Dictionary<GameObject, Dictionary<string, Component>>();

        // private void InitCell(string key, GameObject cell)
        // {
        //     cellViews[cell] = new Dictionary<string, Component>
        //     {
        //         ["amount"] = cell.transform
        //             .Find("ItemAmount").GetComponent<TMP_Text>(),

        //         ["ownerName"] = cell.transform
        //             .Find("EquipOwnerInfo/Name").GetComponent<TMP_Text>(),

        //         ["icon"] = cell.transform
        //             .Find("ItemIcon").GetComponent<Image>(),

        //         ["quality"] = cell.transform
        //             .Find("QualityFrame").GetComponent<Image>()
        //     };
        // }

        // private void RefreshCell(GameObject cell, int index)
        // {
        //     Dictionary<string, Component> ui = cellViews[cell];

        //     ((TMP_Text)ui["amount"]).text = (index + 1).ToString();
        //     ((TMP_Text)ui["ownerName"]).text = "物品 " + (index + 1);
        //     ((Image)ui["icon"]).color = Color.white;
        //     ((Image)ui["quality"]).color = Color.yellow;
        // }
    }
}
