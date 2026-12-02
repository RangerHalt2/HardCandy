using System.Collections;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public class TEMP_animation_trigger : MonoBehaviour, IInteractable
{
    private Animator animator;

    private static readonly int IsWalking = Animator.StringToHash("isWalking");
    private static readonly int IsSquating = Animator.StringToHash("isSquating");
    private static readonly int StartWalking = Animator.StringToHash("startWalking");
    private static readonly int StartSquating = Animator.StringToHash("startSquating");
    private static readonly int StartSurprise = Animator.StringToHash("startSurprise");

    private float timer = 0f;
    private float cooldown = 2f;

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        
    }

    public bool canInteract { get; set; } = true;
    public string[] denyText { get; set; }

    private int state = 0;

    public void Interact()
    {
        Debug.Log("TEMP ANIMATION - INTERACT CALLED");
        if (canInteract)
        {
            switch (state)
            {
                case 0:
                    TriggerWalk();
                    SetWalking(true);
                    state++;
                    break;
                case 1:
                    TriggerSquat();
                    SetSquating(true);
                    state--;
                    break;   
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (timer > 0) return;
        if (other.CompareTag("Player"))
        {
            Debug.Log("TEMP ANIMATION - OnTriggerEnterRegisterd CALLED: " + state);
            switch (state)
            {
                case 0:
                    StopAllCoroutines();
                    StartCoroutine(StopWalking());
                    state++;
                    break;
                case 1:
                    StopAllCoroutines();
                    StartCoroutine(StopSquating());
                    state++;
                    break;
                case 2:
                    StopAllCoroutines();
                    TriggerSurprise();
                    state = 0;
                    break;
            }
            timer = cooldown;
        }
    }

    private IEnumerator StopWalking()
    {
        SetWalking(true);
        TriggerWalk();
        yield return new WaitForSeconds(2f);
        SetWalking(false);
    }

    private IEnumerator StopSquating()
    {
        SetSquating(true);
        TriggerSquat();
        yield return new WaitForSeconds(5f);
        SetSquating(false);
    }

    private void Update()
    {
        timer -= Time.deltaTime;
    }

    #region getters/setters
    // Bools: stay true/false until you change them
    public void SetWalking(bool walking)
    {
        animator.SetBool(IsWalking, walking);
    }

    public void SetSquating(bool squating)
    {
        animator.SetBool(IsSquating, squating);
    }

    // Triggers: fire once, then reset themselves automatically
    public void TriggerWalk()
    {
        animator.SetTrigger(StartWalking);
    }

    public void TriggerSquat()
    {
        animator.SetTrigger(StartSquating);
    }

    public void TriggerSurprise()
    {
        animator.SetTrigger(StartSurprise);
    }

    // Reading a value back
    public bool IsCurrentlyWalking()
    {
        return animator.GetBool(IsWalking);
    }

    #endregion




}
