using UnityEngine;
using TMPro;

public class EmoteWheelUI : MonoBehaviour
{
    public static EmoteWheelUI Instance;

    public GameObject wheelContainer;
    public RMF_RadialMenu radialMenu;

    private void Awake()
    {
        Instance = this;
        if (wheelContainer != null) wheelContainer.SetActive(false);
    }

    public void ShowWheel()
    {
        if (wheelContainer != null) wheelContainer.SetActive(true);
    }

    public void HideWheel()
    {
        if (wheelContainer != null) wheelContainer.SetActive(false);
    }

    public int GetSelectedEmoteIndex()
    {
        if (radialMenu != null && wheelContainer != null && wheelContainer.activeSelf)
        {
            return radialMenu.index;
        }
        return -1;
    }
}
