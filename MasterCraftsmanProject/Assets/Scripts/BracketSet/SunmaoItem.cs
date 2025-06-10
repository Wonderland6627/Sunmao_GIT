using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using MasterCraftsman;
using UnityEngine;

public enum ConnectDirection
{
    XRight,
    XLeft,
    YUp,
    YDown,
    ZForward,
    ZBack,
}

[System.Serializable]
public class SunmaoConnect
{
    public SunmaoItem item; //要连接的榫卯
    public Transform point; //连接点
    public ConnectDirection direction; //连接插入方向
}

public class SunmaoItem : MonoBehaviour
{
    public SunmaoConnect[] connects;
    
    [SerializeField]
    private Vector3 offset;
    [SerializeField]
    private float zCoord;
    [SerializeField]
    private Vector3 startPos;
    [SerializeField]
    private Vector3 startRot;

    void Start()
    {
        startPos = transform.position;
        startRot = transform.eulerAngles;
    }
    

    void OnMouseDown()
    {
        zCoord = Camera.main.WorldToScreenPoint(gameObject.transform.position).z;
        offset = gameObject.transform.position - GetMouseWorldPos();
    }

    void OnMouseDrag()
    {
        Vector3 pos = GetMouseWorldPos() + offset;
        pos.z = 0;
        transform.position = pos;
    }

    void OnMouseUp()
    {
        BracketSetDemo.Instance.CheckBracketSet(this);
        Debug.Log("OnMouseUp" + name);
    }

    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = zCoord;
        return Camera.main.ScreenToWorldPoint(mousePoint);
    }

    public bool CheckConnectItem(SunmaoItem item, out SunmaoConnect connect)
    {
        connect = null;
        for (int i = 0; i < connects.Length; i++)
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
        var dir = GetConnectDir(target);
        transform.position = target.point.position + dir.Item2 * 0.3f;
        AudioSoundManager.Instance.Play("wood1", false, gameObject);
        transform.DOMove(target.point.position, 0.5f)
           .OnComplete(() =>
           {
            //    AudioSoundManager.Instance.Play("wood1", false, gameObject);
           });
    }

    //(插入方向，在插入之前设置的位置)
    public (Vector3, Vector3) GetConnectDir(SunmaoConnect connect)
    {
        switch (connect.direction)
        {
            case ConnectDirection.XRight:
                return (Vector3.right, Vector3.left);
            case ConnectDirection.XLeft:
                return (Vector3.left, Vector3.right);
            case ConnectDirection.YUp:
                return (Vector3.up, Vector3.down);
            case ConnectDirection.YDown:
                return (Vector3.down, Vector3.up);
            case ConnectDirection.ZForward:
                return (Vector3.forward, Vector3.back);
            case ConnectDirection.ZBack:
                return (Vector3.back, Vector3.forward);
            default:
                break;
        }
        return (Vector3.zero, Vector3.zero);
    }
}
