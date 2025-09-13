using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using MasterCraftsman;
using UnityEngine;
using HighlightingSystem;

[System.Serializable]
public class SunmaoConnect
{
    public SunmaoItem item; //要连接的榫卯
    public Transform point; //item最终连接的点
    public Transform startCntPoint; //item开始连接的点
}

[RequireComponent(typeof(BoxCollider))]
public class SunmaoItem : MonoBehaviour
{
    public List<SunmaoConnect> connects;
    
    [SerializeField]
    private Vector3 offset;
    [SerializeField]
    private float zCoord;
    [SerializeField]
    private Vector3 startPos;
    [SerializeField]
    private Vector3 startRot;

    public Highlighter highlighter;

    void Start()
    {
        startPos = transform.position;
        startRot = transform.eulerAngles;

        highlighter = GetComponent<Highlighter>();
        if (highlighter == null)
        {
            highlighter = gameObject.AddComponent<Highlighter>();
        }
    }
    
    void OnMouseDown()
    {
        zCoord = Camera.main.WorldToScreenPoint(gameObject.transform.position).z;
        offset = gameObject.transform.position - GetMouseWorldPos();
        
        // 高亮当前拖拽的item（使用拖拽item的颜色）
        BracketSetDemo demo = BracketSetDemo.Instance;
        Color draggedColor = demo != null ? demo.draggedItemHighlightColor : Color.yellow;
        HighlightItem(draggedColor);
        
        // 高亮所有可连接的item
        HighlightConnectableItems();
    }

    void OnMouseDrag()
    {
        Vector3 pos = GetMouseWorldPos() + offset;
        transform.position = pos;
    }

    void OnMouseUp()
    {
        // 关闭当前拖拽item的高亮
        UnhighlightItem();
        
        // 关闭所有可连接item的高亮
        UnhighlightConnectableItems();
        
        BracketSetDemo.Instance.CheckBracketSet(this);
        Debug.Log("OnMouseUp" + name);
    }

    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = zCoord;
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePoint);
        
        return worldPos;
    }

    public bool CheckConnectItem(SunmaoItem item, out SunmaoConnect connect)
    {
        connect = null;
        for (int i = 0; i < connects.Count; i++)
        {
            float distance = Vector3.Distance(item.transform.position, connects[i].point.position);
            if (connects[i].item == item && distance < 0.3f)
            {
                Debug.Log($"{item.name} 可以连接到 {name}, 连接节点: [{i}]");
                connect = connects[i];
                return true;
            }
        }

        Debug.Log($"{item.name} 不可以连接到 {name}");
        return false;
    }

    public void BackToStart()
    {
        transform.DOShakeRotation(0.5f, 10, 10, 45, true)
            .OnComplete(() =>
           {
               transform.DOMove(startPos, 0.5f);
               transform.DORotate(startRot, 0.5f);
           });
    }

    public void ConnectItem(SunmaoConnect target)
    {
        transform.position = target.startCntPoint.position;
        AudioSoundManager.Instance.Play("wood1", false, gameObject);
        transform.DOMove(target.point.position, 0.5f)
           .OnComplete(() =>
           {
            //    AudioSoundManager.Instance.Play("wood1", false, gameObject);
           });
    }
    
    /// <summary>
    /// 高亮当前item（指定颜色）
    /// </summary>
    public void HighlightItem(Color color)
    {
        if (highlighter != null)
        {
            highlighter.ConstantOn(color);
        }
    }

    /// <summary>
    /// 关闭当前item的高亮
    /// </summary>
    public void UnhighlightItem()
    {
        if (highlighter != null)
        {
            highlighter.ConstantOff();
        }
    }

    /// <summary>
    /// 高亮所有可连接的item
    /// </summary>
    public void HighlightConnectableItems()
    {
        BracketSetDemo demo = BracketSetDemo.Instance;
        Color highlightColor = demo != null ? demo.connectableItemHighlightColor : Color.cyan;
        
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item != null)
            {
                connects[i].item.HighlightItem(highlightColor);
            }
        }
    }

    /// <summary>
    /// 关闭所有可连接item的高亮
    /// </summary>
    public void UnhighlightConnectableItems()
    {
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item != null)
            {
                connects[i].item.UnhighlightItem();
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (connects == null || connects.Count == 0)
            return;

        BracketSetDemo demo = BracketSetDemo.Instance;
        if (demo == null)
            return;

        Color connectionLineColor = demo.connectionLineColor;
        Color directionArrowColor = demo.directionArrowColor;
        float arrowWingLen = demo.arrowWingLen;
        bool showLabels = demo.showLabels;

        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].point == null || connects[i].startCntPoint == null)
                continue;

            Gizmos.color = directionArrowColor;
            Gizmos.DrawSphere(connects[i].startCntPoint.position, 0.05f);
            Gizmos.color = connectionLineColor;
            Gizmos.DrawSphere(connects[i].point.position, 0.05f);

            if (connects[i].item != null)
            {
                Gizmos.DrawLine(connects[i].startCntPoint.position, connects[i].item.transform.position);

                // 在连接点处绘制方向箭头
                Gizmos.color = directionArrowColor;
                Vector3 arrowDir = connects[i].point.position - connects[i].startCntPoint.position;
                Vector3 arrowPos = connects[i].startCntPoint.position;

                float arrowLen = 0.3f;
                Gizmos.DrawRay(arrowPos, arrowDir * arrowLen);

                Vector3 right = Vector3.Cross(arrowDir, Vector3.up).normalized;
                if (right.magnitude < 0.001f)
                    right = Vector3.Cross(arrowDir, Vector3.right).normalized;
                
                Vector3 arrowTip = arrowPos + arrowDir * arrowLen;
                Gizmos.DrawRay(arrowTip, -arrowDir * arrowWingLen + right * arrowWingLen);
                Gizmos.DrawRay(arrowTip, -arrowDir * arrowWingLen - right * arrowWingLen);

                if (showLabels)
                {
#if UNITY_EDITOR
                    UnityEditor.Handles.Label(arrowPos + Vector3.up * 0.1f, connects[i].startCntPoint.name);
#endif
                }
            }
        }
    }
}
