using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed;
    public float runSpeed;
    public float rotationSpeed;

    [Header("Animation Speed Multiplier")]
    public float trolleyRunAnimMultiplier;

    [Header("Gravity")]
    public float gravity;

    [Header("Audio")]
    public AudioSource stepAudio;

    [Header("VFX")]
    public ParticleSystem runVfx;

    [Header("Mobile Controls")]
    public VirtualJoystick joystick;
    [Range(0.1f, 1f)] public float joystickRunThreshold = 0.75f;

    [HideInInspector] public bool canMove = true;

    private CharacterController controller;
    private Animator anim;
    private float verticalVelocity = 0f;

    private bool hasMovedForTutorial = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        if (runVfx != null) runVfx.Stop();
    }

    void Update()
    {
        float horizontal = 0f;
        float vertical = 0f;
        bool isRunning = false;

        if (canMove)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;

                isRunning = Keyboard.current.shiftKey.isPressed;
            }

            if (joystick != null && joystick.Direction.sqrMagnitude > 0.001f)
            {
                horizontal += joystick.Horizontal;
                vertical += joystick.Vertical;
                if (joystick.Direction.magnitude >= joystickRunThreshold)
                    isRunning = true;
            }
        }

        Vector3 moveDirection = new Vector3(horizontal, 0f, vertical).normalized;
        float upgradeMult = PoskoUpgradeSystem.Instance != null ? PoskoUpgradeSystem.Instance.GetShopMoveSpeedMultiplier() : 1f;
        float currentSpeed = (isRunning ? runSpeed : walkSpeed) * upgradeMult;

        if (controller.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalMove = new Vector3(moveDirection.x * currentSpeed, verticalVelocity, moveDirection.z * currentSpeed);
        controller.Move(finalMove * Time.deltaTime);

        if (moveDirection != Vector3.zero)
        {
            if (!hasMovedForTutorial && TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.MovePlayer))
            {
                hasMovedForTutorial = true;
                TutorialManager.Instance.NextStep();
            }

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (anim != null)
        {
            bool isMoving = moveDirection != Vector3.zero;
            
            float animSpeedValue = 0f;
            if (isMoving) animSpeedValue = isRunning ? 2f : 1f;
            anim.SetFloat("Speed", animSpeedValue);
            
            float targetMult = (isMoving && isRunning) ? trolleyRunAnimMultiplier : 1f;
            anim.SetFloat("AnimSpeedMult", targetMult);
        }

        if (stepAudio != null)
        {
            if (moveDirection != Vector3.zero && controller.isGrounded && canMove)
            {
                if (!stepAudio.isPlaying) stepAudio.Play();
            }
            else
            {
                if (stepAudio.isPlaying) stepAudio.Stop();
            }
        }

        if (runVfx != null)
        {
            if (moveDirection != Vector3.zero && isRunning && controller.isGrounded && canMove)
            {
                if (!runVfx.isPlaying) runVfx.Play();
            }
            else
            {
                if (runVfx.isPlaying) runVfx.Stop();
            }
        }
    }
}