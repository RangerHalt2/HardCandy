using TMPro;
using UnityEngine;

public class TrespassWarningUI : MonoBehaviour
{
    [Tooltip("Shown only while a warning is running. Use a child object, not the object this script is on, so the script keeps running")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI warningText;

    [Tooltip("{0} is replaced with the whole seconds left")]
    [SerializeField] [TextArea] private string messageFormat = "You're not supposed to be here!\nLeave the area: {0}";

    [Header("Colours")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color urgentColor = Color.red;
    [SerializeField] private float urgentBelowSeconds = 10f;

    private TrespassWarning warning;
    private int lastShownSeconds = -1;

    private void OnEnable()
    {
        warning = TrespassWarning.Instance;
        warning.Started += HandleStarted;
        warning.Ended += HandleEnded;

        lastShownSeconds = -1;
        SetVisible(warning.IsActive);
        UpdateText();
    }

    private void OnDisable()
    {
        if (warning == null) return;

        warning.Started -= HandleStarted;
        warning.Ended -= HandleEnded;
    }

    private void Update()
    {
        UpdateText();
    }

    private void UpdateText()
    {
        if (warning == null || !warning.IsActive || warningText == null) return;

        int seconds = Mathf.CeilToInt(warning.RemainingSeconds);
        if (seconds == lastShownSeconds) return;
        lastShownSeconds = seconds;

        warningText.text = string.Format(messageFormat, seconds);
        warningText.color = seconds <= urgentBelowSeconds ? urgentColor : normalColor;
    }

    private void HandleStarted(float duration)
    {
        lastShownSeconds = -1;
        SetVisible(true);
        UpdateText();
    }

    private void HandleEnded(bool expired)
    {
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (panel != null && panel != gameObject) panel.SetActive(visible);
        else if (warningText != null) warningText.enabled = visible;
    }
}
