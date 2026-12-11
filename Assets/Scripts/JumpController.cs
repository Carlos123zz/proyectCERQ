using UnityEngine;

using UnityEngine.Events;

public class JumpController : MonoBehaviour

{

    [SerializeField]

    private InputController inputController;

    [SerializeField]

    private CharacterController characterController;

    [SerializeField]

    private UnityEvent onJump;

    [SerializeField]

    private float jmpVelocity = 8f;

    [SerializeField]

    private float gravity = -15f;

    private float verticalVelocity;

    public float VerticalVelocity => verticalVelocity;

    private bool hasGravity = true;

    public bool HasGravity
    {
        set
        {
            hasGravity = value;
            if (!hasGravity)
            {
                verticalVelocity = 0f;
            }
        }
    }

    void Update()

    {

        if (characterController.isGrounded)

        {

            if (verticalVelocity < 0f)

            {

                verticalVelocity = -2f;

            }

        }

        else

        {
            if (hasGravity)
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

        }

    }

    public void TryJump()
    {
        if (characterController.isGrounded)
        {
            Jump();
        }
    }

    public void Jump()

    {

        onJump?.Invoke();
        verticalVelocity = jmpVelocity;

    }

    public void SpecialJump (float SpecialJumpVelocity)
    {
        onJump?.Invoke();
        verticalVelocity = SpecialJumpVelocity;
    }

}
