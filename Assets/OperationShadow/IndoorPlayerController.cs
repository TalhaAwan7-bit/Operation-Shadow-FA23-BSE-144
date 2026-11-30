using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class IndoorPlayerController : MonoBehaviour
{
    public Transform model;
    public Animator animator;
    public IndoorFollowCamera view;
    public bool IsRunning { get; private set; }

    private CharacterController controller;
    private float fallSpeed;

    private void Awake() => controller = GetComponent<CharacterController>();

    private void Update()
    {
        Vector3 move = new Vector3(
            Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow), 0,
            Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow)).normalized;
        if (view != null)
        {
            Vector3 forward = view.PlanarForward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            move = forward * move.z + right * move.x;
        }
        IsRunning = Input.GetKey(KeyCode.LeftShift) && move.sqrMagnitude > 0;
        float speed = IsRunning ? 6.5f : 3.6f;
        fallSpeed = controller.isGrounded ? -2f : Mathf.Max(-30f, fallSpeed - 24f * Time.deltaTime);
        controller.Move((move * speed + Vector3.up * fallSpeed) * Time.deltaTime);

        if (move.sqrMagnitude > 0 && model != null)
            model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(move), 720f * Time.deltaTime);
        if (animator != null)
        {
            Vector3 velocity = controller.velocity;
            velocity.y = 0;
            animator.SetFloat("Speed", Mathf.Clamp(velocity.magnitude / 3.6f, 0, 2), .12f, Time.deltaTime);
        }
    }

    private void OnDisable()
    {
        IsRunning = false;
        if (animator != null) animator.SetFloat("Speed", 0);
    }

    private static int Axis(KeyCode positive, KeyCode alternatePositive, KeyCode negative, KeyCode alternateNegative)
    {
        return (Input.GetKey(positive) || Input.GetKey(alternatePositive) ? 1 : 0)
            - (Input.GetKey(negative) || Input.GetKey(alternateNegative) ? 1 : 0);
    }
}
