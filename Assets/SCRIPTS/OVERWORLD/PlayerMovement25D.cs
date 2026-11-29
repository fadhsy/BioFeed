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

    private Rigidbody rb;
    private Transform camTransform;
    private Vector2 moveInput;
    private Vector2 virtualJoystickInput;
    private bool isFacingBack = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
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
        // Tentukan hadap depan-serong atau belakang-serong (untuk 2 set animasi)
        if (moveInput.y > 0.1f) isFacingBack = true;
        else if (moveInput.y < -0.1f) isFacingBack = false;

        // Balik sprite secara horizontal (flipX) saat bergerak ke kiri/kanan layar
        if (spriteRenderer != null)
        {
            if (moveInput.x < -0.05f) spriteRenderer.flipX = true;
            else if (moveInput.x > 0.05f) spriteRenderer.flipX = false;
        }

        // Kirim parameter ke Animator jika komponen Animator sudah terpasang
        if (animator != null)
        {
            animator.SetFloat("Speed", moveInput.magnitude);
            animator.SetBool("IsBack", isFacingBack);
        }
    }

    // Dipanggil oleh UI Virtual Joystick saat berjalan di smartphone Android
    public void SetVirtualInput(Vector2 input)
    {
        virtualJoystickInput = input;
    }
}