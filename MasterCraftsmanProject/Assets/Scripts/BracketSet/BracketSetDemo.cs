using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BracketSetDemo : GenericSingleton<BracketSetDemo>
{
    public void CheckBracketSet(SunmaoItem dragItem)
    {
        SunmaoItem[] items = FindObjectsOfType<SunmaoItem>();
        SunmaoConnect targetConnect = null; //给dragItem找到的榫卯连接点
        foreach (SunmaoItem item in items)
        {
            if (item.CheckConnectItem(dragItem, out SunmaoConnect connect))
            {
                targetConnect = connect;
                break;
            }
        }
        if (targetConnect == null)
        {
            Debug.Log("未找到连接点");
            dragItem.BackToStart();
            return;
        }
        dragItem.ConnectItem(targetConnect);
    }
}
