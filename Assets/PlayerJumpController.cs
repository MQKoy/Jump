using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerJumpController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;

    [SerializeField] private float tapHeight = 3f;
    [SerializeField] private float holdHeight = 5f;
    [SerializeField] private float timeToApex = 0.5f;
    [SerializeField] private float releaseCut = 5f;


    [SerializeField] private float doubleJumpHeight = 3f;
    [SerializeField] private int extraJumps = 1;

    [SerializeField] private float fallMultiplier = 1.5f;
    [SerializeField] private float maxFallSpeed = 20f;

    [SerializeField] private LayerMask solidLayers = ~0;
    [SerializeField] private float checkDistance = 0.03f;

    private Rigidbody2D rb;
    private BoxCollider2D box;
    private SpriteRenderer sprite;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    private float moveInput;
    private bool jumpQueued;
    private bool jumpHeld;
    private bool flipQueued;

    private float up = 1f;
    private float verticalSpeed;
    private float riseGravity;
    private bool canCut;
    private bool grounded;
    private int jumpsLeft;
    private float takeoffY;
    private float groundY;
    private float jumpPeak;
    private float totalPeak;

    private float BaseGravity => 2f * holdHeight / (timeToApex * timeToApex);
    private float FallGravity => BaseGravity * fallMultiplier;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        sprite = GetComponent<SpriteRenderer>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;    
        rb.linearDamping = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        box.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };

        riseGravity = BaseGravity;
        groundY = rb.position.y;

        if (sprite != null) sprite.color = Color.cyan;
    }

    private void OnValidate()
    {
        holdHeight = Mathf.Max(0.1f, holdHeight);
        tapHeight = Mathf.Clamp(tapHeight, 0.1f, holdHeight);
        doubleJumpHeight = Mathf.Max(0.1f, doubleJumpHeight);
        timeToApex = Mathf.Max(0.1f, timeToApex);
        releaseCut = Mathf.Max(1f, releaseCut);
        fallMultiplier = Mathf.Max(0.1f, fallMultiplier);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        moveInput = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput += 1f;

        if (kb.spaceKey.wasPressedThisFrame) jumpQueued = true;
        jumpHeld = kb.spaceKey.isPressed;

        if (kb.gKey.wasPressedThisFrame) flipQueued = true;

        if (kb.leftBracketKey.wasPressedThisFrame)
            doubleJumpHeight = Mathf.Max(0.5f, doubleJumpHeight - 0.5f);
        if (kb.rightBracketKey.wasPressedThisFrame)
            doubleJumpHeight += 0.5f;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (flipQueued) FlipGravity();

        CheckSurfaces();
        TrackHeight();

        if (jumpQueued) TryJump();

        if (canCut && !jumpHeld && verticalSpeed > 0f) CutJump();

        float displacement = Integrate(dt);
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, up * displacement / dt);

        jumpQueued = false;
        flipQueued = false;
    }

    private void CheckSurfaces()
    {
        grounded = verticalSpeed <= 0f && Touching(-up);

        if (grounded)
        {
            verticalSpeed = 0f;
            canCut = false;
            jumpsLeft = extraJumps;
            groundY = rb.position.y;
        }
        else if (verticalSpeed > 0f && Touching(up))
        {
            verticalSpeed = 0f;
            canCut = false;
        }
    }

    private bool Touching(float worldY)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(solidLayers);

        int count = box.Cast(new Vector2(0f, worldY), filter, hits, checkDistance);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].normal.y * -worldY > 0.7f) return true;
        }
        return false;
    }

    private void TryJump()
    {
        if (grounded)
        {
            StartJump(holdHeight);
            canCut = true;
            totalPeak = 0f;
        }
        else if (jumpsLeft > 0)
        {
            jumpsLeft--;
            StartJump(doubleJumpHeight);
            canCut = false;
        }
    }

    private void StartJump(float height)
    {
        riseGravity = BaseGravity;
        verticalSpeed = Mathf.Sqrt(2f * riseGravity * height);
        takeoffY = rb.position.y;
        jumpPeak = 0f;
        grounded = false;
    }

    private void CutJump()
    {
        float risen = (rb.position.y - takeoffY) * up;

        float apex = Mathf.Max(tapHeight, risen + (holdHeight - risen) / releaseCut);
        float remaining = Mathf.Max(0.001f, apex - risen);

        riseGravity = verticalSpeed * verticalSpeed / (2f * remaining);
        canCut = false;
    }

    private float Integrate(float dt)
    {
        if (grounded) return -0.5f * dt;

        float oldSpeed = verticalSpeed;

        if (oldSpeed > 0f)
        {
            float newSpeed = oldSpeed - riseGravity * dt;

            if (newSpeed <= 0f)
            {
                verticalSpeed = 0f;
                canCut = false;
                return oldSpeed * oldSpeed / (2f * riseGravity);
            }

            verticalSpeed = newSpeed;
        }
        else
        {
            verticalSpeed = Mathf.Max(oldSpeed - FallGravity * dt, -maxFallSpeed);
        }

        return (oldSpeed + verticalSpeed) * 0.5f * dt;
    }

    private void FlipGravity()
    {
        up = -up;
        verticalSpeed = -verticalSpeed;
        riseGravity = FallGravity;
        canCut = false;
        grounded = false;
        takeoffY = groundY = rb.position.y;
        jumpPeak = totalPeak = 0f;

        if (sprite != null)
        {
            sprite.flipY = up < 0f;
            sprite.color = up < 0f ? Color.magenta : Color.cyan;
        }
    }

    private void TrackHeight()
    {
        if (grounded) return;
        jumpPeak = Mathf.Max(jumpPeak, (rb.position.y - takeoffY) * up);
        totalPeak = Mathf.Max(totalPeak, (rb.position.y - groundY) * up);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 300, 150), "Jump Debug");
        GUI.Label(new Rect(20, 35, 290, 20), "Move: A/D   Jump: Space   Gravity: G");
        GUI.Label(new Rect(20, 55, 290, 20), $"Double jump apex: {doubleJumpHeight:F1} m   ( [ and ] )");
        GUI.Label(new Rect(20, 75, 290, 20), $"This jump apex: {jumpPeak:F2} m");
        GUI.Label(new Rect(20, 95, 290, 20), $"Highest from ground: {totalPeak:F2} m");
        GUI.Label(new Rect(20, 115, 290, 20), $"Air jumps left: {jumpsLeft}");
        GUI.Label(new Rect(20, 135, 290, 20), $"Gravity: {(up > 0f ? "Normal" : "Flipped")}");
    }
}
