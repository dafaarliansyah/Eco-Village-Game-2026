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
    private SpriteRenderer heldRenderer;
    private Vector2 moveInput;
    private bool isJumping;
    private bool pickingUp;
    private Collider2D pickupTarget;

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
        jumpRenderer.flipX = animatedRenderer.flipX;
        UpdateHeldItem();
    }

    private void UpdateHeldItem()
    {
        var id = inventory ? inventory.HeldItem : null;
        var sprite = id == null ? null : inventory.GetItemSprite(id);
        if (!sprite || pickingUp)
        {
            if (heldRenderer) heldRenderer.enabled = false;
            return;
        }

        if (!heldRenderer)
        {
            heldRenderer = new GameObject("Held Item").AddComponent<SpriteRenderer>();
            heldRenderer.transform.SetParent(transform, false);
            heldRenderer.sharedMaterial = animatedRenderer.sharedMaterial;
        }

        var body = jumpRenderer.enabled && jumpRenderer.gameObject.activeInHierarchy ? jumpRenderer : animatedRenderer;
        heldRenderer.enabled = body.enabled;
        heldRenderer.sortingLayerID = body.sortingLayerID;
        heldRenderer.sortingOrder = body.sortingOrder + 1;
        heldRenderer.sprite = sprite;
        var size = sprite.bounds.size;
        float scale = 2.25f / Mathf.Max(size.x, size.y);
        heldRenderer.transform.localScale = Vector3.one * scale;

        float x = animator.GetFloat("LastInputX");
        float y = animator.GetFloat("LastInputY");
        // The visible hand trails the torso in the side-facing sprites.
        bool sideways = Mathf.Abs(x) > .01f;
        float handX = sideways ? -Mathf.Sign(x) * .95f : (y > 0 ? 2.25f : -2.1f);
        var hand = new Vector3(handX, sideways ? -2.85f : -2.15f, 0f);
        heldRenderer.transform.localPosition = transform.InverseTransformPoint(body.transform.position)
            + hand - sprite.bounds.center * scale;
    }

    private void FixedUpdate()
    {
        rb.velocity = pickingUp ? Vector2.zero : moveInput * moveSpeed;
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();

        bool isWalking = moveInput.sqrMagnitude > 0.01f;

        animator.SetBool("isWalking", isWalking);
        animator.SetFloat("InputX", moveInput.x);
        animator.SetFloat("InputY", moveInput.y);

        if (isWalking && !pickingUp)
        {
            animator.SetFloat("LastInputX", moveInput.x);
            animator.SetFloat("LastInputY", moveInput.y);
        }
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && !isJumping && !pickingUp)
        {
            StartCoroutine(Jump());
        }
    }

    public void OnInteract(InputValue value)
    {
        if (!value.isPressed || !inventory || pickingUp || isJumping || Time.timeScale <= 0f)
        {
            return;
        }

        BeginPickup();
    }

    private Collider2D promptedTarget;

    public void SetPickupPrompt(Collider2D target)
    {
        promptedTarget = target;
    }

    private bool CanCollect(Collider2D target)
    {
        if (!target || !target.isActiveAndEnabled) return false;
        var item = target.GetComponentInParent<ItemPickup>();
        Vector2 origin = transform.position;
        return item && item.isActiveAndEnabled &&
               Vector2.Distance(origin, target.ClosestPoint(origin)) <= interactionRadius;
    }

    private void BeginPickup()
    {
        // Never switch to another item between rendering the prompt and pressing E.
        if (!CanCollect(promptedTarget)) return;
        pickupTarget = promptedTarget;
        promptedTarget = null;

        Vector2 delta = pickupTarget.bounds.center - transform.position;
        if (delta.sqrMagnitude < 0.0001f)
            delta = new Vector2(animator.GetFloat("LastInputX"), animator.GetFloat("LastInputY"));

        bool vertical = Mathf.Abs(delta.y) >= Mathf.Abs(delta.x);
        Vector2 facing = vertical
            ? (delta.y > 0 ? Vector2.up : Vector2.down)
            : (delta.x > 0 ? Vector2.right : Vector2.left);
        string state = vertical
            ? (delta.y > 0 ? "Pickup_Up" : "Pickup_Down")
            : (delta.x > 0 ? "Pickup_Right" : "Pickup_Left");
        pickingUp = true;
        rb.velocity = Vector2.zero;
        animator.SetFloat("LastInputX", facing.x);
        animator.SetFloat("LastInputY", facing.y);
        animator.Play(state, 0, 0f);
    }

    // Animation event when the hand reaches the ground.
    private void CollectPickup()
    {
        if (!pickingUp || !CanCollect(pickupTarget)) return;
        var item = pickupTarget.GetComponentInParent<ItemPickup>();
        pickupTarget = null;
        if (item && item.isActiveAndEnabled) item.TryPickup(inventory);
    }

    private void FinishPickup()
    {
        pickingUp = false;
        pickupTarget = null;
        animatedRenderer.flipX = false;
        if (moveInput.sqrMagnitude > 0.01f)
        {
            animator.SetFloat("LastInputX", moveInput.x);
            animator.SetFloat("LastInputY", moveInput.y);
        }
        animator.Play(moveInput.sqrMagnitude > 0.01f ? "Walk" : "Idle", 0, 0f);
    }

    private readonly System.Collections.Generic.List<Collider2D> nearby = new();

    public Collider2D FindPickup()
    {
        if (!inventory || pickingUp || isJumping) return null;
        Vector2 origin = transform.position;
        var filter = new ContactFilter2D().NoFilter();
        filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        Physics2D.OverlapCircle(origin, interactionRadius, filter, nearby);
        Collider2D nearest = null;
        float best = float.PositiveInfinity;
        foreach (var candidate in nearby)
        {
            var item = candidate.GetComponentInParent<ItemPickup>();
            if (!item || !item.isActiveAndEnabled) continue;
            float distance = ((Vector2)candidate.bounds.center - origin).sqrMagnitude;
            if (nearest && Mathf.Approximately(distance, best))
            {
                if (candidate != promptedTarget) continue;
            }
            else if (distance >= best) continue;
            nearest = candidate;
            best = distance;
        }
        return nearest;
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
