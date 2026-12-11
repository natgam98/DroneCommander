using UnityEngine;

/// <summary>
/// Spins a rotor about its local up axis. A negative rate spins it the other way.
/// </summary>
public class RotorSpin : MonoBehaviour
{
    [Tooltip("Spin rate in degrees per second. Negative spins the other way.")]
    [SerializeField] float degreesPerSecond = 1500f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
