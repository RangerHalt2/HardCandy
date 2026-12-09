using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StirStep : CraftingStep
{
    [Header("Pot")]
    [SerializeField] private Transform potCenter;
    [SerializeField] private float stirRadius = 0.3f;
    [SerializeField, Range(0f, 1f)] private float deadZone = 0.25f;

    [Header("Spoon")]
    [SerializeField] private Transform spoon;
    [SerializeField] private float spoonHeight = 0f;

    [Header("Difficulty")]
    [SerializeField] private float degreesToComplete = 1080f;
    [SerializeField] private float maxDegreesPerSecond = 540f;
    [SerializeField, Range(0f, 100f)] private float percentRequiredToConfirm = 100f;

    [Header("UI")]
    [SerializeField] private GameObject stirUI;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;

    private float degreesStirred;
    private float lastAngle;
    private bool hasLastAngle;

    public float StirPercent => Mathf.Clamp01(degreesStirred / degreesToComplete) * 100f;
    //True while the player is actively moving the spoon round, e.g. for CraftingAudio
    public bool IsStirring { get; private set; }
    public override bool CanConfirm => StirPercent >= percentRequiredToConfirm;

    protected override void Awake()
    {
        base.Awake();
        if (spoon != null) spoon.gameObject.SetActive(false);
    }

    protected override void OnBegin()
    {
        degreesStirred = 0f;
        hasLastAngle = false;

        if (spoon != null) spoon.gameObject.SetActive(true);
        if (stirUI != null) stirUI.SetActive(true);
        if (progressBar != null)
        {
            progressBar.minValue = 0f;
            progressBar.maxValue = 100f;
            progressBar.interactable = false;
        }

        UpdateUI();
    }

    protected override void OnEnd()
    {
        IsStirring = false;
        if (spoon != null) spoon.gameObject.SetActive(false);
        if (stirUI != null) stirUI.SetActive(false);
    }

    private void Update()
    {
        if (!IsRunning || potCenter == null || Controls == null || ActiveCamera == null) return;

        if (!TryGetStirOffset(out Vector3 offset)) return;

        MoveSpoon(offset);
        AccumulateStir(offset);
        UpdateUI();
    }

    private bool TryGetStirOffset(out Vector3 offset)
    {
        offset = Vector3.zero;

        Ray ray = ActiveCamera.ScreenPointToRay(Controls.PointerPosition);
        Plane potPlane = new Plane(potCenter.up, potCenter.position);
        if (!potPlane.Raycast(ray, out float distance)) return false;

        offset = Vector3.ProjectOnPlane(ray.GetPoint(distance) - potCenter.position, potCenter.up);
        offset = Vector3.ClampMagnitude(offset, stirRadius);
        return true;
    }

    private void MoveSpoon(Vector3 offset)
    {
        if (spoon == null) return;
        spoon.position = potCenter.position + offset + potCenter.up * spoonHeight;
    }

    private void AccumulateStir(Vector3 offset)
    {
        bool stirring = Controls.ClickTriggered && offset.magnitude >= stirRadius * deadZone;
        if (!stirring)
        {
            hasLastAngle = false;
            IsStirring = false;
            return;
        }

        float angle = Vector3.SignedAngle(potCenter.forward, offset, potCenter.up);
        IsStirring = false;
        if (hasLastAngle)
        {
            float delta = Mathf.Abs(Mathf.DeltaAngle(lastAngle, angle));
            IsStirring = delta > 0.01f;
            degreesStirred += Mathf.Min(delta, maxDegreesPerSecond * Time.deltaTime);
            degreesStirred = Mathf.Min(degreesStirred, degreesToComplete);
        }

        lastAngle = angle;
        hasLastAngle = true;
    }

    private void UpdateUI()
    {
        if (progressBar != null) progressBar.value = StirPercent;
        if (progressText != null) progressText.text = $"{Mathf.FloorToInt(StirPercent)}%";
    }
}
