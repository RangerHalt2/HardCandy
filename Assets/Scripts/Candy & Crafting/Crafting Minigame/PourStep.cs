using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PourStep : CraftingStep
{
    [Header("Pouring Vessel")]
    [SerializeField] private Transform pourVessel;
    [SerializeField] private Vector3 pourTilt = new Vector3(0f, 0f, -70f);
    [SerializeField] private float tiltSpeed = 2f;
    [SerializeField, Range(0f, 1f)] private float pourThreshold = 0.6f;
    [SerializeField] private GameObject pourStream;

    [Header("Mold")]
    [SerializeField] private GameObject mold;
    [SerializeField] private Transform moldFill;
    [SerializeField] private GameObject spill;

    [Header("Difficulty")]
    [SerializeField] private float fillPercentPerSecond = 25f;
    [SerializeField] private float minPercentToConfirm = 90f;
    [SerializeField] private float maxPercentToConfirm = 105f;
    [SerializeField] private float maxFillPercent = 130f;

    [Header("UI")]
    [SerializeField] private GameObject pourUI;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;

    private Quaternion restRotation;
    private Vector3 fullFillScale;
    private float tilt;

    public float FillPercent { get; private set; }
    public bool Spilled => FillPercent > maxPercentToConfirm;
    //True while the vessel is tipped far enough to pour, e.g. for CraftingAudio
    public bool IsPouring => IsRunning && tilt > pourThreshold;
    public override bool CanConfirm => FillPercent >= minPercentToConfirm && !Spilled;

    protected override void Awake()
    {
        base.Awake();

        if (pourVessel != null) restRotation = pourVessel.localRotation;
        if (moldFill != null) fullFillScale = moldFill.localScale;

        ResetVisuals();
        SetPropsVisible(false);
    }

    protected override void OnBegin()
    {
        FillPercent = 0f;
        tilt = 0f;

        SetPropsVisible(true);

        if (pourUI != null) pourUI.SetActive(true);
        if (progressBar != null)
        {
            progressBar.minValue = 0f;
            progressBar.maxValue = 100f;
            progressBar.interactable = false;
        }

        UpdateVisuals();
        UpdateUI();
    }

    protected override void OnEnd()
    {
        tilt = 0f;
        if (pourUI != null) pourUI.SetActive(false);
        ResetVisuals();
        SetPropsVisible(false);
    }

    private void SetPropsVisible(bool visible)
    {
        if (mold != null) mold.SetActive(visible);
        if (pourVessel != null) pourVessel.gameObject.SetActive(visible);
    }

    private void Update()
    {
        if (!IsRunning || Controls == null) return;

        float targetTilt = Controls.ClickTriggered ? 1f : 0f;
        tilt = Mathf.MoveTowards(tilt, targetTilt, tiltSpeed * Time.deltaTime);

        float flow = Mathf.InverseLerp(pourThreshold, 1f, tilt);
        if (flow > 0f)
        {
            FillPercent = Mathf.Min(FillPercent + fillPercentPerSecond * flow * Time.deltaTime, maxFillPercent);
        }

        UpdateVisuals();
        UpdateUI();
    }

    private void UpdateVisuals()
    {
        if (pourVessel != null)
        {
            pourVessel.localRotation = Quaternion.Slerp(restRotation, restRotation * Quaternion.Euler(pourTilt), tilt);
        }

        if (pourStream != null) pourStream.SetActive(tilt > pourThreshold);

        if (moldFill != null)
        {
            float fill = Mathf.Clamp01(FillPercent / 100f);
            moldFill.gameObject.SetActive(fill > 0f);
            moldFill.localScale = new Vector3(fullFillScale.x, fullFillScale.y * fill, fullFillScale.z);
        }

        if (spill != null) spill.SetActive(Spilled);
    }

    private void ResetVisuals()
    {
        if (pourVessel != null) pourVessel.localRotation = restRotation;
        if (pourStream != null) pourStream.SetActive(false);
        if (moldFill != null)
        {
            moldFill.localScale = fullFillScale;
            moldFill.gameObject.SetActive(false);
        }
        if (spill != null) spill.SetActive(false);
    }

    private void UpdateUI()
    {
        if (progressBar != null) progressBar.value = Mathf.Min(FillPercent, 100f);
        if (progressText != null) progressText.text = $"{Mathf.FloorToInt(FillPercent)}%";
    }
}
