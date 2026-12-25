using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the player with WASD / arrow keys relative to the camera.
/// Topics: Transformations (quaternion rotation, Time.deltaTime),
///         Animation (feeds the "Speed" parameter of the Animator blend tree),
///         Interaction (Input System), Physics (pushes rigidbodies).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Physics")]
    [Tooltip("How hard the player pushes crates and barrels.")]
    [SerializeField] private float pushPower = 2f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;

    private CharacterController controller;
    private float verticalVelocity;

    // Hashing the parameter name once is faster than passing a string every frame.
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        // Do not move while the menu, pause screen or win screen is open.
        bool canPlay = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        Vector2 input = canPlay ? ReadMoveInput() : Vector2.zero;
        bool running = canPlay && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        // 1) Turn the 2D input into a 3D direction relative to the camera.
        Vector3 moveDirection = CameraRelative(input);

        // 2) Rotate smoothly towards the movement direction using quaternions.
        //    Slerp = spherical interpolation, it always takes the shortest path and never gimbal-locks.
        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        // 3) Simple gravity so the player stays on the ground.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // 4) Move. Multiplying by Time.deltaTime makes speed independent of the frame rate.
        float speed = running ? runSpeed : walkSpeed;
        Vector3 velocity = moveDirection * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // 5) Animator blend tree: 0 = idle, 0.5 = walk, 1 = run.
        if (animator != null)
        {
            float blend = moveDirection.magnitude * (running ? 1f : 0.5f);
            animator.SetFloat(SpeedHash, blend, 0.1f, Time.deltaTime);
        }
    }

    private static Vector2 ReadMoveInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    input.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  input.y -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  input.x -= 1f;
        return Vector2.ClampMagnitude(input, 1f);
    }

    private Vector3 CameraRelative(Vector2 input)
    {
        if (cameraTransform == null) return new Vector3(input.x, 0f, input.y);

        // Flatten the camera's forward vector onto the ground plane.
        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        // In the top-down (orthographic) view the camera looks straight down,
        // so "forward" is zero - use the camera's up vector instead.
        if (forward.sqrMagnitude < 0.01f) forward = cameraTransform.up;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward); // perpendicular to forward on the ground
        return forward * input.y + right * input.x;
    }

    // Called by the CharacterController when it bumps into a collider.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return; // do not push objects we are standing on

        Vector3 pushDirection = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        body.linearVelocity = pushDirection * pushPower;
    }
}
