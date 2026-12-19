using System.Reflection;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class ArenaPlayer : MonoBehaviour
{
    public ArenaGame game;
    public CharacterController body;
    public FirstPersonController motor;
    public PlayerInput input;
    public StarterAssetsInputs controls;
    public Camera view;
    public Transform avatar, leftLeg, rightLeg, arm;
    public float speed = 5.8f, reach = 9f;
    public bool firstPerson = true;
    float stride, throwPose;
    bool gameplayActive;
    // The official controller has no public teleport/reset API.
    static readonly FieldInfo VerticalVelocity = Field("_verticalVelocity");
    static readonly FieldInfo CameraPitch = Field("_cinemachineTargetPitch");
    static FieldInfo Field(string name) => typeof(FirstPersonController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

    public static bool Press(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;

    void Start()
    {
        float pitch = game.mode == 2 ? 65 : 10;
        CameraPitch?.SetValue(motor, pitch);
        motor.CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitch,0,0);
        motor.Gravity = game.mode == 2 ? -4.5f : -21;
        PositionCamera();
    }

    void Update()
    {
        if (gameplayActive != game.Playing)
        {
            gameplayActive = game.Playing;
            controls.cursorLocked = gameplayActive;
            if (gameplayActive) input.ActivateInput();
            else
            {
                input.DeactivateInput();
                controls.MoveInput(Vector2.zero);
                controls.LookInput(Vector2.zero);
                controls.JumpInput(false);
            }
            motor.enabled = gameplayActive;
        }
        if (!gameplayActive) return;
        if (Press(Key.F1)) firstPerson = !firstPerson;
        var keyboard = Keyboard.current;
        bool crouch = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
        if (!crouch && body.height < 1.7f)
            crouch = Physics.SphereCast(transform.position + Vector3.up * .6f, .26f, Vector3.up, out _, .82f,
                ~(1 << game.playerLayer), QueryTriggerInteraction.Ignore);
        float height = crouch ? .9f : 1.75f;
        if (!Mathf.Approximately(body.height, height))
        {
            body.height = height;
            body.center = Vector3.up * (height / 2);
        }
        motor.MoveSpeed = speed * (crouch ? .58f : 1);
        motor.SprintSpeed = motor.MoveSpeed;
        if (crouch) controls.JumpInput(false);
        avatar.localScale = new Vector3(1, crouch ? .56f : 1, 1);
        stride += Time.deltaTime * (controls.move.sqrMagnitude > 0 ? 12 : 3);
        float swing = motor.Grounded ? Mathf.Sin(stride) * (controls.move.sqrMagnitude > 0 ? 29 : 2) : -24;
        leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
        throwPose = Mathf.MoveTowards(throwPose, 0, Time.deltaTime * 3);
        arm.localRotation = Quaternion.Euler(-90 * throwPose - swing, 0, 0);
    }

    void LateUpdate()
    {
        if (gameplayActive) PositionCamera();
    }

    public void ThrowPose() => throwPose = 1;
    public void Respawn(Vector3 position)
    {
        body.enabled = false;
        transform.position = position;
        VerticalVelocity?.SetValue(motor, 0f);
        controls.JumpInput(false);
        body.enabled = true;
        PositionCamera();
    }

    void PositionCamera()
    {
        var target = transform.position + Vector3.up * (body.height - .14f);
        var rotation = motor.CinemachineCameraTarget.transform.rotation;
        float distance = firstPerson ? 0 : game.mode == 2 ? 4.7f : 3.25f;
        if (distance > 0 && Physics.SphereCast(target, .15f, -(rotation * Vector3.forward), out var hit,
                distance, ~(1 << game.playerLayer), QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(.12f, hit.distance - .12f);
        view.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        avatar.gameObject.SetActive(!firstPerson);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (game.Playing && hit.collider.CompareTag("Obstacle"))
            game.HitObstacle(hit.collider.GetComponentInParent<ArenaWall>());
    }
}
