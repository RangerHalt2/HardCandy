using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ZoneDisplayUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Shows the zone's name, e.g. Kitchen")]
    [SerializeField] private TextMeshProUGUI zoneNameLabel;
    [Tooltip("Shows the zone's security level, e.g. Restricted")]
    [SerializeField] private TextMeshProUGUI securityLevelLabel;
    [Tooltip("Optional image tinted with the security level's colour, e.g. a stripe or icon")]
    [SerializeField] private Graphic accent;

    [Header("Text")]
    [Tooltip("{0} = zone name")]
    [SerializeField] private string zoneNameFormat = "{0}";
    [Tooltip("{0} = security level name")]
    [SerializeField] private string securityLevelFormat = "{0}";

    [Header("Outside Any Zone")]
    [SerializeField] private string outsideZoneName = "Hallway";
    [SerializeField] private string outsideLevelName = "Unrestricted";
    [SerializeField] private Color outsideColor = new Color(0.2f, 0.85f, 0.3f, 1f);

    [Header("Colour")]
    [Tooltip("Ticked parts are tinted with the Security Level's Debug Zone Color")]
    [SerializeField] private bool tintZoneName = false;
    [SerializeField] private bool tintSecurityLevel = true;

    [Header("Visibility")]
    [Tooltip("Seconds the display stays visible after entering a new zone. 0 = always visible")]
    [Min(0f)] [SerializeField] private float hideAfterSeconds = 0f;
    [Tooltip("Seconds the display takes to fade out once Hide After Seconds has passed")]
    [Min(0f)] [SerializeField] private float fadeDuration = 0.5f;
    [Tooltip("Keep the display visible while the player is in a zone that isn't safe, even if Hide After Seconds is set")]
    [SerializeField] private bool alwaysShowWhenUnsafe = true;

    private CanvasGroup canvasGroup;
    private PrisonZone lastZone;
    private SecurityLevel lastLevel;
    private bool initialized;
    private float shownAt;

    private void Awake()
    {
        if (hideAfterSeconds > 0f)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        initialized = false;
    }

    private void Update()
    {
        PrisonZone zone = PrisonZone.CurrentPlayerZone;
        SecurityLevel level = zone != null ? zone.SecurityLevel : null;

        if (!initialized || zone != lastZone || level != lastLevel)
        {
            initialized = true;
            lastZone = zone;
            lastLevel = level;
            shownAt = Time.unscaledTime;
            Refresh(zone, level);
        }

        UpdateFade(level);
    }

    private void Refresh(PrisonZone zone, SecurityLevel level)
    {
        string zoneName = zone != null ? zone.ZoneName : outsideZoneName;
        string levelName = level != null ? level.LevelName : outsideLevelName;
        Color color = level != null ? level.DebugZoneColor : outsideColor;

        if (zoneNameLabel != null)
        {
            zoneNameLabel.text = string.Format(zoneNameFormat, zoneName);
            if (tintZoneName) zoneNameLabel.color = color;
        }

        if (securityLevelLabel != null)
        {
            securityLevelLabel.text = string.Format(securityLevelFormat, levelName);
            if (tintSecurityLevel) securityLevelLabel.color = color;
        }

        if (accent != null) accent.color = color;
    }

    private void UpdateFade(SecurityLevel level)
    {
        if (canvasGroup == null) return;

        bool unsafeZone = level != null && !level.IsSafeZone;
        float alpha = 1f;

        if (hideAfterSeconds > 0f && !(alwaysShowWhenUnsafe && unsafeZone))
        {
            float pastHide = Time.unscaledTime - shownAt - hideAfterSeconds;
            if (pastHide > 0f) alpha = fadeDuration > 0f ? 1f - Mathf.Clamp01(pastHide / fadeDuration) : 0f;
        }

        canvasGroup.alpha = alpha;
    }
}
