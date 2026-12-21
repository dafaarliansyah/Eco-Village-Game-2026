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
    private Sprite handFrame;
    private Vector3 grip;
    private Vector2 moveInput;
    private bool isJumping;
    private bool pickingUp;
    private Collider2D pickupTarget;
    private SortingStation station;
    public Vector3? BinTarget => station?.Center;
    private bool sortingPrompt;
    public TreeMission Trees { get; private set; }
    public VillageDialogue Dialogue { get; private set; }
    public bool Talking => Dialogue && Dialogue.Talking;
    public bool CanInteract => !VillageFade.Busy && !Talking && !isJumping && !pickingUp && Time.timeScale > 0;
    public bool NearSortingStation => !pickingUp && !isJumping && Time.timeScale > 0f &&
        station != null && station.InRange(transform.position, interactionRadius);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        inventory = GetComponent<Inventory>();
        Trees = GetComponent<TreeMission>();
        Dialogue = GetComponent<VillageDialogue>();
        if (Dialogue && gameObject.scene.name == "Scene1") gameObject.AddComponent<VillageSave>();
        animator = GetComponent<Animator>();
        animatedRenderer = GetComponent<SpriteRenderer>();
        jumpRenderer = jumpVisual.GetComponent<SpriteRenderer>();
        station = new SortingStation(GameObject.Find("WalkInFront")?.GetComponent<UnityEngine.Tilemaps.Tilemap>());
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

        if (handFrame != body.sprite)
        {
            handFrame = body.sprite;
            grip = GripForFrame(handFrame.name);
        }
        var hand = grip;
        if (body.flipX) hand.x = -hand.x;
        // Anchor the top of the held sprite just inside the palm.
        hand.y -= size.y * scale * .20f;
        heldRenderer.transform.localPosition = transform.InverseTransformPoint(body.transform.position)
            + hand - sprite.bounds.center * scale;
    }

    // Palm positions relative to the aligned character pivot, in 16 PPU pixels.
    private static Vector3 GripForFrame(string frame)
    {
        Vector2 pixels = frame switch
        {
            "WalkDown_1" => new Vector2(-24, -35),
            "WalkDown_2" => new Vector2(-24, -37),
            "WalkDown_3" => new Vector2(-26, -39),
            "Pickup_Up_0" => new Vector2(28, -39),
            "WalkUp_1" or "WalkUp_2" => new Vector2(26, -34),
            "WalkUp_0" or "WalkUp_3" or "WalkUp_4" => new Vector2(27, -31),
            "WalkLeft_1" => new Vector2(22, -43),
            "WalkLeft_2" => new Vector2(18, -43),
            "WalkLeft_0" or "WalkLeft_3" or "WalkLeft_4" or "ANIMASI JALAN UPDATE1_0" => new Vector2(15, -46),
            "WalkRight_1" => new Vector2(-13, -43),
            "WalkRight_0" or "WalkRight_2" or "WalkRight_3" => new Vector2(-16, -47),
            _ => new Vector2(-25, -43)
        };
        return pixels / 16f;
    }

    Vector2 previousFoot;
    float walked;
    private void FixedUpdate()
    {
        float distance = Vector2.Distance(previousFoot, rb.position);
        previousFoot = rb.position;
        if (isJumping || pickingUp || Talking || moveInput.sqrMagnitude < .01f || distance > .5f)
            walked = 0;
        else
        {
            walked += distance;
            if (walked >= 1.25f)
            {
                walked -= 1.25f;
                VillageAudio.Play(VillageAudio.Cue.Step);
            }
        }
        rb.velocity = pickingUp || VillageFade.Busy ? Vector2.zero : moveInput * moveSpeed;
    }

    public void OnMove(InputValue value)
    {
        if (Talking) return;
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
        if (value.isPressed && CanInteract)
        {
            StartCoroutine(Jump());
        }
    }

    public void OnInteract(InputValue value)
    {
        if (VillageFade.Busy || !value.isPressed || !inventory || pickingUp || isJumping || Time.timeScale <= 0f)
        {
            return;
        }

        if (Talking) { Dialogue.Advance(); return; }
        var npc = Dialogue ? Dialogue.Nearby() : null;
        if (!promptedTarget && npc)
        {
            moveInput = Vector2.zero;
            rb.velocity = Vector2.zero;
            animator.SetBool("isWalking", false);
            Dialogue.Talk(npc);
            return;
        }
        if (!promptedTarget && Trees && Trees.NearField)
        {
            if (Trees.NearField && Trees.CanPlant)
            {
                moveInput = Vector2.zero;
                rb.velocity = Vector2.zero;
                animator.SetBool("isWalking", false);
            }
            Trees.Interact();
            return;
        }
        if (sortingPrompt && NearSortingStation)
        {
            if (inventory.WasteCount < inventory.SortingMinimum || (Dialogue && !Dialogue.CanSort)) return;
            sortingPrompt = false;
            moveInput = Vector2.zero;
            rb.velocity = Vector2.zero;
            animator.SetBool("isWalking", false);
            SortingStation.Enter(gameObject.scene);
            return;
        }
        BeginPickup();
    }

    private Collider2D promptedTarget;

    public void SetPickupPrompt(Collider2D target, bool sorting = false)
    {
        promptedTarget = target;
        sortingPrompt = sorting;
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
        if (!inventory || !CanInteract) return null;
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
