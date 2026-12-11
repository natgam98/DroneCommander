using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the drone on the horizontal plane with WASD, or flies it to a point set with FlyTo.
/// A FlyTo target takes priority over the keyboard until the drone arrives:
/// within 0.2 m it snaps to the target and keyboard control resumes.
/// The keyboard is ignored while a text input field has focus, so typing doesn't move the drone.
/// </summary>
public class DroneController : MonoBehaviour
{
    [Tooltip("Movement speed in metres per second.")]
    [SerializeField] float speed = 3f;

    const float ArrivalDistance = 0.2f;

    Vector3? target;

    /// <summary>Flies to the given point at the drone's current height.</summary>
    public void FlyTo(Vector3 t) => target = new Vector3(t.x, transform.position.y, t.z);

    void Update()
    {
        if (target.HasValue)
        {
            transform.position = Vector3.MoveTowards(transform.position, target.Value, speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, target.Value) <= ArrivalDistance)
            {
                transform.position = target.Value;
                target = null;
            }
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard == null || UiFocus.IsTyping()) return;

        var input = Vector3.zero;
        if (keyboard.wKey.isPressed) input.z += 1f;
        if (keyboard.sKey.isPressed) input.z -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;

        transform.position += input.normalized * (speed * Time.deltaTime);
    }
}
