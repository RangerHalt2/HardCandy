using System;
using UnityEngine;

public abstract class CraftingStep : MonoBehaviour
{
    public event Action<CraftingStep> Completed;

    [SerializeField] private Camera stepCamera;

    private Camera stationCamera;

    public bool IsRunning { get; private set; }

    protected Camera ActiveCamera => stepCamera != null ? stepCamera : stationCamera;
    protected InputHandler Controls => InputHandler.Instance;

    protected virtual void Awake()
    {
        if (stepCamera != null) stepCamera.enabled = false;
    }

    public void Begin(Camera stationCamera)
    {
        this.stationCamera = stationCamera;
        IsRunning = true;

        if (stepCamera != null)
        {
            if (stationCamera != null) stationCamera.enabled = false;
            stepCamera.enabled = true;
        }

        OnBegin();
    }

    public virtual bool CanConfirm => false;

    public void Confirm()
    {
        if (IsRunning && CanConfirm) Complete();
    }

    public void Abort()
    {
        if (!IsRunning) return;
        End();
    }

    protected void Complete()
    {
        if (!IsRunning) return;
        End();
        Completed?.Invoke(this);
    }

    private void End()
    {
        IsRunning = false;

        if (stepCamera != null)
        {
            stepCamera.enabled = false;
            if (stationCamera != null) stationCamera.enabled = true;
        }

        OnEnd();
    }

    protected abstract void OnBegin();
    protected abstract void OnEnd();
}
