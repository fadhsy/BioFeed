using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement25D : MonoBehaviour
{
    [Header("Pengaturan Pergerakan")]
    [SerializeField] private float moveSpeed = 5.5f;

    [Header("Referensi Visual & Animasi")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private float diagonalIdleGrace = 0.09f;

    private static readonly int DirXHash = Animator.StringToHash("DirX");
    private static readonly int DirYHash = Animator.StringToHash("DirY");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private Rigidbody rb;
    private Transform camTransform;
    private Vector2 moveInput;
    private Vector2 virtualJoystickInput;
    private Vector2 lastFacingDirection = new Vector2(0f, -1f);
    private Vector2 lastDiagonalDirection;
    private float lastDiagonalTime = -10f;
    private bool wasMoving = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    private void Start()
    {
        if (DifficultyContext.HasReturnPosition)
        {
            transform.position = DifficultyContext.OverworldReturnPosition;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
            }
            DifficultyContext.ClearReturnPosition();
        }
    }

    private void Update()
    {
        ReadMovementInput();
        UpdateVisualDirection();
    }

    private void FixedUpdate()
    {
        ApplyIsometricMovement();
    }

    private void ReadMovementInput()
    {
        Vector2 keyboardInput = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            float x = 0f;
            float y = 0f;

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;

            keyboardInput = new Vector2(x, y);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        keyboardInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif

        // Gabungkan input keyboard dengan virtual joystick (jika dimainkan di Android)
        Vector2 combined = keyboardInput + virtualJoystickInput;
        moveInput = combined.sqrMagnitude > 1f ? combined.normalized : combined;
    }

    private void ApplyIsometricMovement()
    {
        Vector3 moveDirection;

        if (camTransform != null)
        {
            // Proyeksikan arah depan & kanan kamera ke bidang datar lantai (XZ)
            Vector3 camForward = Vector3.ProjectOnPlane(camTransform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(camTransform.right, Vector3.up).normalized;

            moveDirection = (camForward * moveInput.y + camRight * moveInput.x);
            if (moveDirection.sqrMagnitude > 1f) moveDirection.Normalize();
        }
        else
        {
            moveDirection = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        }

        // Pertahankan kecepatan vertikal (Y) dari gravitasi Rigidbody
        Vector3 targetVelocity = moveDirection * moveSpeed;
        targetVelocity.y = rb.linearVelocity.y;
        rb.linearVelocity = targetVelocity;
    }

    private void UpdateVisualDirection()
    {
        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        if (isMoving)
        {
            Vector2 snappedDir = SnapTo8Directions(moveInput);
            if (Mathf.Abs(snappedDir.x) > 0.1f && Mathf.Abs(snappedDir.y) > 0.1f)
            {
                lastDiagonalDirection = snappedDir;
                lastDiagonalTime = Time.time;
            }
            lastFacingDirection = snappedDir;
        }
        else if (wasMoving && Time.time - lastDiagonalTime <= diagonalIdleGrace)
        {
            // Pertahankan arah diagonal bila kedua tombol serong dilepas berselisih beberapa frame
            if (Vector2.Dot(lastFacingDirection, lastDiagonalDirection) > 0.5f)
            {
                lastFacingDirection = lastDiagonalDirection;
            }
        }

        wasMoving = isMoving;

        // Kirim arah 8-penjuru & kecepatan ke Animator (Blend Tree mengurus sprite & flipX tiap arah)
        if (animator != null)
        {
            animator.SetFloat(DirXHash, lastFacingDirection.x);
            animator.SetFloat(DirYHash, lastFacingDirection.y);
            animator.SetFloat(SpeedHash, moveInput.magnitude);
        }
        else if (spriteRenderer != null)
        {
            if (lastFacingDirection.x < -0.05f) spriteRenderer.flipX = true;
            else if (lastFacingDirection.x > 0.05f) spriteRenderer.flipX = false;
        }
    }

    private static Vector2 SnapTo8Directions(Vector2 input)
    {
        float angle = Mathf.Atan2(input.y, input.x);
        float octant = Mathf.Round(angle / (Mathf.PI * 0.25f));
        float snappedAngle = octant * (Mathf.PI * 0.25f);

        float x = Mathf.Cos(snappedAngle);
        float y = Mathf.Sin(snappedAngle);
        if (Mathf.Abs(x) < 0.01f) x = 0f;
        if (Mathf.Abs(y) < 0.01f) y = 0f;

        return new Vector2(x, y).normalized;
    }

    // Dipanggil oleh UI Virtual Joystick saat berjalan di smartphone Android
    public void SetVirtualInput(Vector2 input)
    {
        virtualJoystickInput = input;
    }
}