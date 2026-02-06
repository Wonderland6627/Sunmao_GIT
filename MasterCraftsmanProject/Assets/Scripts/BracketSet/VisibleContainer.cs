using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VisibleContainer : MonoBehaviour
{
    public List<GameObject> visibleObjects;

    public List<GameObject> GetVisibleObjects()
    {
        return visibleObjects;
    }
}
