using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.6f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float jumpForce = 5.0f;

    [Header("Look Settings")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float lookSensitivity = 0.1f;
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Interaction Settings")]
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private LayerMask interactableMask;
    [SerializeField] private float interactCooldown = 0.5f;
    private bool canInteract = true;
    private bool interactFail = false;

    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;
    [SerializeField] private float crouchTransitionSpeed = 8f;

    [Header("Rock Throw Settings")]
    [Tooltip("Thrown when the held Throwable item has no projectile of its own")]
    [SerializeField] private Rock rockPrefab;
    [SerializeField] private float throwForce = 15f;
    [SerializeField] private float throwCooldown = 1f;
    private float nextThrowTime = 0f;
    private PlayerInventory inventory;

    [HideInInspector] public bool blockInputs = false;

    //Fired after something is thrown, e.g. for PlayerAudio
    public event System.Action Threw;

    public bool IsCrouching { get; private set; }

    private float standHeight;
    private float standCenterY;
    private float standCameraY;

    private CharacterController characterController;
    private InputHandler inputHandler;

    private Vector3 currentMovement;
    private float verticalVelocity;
    private float cameraPitch = 0f;
    

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        standHeight = characterController.height;
        standCenterY = characterController.center.y;
        if (cameraTransform != null) standCameraY = cameraTransform.localPosition.y;

        // Lock and hide cursor for standard first-person gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Start()
    {
        // InputHandler is a singleton on its own object, grab it here so its Awake has already run
        inputHandler = InputHandler.Instance;
    }

    private void Update()
    {
        if (inputHandler == null) return;

        HandleCrouch();
        HandleMovement();
        HandleRotation();
        if (inputHandler.InteractTriggered && !blockInputs)
        {
            Interact();
        }
        if (inputHandler.ThrowPressedThisFrame && !blockInputs)
        {
            ThrowHeldItem();
        }
    }

    private void HandleCrouch()
    {
        bool wantsCrouch = inputHandler.CrouchHeld && !blockInputs;

        //Only stand back up if nothing is above our head
        if (!wantsCrouch && IsCrouching && !HasHeadroom()) wantsCrouch = true;
        IsCrouching = wantsCrouch;

        //Shrink the capsule from the top so the feet stay on the floor, and move the camera down with it
        float targetHeight = IsCrouching ? crouchHeight : standHeight;
        float height = Mathf.MoveTowards(characterController.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        float heightLost = standHeight - height;

        characterController.height = height;
        characterController.center = new Vector3(characterController.center.x, standCenterY - heightLost / 2f, characterController.center.z);

        if (cameraTransform != null)
        {
            Vector3 camPos = cameraTransform.localPosition;
            camPos.y = standCameraY - heightLost;
            cameraTransform.localPosition = camPos;
        }
    }

    private bool HasHeadroom()
    {
        float radius = characterController.radius * 0.9f;
        Vector3 top = transform.position + characterController.center + Vector3.up * (characterController.height / 2f - radius);
        float distance = standHeight - characterController.height;
        return !Physics.SphereCast(top, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
    }

    //World positions guards raycast to: hips, chest and head. Worked out from the capsule so they move down when crouching and never go below the floor
    public Vector3[] GetDetectionPoints()
    {
        float height = characterController.height;
        Vector3 bottom = transform.position + characterController.center - Vector3.up * (height / 2f);
        return new Vector3[]
        {
            bottom + Vector3.up * height * 0.3f,  // hips
            bottom + Vector3.up * height * 0.6f,  // chest
            bottom + Vector3.up * height * 0.9f,  // head
        };
    }

    private void ThrowHeldItem()
    {
        if (Time.time < nextThrowTime) return;

        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory == null) return;

        int slot = inventory.selectedInventorySlot;
        GameObject heldItem = inventory.GetItem(slot);
        if (heldItem == null) return;

        Throwable throwable = heldItem.GetComponent<Throwable>();
        if (throwable == null) return;

        Rock projectile = throwable.ProjectilePrefab != null ? throwable.ProjectilePrefab : rockPrefab;
        if (projectile == null) return;

        nextThrowTime = Time.time + throwCooldown;

        Transform cam = cameraTransform != null ? cameraTransform : Camera.main.transform;
        Rock rock = Instantiate(projectile, cam.position + cam.forward * 0.6f, Quaternion.identity);
        rock.Throw(cam.forward * throwForce, characterController);
        Threw?.Invoke();

        if (throwable.ConsumeOnThrow)
        {
            inventory.RemoveItemFromSlot(slot);
            Destroy(heldItem);
        }
    }

    private void HandleMovement()
    {
        if (blockInputs) return;
        // 1. Calculate target speed based on sprint state
        float speed = walkSpeed;
        if (IsCrouching) speed *= crouchSpeedMultiplier;
        else if (inputHandler.Is_Sprinting) speed *= sprintMultiplier;

        // 2. Map input to local horizontal movement and convert to world space
        Vector3 inputDirection = new Vector3(inputHandler.MoveInput.x, 0f, inputHandler.MoveInput.y);
        Vector3 worldDirection = transform.TransformDirection(inputDirection);

        if (worldDirection.sqrMagnitude > 1f)
        {
            worldDirection.Normalize();
        }

        currentMovement.x = worldDirection.x * speed;
        currentMovement.z = worldDirection.z * speed;

        HandleJumping();
        currentMovement.y = verticalVelocity;

        // 4. Move controller
        characterController.Move(currentMovement * Time.deltaTime);
    }

    void HandleJumping()
    {
        if (blockInputs) return;
        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (inputHandler.JumpTriggered)
            {
                verticalVelocity = jumpForce;
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void HandleRotation()
    {
        if (blockInputs) return;
        Vector2 look = inputHandler.LookInput * lookSensitivity;

        // Horizontal rotation: Rotate the player body left/right (Yaw)
        transform.Rotate(Vector3.up * look.x);

        // Vertical rotation: Tilt the camera up/down (Pitch) with clamping
        cameraPitch -= look.y;
        cameraPitch = Mathf.Clamp(cameraPitch, -maxLookAngle, maxLookAngle);

        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
        }
    }

    private void Interact()
    {
        if (!canInteract) return;

        canInteract = false;

        Transform cam = cameraTransform != null ? cameraTransform : (Camera.main != null ? Camera.main.transform : null);
        if (cam == null)
        {
            Debug.LogWarning("No main camera found for interaction!");
            return;
        }

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableMask, QueryTriggerInteraction.Ignore))
        {
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                if (interactable.canInteract)
                {
                    interactable.Interact();
                }
                else
                {
                    if (interactable.denyText != null && interactable.denyText.Length > 0)
                    {
                        Debug.Log(interactable.denyText[0]);
                    }
                }
            }
        }
            StartCoroutine(InteractionCooldown());
    }

    private IEnumerator InteractionCooldown()
    {
        yield return new WaitForSeconds(interactCooldown);
        canInteract = true;
    }
}