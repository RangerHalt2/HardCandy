using UnityEngine;

/// <summary>
/// Put this on the same GameObject as the Animator (Inmate1 (1)).
/// Sends the animation's root motion to the parent (Gus) so the collider moves too.
/// </summary>
[RequireComponent(typeof(Animator))]
public class RootMotionToParent : MonoBehaviour
{
    [Tooltip("Object to move. Leave empty to use the parent.")]
    public Transform target;

    [Tooltip("Ignore vertical root motion so he stays on the ground")]
    public bool ignoreVertical = true;

    private Animator animator;
    private Rigidbody targetBody;
    private Vector3 startLocalPosition;
    private Quaternion startLocalRotation;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (target == null) target = transform.parent;
        targetBody = target.GetComponent<Rigidbody>();

        // Remember the model's offset inside the parent (e.g. y = -1.092)
        startLocalPosition = transform.localPosition;
        startLocalRotation = transform.localRotation;
    }

    private void OnAnimatorMove()
    {
        Vector3 delta = animator.deltaPosition;
        if (ignoreVertical) delta.y = 0f;

        Vector3 newPosition = target.position + delta;
        Quaternion newRotation = target.rotation * animator.deltaRotation;

        if (targetBody != null && !targetBody.isKinematic)
        {
            targetBody.MovePosition(newPosition);
            targetBody.MoveRotation(newRotation);
        }
        else
        {
            target.SetPositionAndRotation(newPosition, newRotation);
        }

        // Keep the model at its original offset inside the parent
        transform.localPosition = startLocalPosition;
        transform.localRotation = startLocalRotation;
    }
}