using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

[System.Serializable]
public class SceneConfig
{
    public string sceneName;
    public Button btn;
}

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

    void Start()
    {
        for (int i = 0; i < viewDirBtns.Count; i++)
        {
            int index = i;
            viewDirBtns[i].onClick.AddListener(() =>
            {
                SetCameraRootDirection(index * 90);
            });
        }

        foreach (SceneConfig sceneConfig in sceneConfigs)
        {
            SceneConfig config = sceneConfig;
            config.btn.onClick.AddListener(() =>
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(config.sceneName);
            });
        }
    }

    public Transform cameraRoot;
    public List<Button> viewDirBtns;
    public List<SceneConfig> sceneConfigs;

    [Header("可视化设置")]
    public Color connectionLineColor = Color.green;
    public Color directionArrowColor = Color.red;
    public float arrowWingLen = 0.1f;
    public bool showLabels = true;
    
    [Header("高亮设置")]
    public Color draggedItemHighlightColor = Color.yellow;
    public Color connectableItemHighlightColor = Color.cyan;

    [Header("榫卯设置")]
    public List<SunmaoItem> items;
    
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

    public void RotateCameraRoot(float angle)
    {
        if (cameraRoot == null) return;
        cameraRoot.localEulerAngles = new Vector3(0, -angle, 0);
    }

    public void SetCameraRootDirection(float yRotation)
    {
        if (cameraRoot == null) return;
        
        cameraRoot.DORotate(new Vector3(0, yRotation, 0), 0.5f).SetEase(Ease.OutQuad);
    }

    public void SetParent(Transform child, Transform parent, bool resetPos = true)
    {
        child.SetParent(parent);
        if (resetPos) 
        {
            child.localPosition = Vector3.zero;
        }
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
    }

    // [ContextMenu("清理榫卯连接信息")]
    // public void ClearItemsConnectsInfo()
    // {
    //     if (items == null || items.Count < 2) return;
    //     foreach (SunmaoItem item in items)
    //     {
    //         if (item.connects != null)
    //         {
    //             item.connects.Clear();
    //             for (int i = 0; i < item.transform.childCount; i++)
    //             {
    //                 DestroyImmediate(item.transform.GetChild(i).gameObject);
    //             }
    //         }
    //     }
    //     items.Clear();
    //     Debug.Log("榫卯连接信息清理完成");
    // }

    [ContextMenu("设置榫卯连接信息")]
    public void SetItemsConnectsInfo()
    {
        if (items == null || items.Count < 2) return;
        SunmaoItem root = items[0];
        SunmaoItem piece = items[1];
        if (root == null || piece == null) return;

        GameObject rootConnectPoint = new GameObject($"ConnectPoint_{piece.name}");
        GameObject rootStartConnectPoint = new GameObject($"StartConnectPoint_{piece.name}");
        rootConnectPoint.transform.position = piece.transform.position;
        rootStartConnectPoint.transform.position = piece.transform.position;
        SetParent(rootConnectPoint.transform, root.transform, false);
        SetParent(rootStartConnectPoint.transform, root.transform, false);
        SunmaoConnect rootConnect = new SunmaoConnect
        {
            item = piece,
            point = rootConnectPoint.transform,
            startCntPoint = rootStartConnectPoint.transform
        };
        List<SunmaoConnect> rootConnects = root.connects ?? new();
        rootConnects.Add(rootConnect);
        root.connects = rootConnects;

        GameObject pieceConnectPoint = new GameObject($"ConnectPoint_{root.name}");
        GameObject pieceStartConnectPoint = new GameObject($"StartConnectPoint_{root.name}");
        pieceConnectPoint.transform.position = root.transform.position;
        pieceStartConnectPoint.transform.position = root.transform.position;
        SetParent(pieceConnectPoint.transform, piece.transform, false);
        SetParent(pieceStartConnectPoint.transform, piece.transform, false);
        SunmaoConnect pieceConnect = new SunmaoConnect
        {
            item = root,
            point = pieceConnectPoint.transform,
            startCntPoint = pieceStartConnectPoint.transform
        };
        List<SunmaoConnect> pieceConnects = piece.connects ?? new();
        pieceConnects.Add(pieceConnect);
        piece.connects = pieceConnects;

        items.Clear();
        Debug.Log($"{root.name} 和 {piece.name} 榫卯连接配置初始化完成，请手动设置其StartConnectPoint基础位置");
    }
}
