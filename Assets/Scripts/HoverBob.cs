using UnityEngine;

/// <summary>
/// Bobs this object up and down about its starting local position.
/// Put it on the drone's Model child so the root, its collider and the lidar keep a steady height.
/// </summary>
public class HoverBob : MonoBehaviour
{
    [Tooltip("Height of the bob above and below the starting position, in metres.")]
    [SerializeField] float amplitude = 0.02f;

    [Tooltip("Bobs per second.")]
    [SerializeField] float frequency = 1f;

    Vector3 startLocalPosition;

    void Awake() => startLocalPosition = transform.localPosition;

    void Update()
    {
        float offset = amplitude * Mathf.Sin(2f * Mathf.PI * frequency * Time.time);
        transform.localPosition = startLocalPosition + new Vector3(0f, offset, 0f);
    }
}
