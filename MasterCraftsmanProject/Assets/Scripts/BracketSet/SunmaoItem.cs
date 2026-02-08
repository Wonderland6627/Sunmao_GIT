using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using MasterCraftsman;
using UnityEngine;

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
    public bool draggable = true;

    public List<SunmaoConnect> connects;

    public List<SunmaoItem> runtimeConnects;
    
    [SerializeField]
    private Vector3 offset;
    [SerializeField]
    private float zCoord;
    [SerializeField]
    private Vector3 startPos;
    [SerializeField]
    private Vector3 startRot;

    public Outline outline;

    void Start()
    {
        startPos = transform.position;
        startRot = transform.eulerAngles;

        outline = GetComponent<Outline>();
        if (outline == null)
        {
            outline = gameObject.AddComponent<Outline>();
        }
        outline.OutlineMode = Outline.Mode.OutlineAll;
        outline.OutlineWidth = 6f;
        outline.enabled = false;

        runtimeConnects = new List<SunmaoItem>();
    }
    
    void OnMouseDown()
    {
        if (!draggable)
            return;

        zCoord = Camera.main.WorldToScreenPoint(gameObject.transform.position).z;
        offset = gameObject.transform.position - GetMouseWorldPos();
        
        // 高亮当前拖拽的item
        BracketSetDemo demo = BracketSetDemo.Instance;
        Color draggingColor = demo != null ? demo.draggingItemHighlightColor : Color.blue;
        Highlight(draggingColor);
        
        // 高亮所有可连接的item
        HighlightConnectableItems();
    }

    void OnMouseDrag()
    {
        if (!draggable)
            return;
            
        Vector3 pos = GetMouseWorldPos() + offset;
        transform.position = pos;
    }

    void OnMouseUp()
    {
        if (!draggable)
            return;
            
        BracketSetDemo.Instance.CheckBracketSet(this);
        Debug.Log("OnMouseUp" + name);
        
        // 关闭当前item的高亮
        Unhighlight();
        
        // 关闭所有可连接item的高亮
        UnhighlightConnectableItems();
    }

    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = zCoord;
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePoint);
        
        return worldPos;
    }

    /// <summary>
    /// 检查指定item是否可以连接到当前item（纯检查，不修改runtimeConnects）
    /// </summary>
    public List<SunmaoConnect> CheckConnectItem(SunmaoItem item)
    {
        if (item == this) return new List<SunmaoConnect>();

        var connectList = new List<SunmaoConnect>();
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item != item) continue;

            float distance = Vector3.Distance(item.transform.position, connects[i].point.position);
            if (distance < 0.3f)
            {
                Debug.Log($"{item.name} can connect to {name}, node: [{i}]");
                connectList.Add(connects[i]);
            }
        }

        if (connectList.Count == 0)
        {
            return connectList;
        }

        connectList.Sort((a, b) => {
            float distanceA = Vector3.Distance(item.transform.position, a.point.position);
            float distanceB = Vector3.Distance(item.transform.position, b.point.position);
            return distanceA.CompareTo(distanceB);
        });

        return connectList;
    }

    /// <summary>
    /// 高亮当前item
    /// </summary>
    /// <param name="color">高亮颜色</param>
    public void Highlight(Color color)
    {
        if (outline != null)
        {
            outline.enabled = true;
            outline.OutlineColor = color;
        }
    }

    /// <summary>
    /// 关闭当前item的高亮
    /// </summary>
    public void Unhighlight()
    {
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    /// <summary>
    /// 高亮当前item（使用默认颜色）
    /// </summary>
    public void Highlight()
    {
        if (outline != null)
        {
            outline.enabled = true;
        }
    }

    /// <summary>
    /// 高亮所有可连接的item
    /// </summary>
    private void HighlightConnectableItems()
    {
        BracketSetDemo demo = BracketSetDemo.Instance;
        Color connectableColor = demo != null ? demo.connectableItemHighlightColor : Color.yellow;
        
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item != null)
            {
                connects[i].item.Highlight(connectableColor);
            }
        }
    }

    /// <summary>
    /// 关闭所有可连接item的高亮
    /// </summary>
    private void UnhighlightConnectableItems()
    {
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item != null)
            {
                connects[i].item.Unhighlight();
            }
        }
    }

    public void BackToStart()
    {
        transform.DOShakeRotation(0.5f, 10, 10, 45, true)
            .OnComplete(() =>
           {
               transform.DOMove(startPos, 0.5f);
               transform.DORotate(startRot, 0.5f);
               BracketSetDemo.Instance.CheckBracketSetComplete();
           });
    }

    /// <summary>
    /// 启动时根据位置检查初始连接关系
    /// </summary>
    public void CheckInitialConnections()
    {
        if (connects == null || connects.Count == 0) return;
        if (runtimeConnects == null) runtimeConnects = new List<SunmaoItem>();

        runtimeConnects.Clear();
        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item == null || connects[i].point == null) continue;

            float distance = Vector3.Distance(connects[i].item.transform.position, connects[i].point.position);
            if (distance < 0.3f)
            {
                if (!runtimeConnects.Contains(connects[i].item))
                {
                    runtimeConnects.Add(connects[i].item);
                    Debug.Log($"Initial connection detected: {name} <-> {connects[i].item.name}");
                }
            }
        }
    }

    /// <summary>
    /// 检查当前item是否所有配置的连接都已建立
    /// </summary>
    public bool IsAllConnected()
    {
        if (connects == null || connects.Count == 0) return true;

        for (int i = 0; i < connects.Count; i++)
        {
            if (connects[i].item == null) continue;
            if (!runtimeConnects.Contains(connects[i].item))
                return false;
        }
        return true;
    }

    public void ConnectItem(SunmaoConnect target)
    {
        transform.position = target.startCntPoint.position;
        AudioSoundManager.Instance.Play("wood1", false, gameObject);
        transform.DOMove(target.point.position, 0.5f)
           .OnComplete(() =>
           {
                // 动画结束后由CheckBracketSetComplete根据位置重新评估所有连接
                BracketSetDemo.Instance.CheckBracketSetComplete();
           });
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
