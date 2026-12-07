using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Transform jumpVisual;
    [SerializeField] private float jumpHeight = 0.5f;
    [SerializeField, Min(0.01f)] private float jumpDuration = 0.35f;
    [SerializeField, Min(0.1f)] private float interactionRadius = 1.25f;

    private Rigidbody2D rb;
    private Inventory inventory;
    private Animator animator;
    private SpriteRenderer animatedRenderer;
    private SpriteRenderer jumpRenderer;
    private Vector2 moveInput;
    private bool isJumping;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        inventory = GetComponent<Inventory>();
        animator = GetComponent<Animator>();
        animatedRenderer = GetComponent<SpriteRenderer>();
        jumpRenderer = jumpVisual.GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        jumpRenderer.sprite = animatedRenderer.sprite;
    }

    private void FixedUpdate()
    {
        rb.velocity = moveInput * moveSpeed;
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();

        bool isWalking = moveInput.sqrMagnitude > 0.01f;

        animator.SetBool("isWalking", isWalking);
        animator.SetFloat("InputX", moveInput.x);
        animator.SetFloat("InputY", moveInput.y);

        if (isWalking)
        {
            animator.SetFloat("LastInputX", moveInput.x);
            animator.SetFloat("LastInputY", moveInput.y);
        }
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && !isJumping)
        {
            StartCoroutine(Jump());
        }
    }

    public void OnInteract(InputValue value)
    {
        if (!value.isPressed || inventory == null)
        {
            return;
        }

        Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(transform.position, interactionRadius);
        foreach (Collider2D nearbyCollider in nearbyColliders)
        {
            ItemPickup item = nearbyCollider.GetComponentInParent<ItemPickup>();
            if (item != null && item.TryPickup(inventory))
            {
                return;
            }
        }
    }

    private IEnumerator Jump()
    {
        isJumping = true;
        Vector3 startPosition = jumpVisual.localPosition;

        for (float elapsed = 0f; elapsed < jumpDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / jumpDuration;
            jumpVisual.localPosition = startPosition + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * jumpHeight);
            yield return null;
        }

        jumpVisual.localPosition = startPosition;
        isJumping = false;
    }
}
