using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//One per scene. Plays a hover and click sound for every interactable button, toggle, slider etc. under the mouse, on any
//canvas, including ones spawned at runtime, so nothing has to be wired button by button
public class UISounds : MonoBehaviour
{
    [SerializeField] private SoundCue hover = new SoundCue();
    [SerializeField] private SoundCue click = new SoundCue();

    private AudioSource source;
    private readonly List<RaycastResult> results = new List<RaycastResult>();
    private Selectable lastHovered;

    private void Awake()
    {
        source = SoundCue.GetOrAddSource(gameObject, 0f);
        source.ignoreListenerPause = true;
    }

    private void Update()
    {
        Selectable hovered = FindHoveredSelectable();

        if (hovered != null && hovered != lastHovered) hover.Play(source);
        lastHovered = hovered;

        if (hovered != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) click.Play(source);
    }

    private Selectable FindHoveredSelectable()
    {
        //Locked cursor means the player is looking around, not using UI
        if (Cursor.lockState == CursorLockMode.Locked || Mouse.current == null || EventSystem.current == null) return null;

        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        results.Clear();
        EventSystem.current.RaycastAll(pointer, results);
        if (results.Count == 0) return null;

        //Only the top-most thing counts, so a panel in front of a button blocks it
        Selectable selectable = results[0].gameObject.GetComponentInParent<Selectable>();
        return selectable != null && selectable.IsInteractable() ? selectable : null;
    }
}
