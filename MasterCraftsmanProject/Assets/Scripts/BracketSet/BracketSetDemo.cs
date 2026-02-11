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
    public Image btnImage; // 按钮下的图片组件
}

public enum GameState
{
    Menu = 0,
    InGame = 1,
    GameOver = 2,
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
        gameItem = GameObject.Find("GameItem");
        if (gameItem == null)
        {
            Debug.LogError("GameItem not found");
        }
        SetGameState(GameState.Menu);

        HideAllViewDirButtonImages();
        for (int i = 0; i < viewDirBtns.Count; i++)
        {
            int index = i;
            viewDirBtns[i].onClick.AddListener(() =>
            {
                // 先隐藏所有viewDirBtns下的图片
                HideAllViewDirButtonImages();
                
                // 播放当前按钮图片的fill amount动画
                Transform imgArrow = viewDirBtns[index].transform.Find("ImgArrow");
                if (imgArrow != null)
                {
                    Image btnImage = imgArrow.GetComponent<Image>();
                    Debug.Log("viewDirBtns[index]: " + viewDirBtns[index]);
                    Debug.Log("btnImage: " + btnImage);
                    PlayViewDirButtonImageFillAnimation(btnImage);
                }
                
                SetCameraRootDirection(index * 90);
                ZoomCamera(index);
                SetObjectVisible(index % 2 == 0);
            });
            if (index == 0)
            {
                PlayViewDirButtonImageFillAnimation(viewDirBtns[index].transform.Find("ImgArrow").GetComponent<Image>());
            }
        }

        HideAllButtonImages();
        foreach (SceneConfig sceneConfig in sceneConfigs)
        {
            SceneConfig config = sceneConfig;
            config.btn.onClick.AddListener(() =>
            {
                // 先隐藏所有按钮下的图片
                HideAllButtonImages();
                
                // 播放当前按钮图片的fill amount动画
                PlayButtonImageFillAnimation(config.btnImage);
                
                // 加载场景
                UnityEngine.SceneManagement.SceneManager.LoadScene(config.sceneName);
            });
        }
        PlayCurrentSceneButtonAnimation();

        if (backBtns != null && backBtns.Count > 0)
        {
            for (int i = 0; i < backBtns.Count; i++)
            {
                int index = i;
                backBtns[i].onClick.AddListener(() =>
                {
                    Log2Console("Back");
                    Application.Quit();
                });
            }
        }

        if (restartBtns != null && restartBtns.Count > 0)
        {
            for (int i = 0; i < restartBtns.Count; i++)
            {
                int index = i;
                restartBtns[i].onClick.AddListener(() =>
                {
                    Log2Console("Restart");
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                    Invoke("RestartGame", 0.1f);
                });
            }
        }
    }

    public void RestartGame()
    {
        gameItem = GameObject.Find("GameItem");
        if (gameItem == null)
        {
            Debug.LogError("GameItem not found");
        }
        SetGameState(GameState.Menu);
    }

    public void Log2Console(string message)
    {
        Debug.Log($"[UnityLog]-{message}");
    }

    public Transform cameraRoot;
    public List<Button> viewDirBtns;
    public List<float> viewDirCameraXPosList;
    public List<SceneConfig> sceneConfigs;

    public List<Button> backBtns;

    public List<Button> restartBtns;

    [Header("可视化设置")]
    public Color connectionLineColor = Color.green;
    public Color directionArrowColor = Color.red;
    public float arrowWingLen = 0.1f;
    public bool showLabels = true;
    
    [Header("高亮颜色设置")]
    public Color draggingItemHighlightColor = Color.blue;
    public Color connectableItemHighlightColor = Color.yellow;

    [Header("榫卯设置")]
    public List<SunmaoItem> items;
    public Text progressText;
    
    // DOTween序列管理
    private Sequence sceneButtonAnimationSequence;
    private Sequence viewDirButtonAnimationSequence;

    [Header("游戏状态")]
    public GameState gameState = GameState.Menu;
    public GameObject menuPanel;
    public GameObject dirRoot;
    public GameObject restartBtn;
    public GameObject gameOverPanel;

    public GameObject gameItem;

    public void SetGameState(int state)
    {
        SetGameState((GameState)state);
    }

    public void SetGameState(GameState state)
    {
        gameState = state;
        menuPanel.SetActive(state == GameState.Menu);
        dirRoot.SetActive(state == GameState.InGame);
        gameItem.SetActive(state == GameState.InGame);
        restartBtn.SetActive(state == GameState.InGame);
        gameOverPanel.SetActive(state == GameState.GameOver);

        // 进入游戏时，延迟一帧检查初始连接（确保所有SunmaoItem.Start()已执行）
        if (state == GameState.InGame)
        {
            StartCoroutine(DelayedInitialConnectionCheck());
        }
    }

    private IEnumerator DelayedInitialConnectionCheck()
    {
        yield return null;
        CheckAllInitialConnections();
    }

    public void CheckBracketSet(SunmaoItem dragItem)
    {
        SunmaoItem[] items = FindObjectsOfType<SunmaoItem>();
        SunmaoConnect targetConnect = null; //给dragItem找到的榫卯连接点
        foreach (SunmaoItem item in items)
        {
            if (item == dragItem) continue;
            var list = item.CheckConnectItem(dragItem);
            if (list != null && list.Count > 0)
            {
                targetConnect = list[0];
                break;
            }
        }
        if (targetConnect == null)
        {
            Debug.Log("No connection point found");
            dragItem.BackToStart();
            return;
        }
        dragItem.ConnectItem(targetConnect);
    }

    /// <summary>
    /// 检查所有榫卯的初始连接关系并更新进度
    /// </summary>
    public void CheckAllInitialConnections()
    {
        // 直接调用完成检查（内部会根据位置重新评估所有连接）
        CheckBracketSetComplete();
        Debug.Log("Initial connection check completed");
    }

    /// <summary>
    /// 根据位置重新评估所有连接关系，更新进度，检查是否全部完成
    /// </summary>
    public void CheckBracketSetComplete()
    {
        if (gameState != GameState.InGame) return;

        // 根据实际位置重新评估所有连接关系
        SunmaoItem[] allItems = FindObjectsOfType<SunmaoItem>();
        foreach (SunmaoItem item in allItems)
        {
            item.CheckInitialConnections();
        }

        // 统计完成进度
        int totalCount = 0;
        int connectedCount = 0;
        foreach (SunmaoItem item in allItems)
        {
            if (item.connects == null || item.connects.Count == 0) continue;
            totalCount++;
            if (item.IsAllConnected())
                connectedCount++;
        }

        UpdateProgressDisplay(connectedCount, totalCount);
        Debug.Log($"Bracket set progress: {connectedCount}/{totalCount}");

        if (connectedCount >= totalCount && totalCount > 0)
        {
            Debug.Log("All bracket set connections complete!");
            SetGameState(GameState.GameOver);
        }
    }

    /// <summary>
    /// 更新进度显示
    /// </summary>
    private void UpdateProgressDisplay(int connectedCount, int totalCount)
    {
        if (progressText == null) return;
        progressText.text = $"{connectedCount}/{totalCount}";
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

    public void ZoomCamera(int index)
    {
        if (cameraRoot == null) return;
        if (index < 0 || index >= viewDirCameraXPosList.Count) return;
        cameraRoot.DOLocalMoveX(viewDirCameraXPosList[index], 0.5f).SetEase(Ease.OutQuad);
    }

    public void SetObjectVisible(bool visible)
    {
        var list = GameObject.FindObjectOfType<VisibleContainer>().GetVisibleObjects();
        foreach (GameObject obj in list)
        {
            var renderers = obj.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer renderer in renderers)
            {
                renderer.enabled = visible;
            }
            var colliders = obj.GetComponentsInChildren<Collider>();
            foreach (Collider collider in colliders)
            {
                collider.enabled = visible;
            }
        }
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

    /// <summary>
    /// 隐藏所有按钮下的图片
    /// </summary>
    private void HideAllButtonImages()
    {
        foreach (SceneConfig sceneConfig in sceneConfigs)
        {
            if (sceneConfig.btnImage != null)
            {
                sceneConfig.btnImage.fillAmount = 0f;
                sceneConfig.btnImage.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 隐藏所有viewDirBtns下的图片
    /// </summary>
    private void HideAllViewDirButtonImages()
    {
        foreach (Button btn in viewDirBtns)
        {
            Transform imgArrow = btn.transform.Find("ImgArrow");
            if (imgArrow != null)
            {
                Image btnImage = imgArrow.GetComponent<Image>();
                if (btnImage != null)
                {
                    btnImage.fillAmount = 0f;
                    btnImage.gameObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// 播放按钮图片的fill amount动画
    /// </summary>
    /// <param name="targetImage">目标图片组件</param>
    /// <param name="duration">动画持续时间</param>
    private void PlayButtonImageFillAnimation(Image targetImage, float duration = 1f)
    {
        if (targetImage == null) return;
        
        // 停止之前的动画序列
        if (sceneButtonAnimationSequence != null && sceneButtonAnimationSequence.IsActive())
        {
            sceneButtonAnimationSequence.Kill();
        }
        
        targetImage.gameObject.SetActive(true);
        targetImage.fillAmount = 0f;
        
        // 创建新的动画序列
        sceneButtonAnimationSequence = DOTween.Sequence();
        sceneButtonAnimationSequence.Append(targetImage.DOFillAmount(1f, duration).SetEase(Ease.OutQuad));
        sceneButtonAnimationSequence.OnComplete(() => {
            // 动画完成后的回调
            Debug.Log("Scene button animation completed");
        });
    }

    /// <summary>
    /// 播放viewDirBtns按钮图片的fill amount动画
    /// </summary>
    /// <param name="targetImage">目标图片组件</param>
    /// <param name="duration">动画持续时间</param>
    private void PlayViewDirButtonImageFillAnimation(Image targetImage, float duration = 1f)
    {
        if (targetImage == null) return;
        
        // 停止之前的动画序列
        if (viewDirButtonAnimationSequence != null && viewDirButtonAnimationSequence.IsActive())
        {
            viewDirButtonAnimationSequence.Kill();
        }
        
        targetImage.gameObject.SetActive(true);
        targetImage.fillAmount = 0f;
        
        // 创建新的动画序列
        viewDirButtonAnimationSequence = DOTween.Sequence();
        viewDirButtonAnimationSequence.Append(targetImage.DOFillAmount(1f, duration).SetEase(Ease.OutQuad));
        viewDirButtonAnimationSequence.OnComplete(() => {
            // 动画完成后的回调
            Debug.Log("ViewDir button animation completed");
        });
    }

    /// <summary>
    /// 根据当前场景名字播放对应按钮的图片动画
    /// </summary>
    private void PlayCurrentSceneButtonAnimation()
    {
        string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        
        foreach (SceneConfig sceneConfig in sceneConfigs)
        {
            if (sceneConfig.sceneName == currentSceneName && sceneConfig.btnImage != null)
            {
                PlayButtonImageFillAnimation(sceneConfig.btnImage);
                break;
            }
        }
    }

    /// <summary>
    /// 停止所有动画序列
    /// </summary>
    public void StopAllAnimations()
    {
        if (sceneButtonAnimationSequence != null && sceneButtonAnimationSequence.IsActive())
        {
            sceneButtonAnimationSequence.Kill();
        }
        
        if (viewDirButtonAnimationSequence != null && viewDirButtonAnimationSequence.IsActive())
        {
            viewDirButtonAnimationSequence.Kill();
        }
    }

    private void OnDestroy()
    {
        // 清理DOTween序列
        StopAllAnimations();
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
