using UnityEngine;

public class SceneRootVisibilityToggle : MonoBehaviour
{
    public GameObject targetRoot;

    public void SetVisible(bool isVisible)
    {
        if (targetRoot != null)
        {
            targetRoot.SetActive(isVisible);
        }
    }
}
