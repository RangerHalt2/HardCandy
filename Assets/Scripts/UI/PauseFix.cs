using UnityEngine;

public class PauseFix : MonoBehaviour
{
    private void OnEnable()
    {
        if (PauseController.instance != null) PauseController.instance.canPause = !PauseController.instance.canPause;
    }

    private void OnDisable()
    {
        if (PauseController.instance != null) PauseController.instance.canPause = !PauseController.instance.canPause;
    }
}
