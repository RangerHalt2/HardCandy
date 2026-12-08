using UnityEngine;

public class PauseFix : MonoBehaviour
{
    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void OnDisable()
    {
        PauseController.Unblock(this);
    }

    private void Refresh()
    {
        if (canvas == null || canvas.enabled) PauseController.Block(this);
        else PauseController.Unblock(this);
    }
}
