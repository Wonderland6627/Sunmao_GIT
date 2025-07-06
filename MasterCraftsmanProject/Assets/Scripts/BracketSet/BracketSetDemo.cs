using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BracketSetDemo : MonoBehaviour
{
    // 单例实例
    private static BracketSetDemo _instance;
    
    // 静态访问器，确保在编辑器模式下也能工作
    public static BracketSetDemo Instance
    {
        get
        {
            if (_instance == null)
            {
                // 先尝试查找场景中是否已存在实例
                _instance = FindObjectOfType<BracketSetDemo>();
                
                // 如果场景中不存在，则创建一个新的
                if (_instance == null)
                {
                    GameObject singletonObject = new GameObject("BracketSetDemo");
                    _instance = singletonObject.AddComponent<BracketSetDemo>();
                    
                    // 设置默认值
                    _instance.connectionLineColor = Color.green;
                    _instance.directionArrowColor = Color.red;
                    _instance.arrowWingLen = 0.1f;
                    _instance.showLabels = true;
                }
            }
            return _instance;
        }
    }
    
    // 在Awake中设置单例实例
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            // 如果已存在实例且不是当前对象，则销毁当前对象
            Destroy(gameObject);
        }
        else
        {
            // 设置单例实例为当前对象
            _instance = this;
            
            // 如果在游戏运行时，则保持对象在场景切换时不被销毁
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
    }

    [Header("可视化设置")]
    public Color connectionLineColor = Color.green;
    public Color directionArrowColor = Color.red;
    public float arrowWingLen = 0.1f;
    public bool showLabels = true;
    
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
