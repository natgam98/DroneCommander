using System;
using UnityEngine;

/// <summary>
/// Simulated 2D lidar: casts beams in a full circle on the horizontal plane at a fixed rate
/// and raises ScanReady with one range per beam, in metres.
/// Beam i points i * 360 / beamCount degrees clockwise (seen from above) from the sensor's forward direction.
/// Hits get Gaussian range noise; beams that hit nothing report PositiveInfinity.
/// LidarView draws the beams in the Game view. Debug.DrawRay drawing is kept as an option, off by default.
/// </summary>
public class LidarSensor : MonoBehaviour
{
    [Tooltip("Number of beams spread evenly over 360 degrees.")]
    [SerializeField, Min(1)] int beamCount = 180;

    [Tooltip("Scans per second.")]
    [SerializeField, Min(0.1f)] float scanRate = 20f;

    [Tooltip("Maximum range in metres. Beams that hit nothing within it report PositiveInfinity.")]
    [SerializeField, Min(0.01f)] float maxRange = 15f;

    [Tooltip("Standard deviation of the Gaussian range noise, in metres.")]
    [SerializeField, Min(0f)] float noiseStdDev = 0.02f;

    [Tooltip("Layers the beams can hit.")]
    [SerializeField] LayerMask obstacleMask;

    [Tooltip("Also draw beams with Debug.DrawRay (Scene view, or Game view with Gizmos on). LidarView draws them in the Game view.")]
    [SerializeField] bool drawRays = false;

    /// <summary>Raised after each scan with a new array of ranges, one per beam.</summary>
    public event Action<float[]> ScanReady;

    public int BeamCount => beamCount;
    public float MaxRange => maxRange;

    /// <summary>World-space direction of beam i for the sensor's current heading.</summary>
    public Vector3 BeamDirection(int i) =>
        Quaternion.Euler(0f, transform.eulerAngles.y + i * 360f / beamCount, 0f) * Vector3.forward;

    static readonly Color HitColour = Color.red;
    static readonly Color MissColour = new Color(0.5f, 0.5f, 0.5f, 0.25f);

    readonly System.Random random = new System.Random();
    float nextScanTime;
    bool hasSpareNoise;
    float spareNoise;

    void Update()
    {
        if (Time.time < nextScanTime) return;

        float interval = 1f / scanRate;
        nextScanTime += interval;
        if (nextScanTime <= Time.time) nextScanTime = Time.time + interval; // after a stall, don't burst

        Scan(interval);
    }

    void Scan(float interval)
    {
        var ranges = new float[beamCount];
        Vector3 origin = transform.position;

        for (int i = 0; i < beamCount; i++)
        {
            Vector3 direction = BeamDirection(i);

            if (Physics.Raycast(origin, direction, out RaycastHit hit, maxRange, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                ranges[i] = Mathf.Max(0f, hit.distance + NextGaussian() * noiseStdDev);
                if (drawRays) Debug.DrawRay(origin, direction * hit.distance, HitColour, interval);
            }
            else
            {
                ranges[i] = float.PositiveInfinity;
                if (drawRays) Debug.DrawRay(origin, direction * maxRange, MissColour, interval);
            }
        }

        ScanReady?.Invoke(ranges);
    }

    // Box-Muller transform: two uniform samples give two independent standard normal samples.
    float NextGaussian()
    {
        if (hasSpareNoise)
        {
            hasSpareNoise = false;
            return spareNoise;
        }

        double u1 = 1.0 - random.NextDouble(); // in (0, 1], so Log never sees 0
        double u2 = random.NextDouble();
        double radius = Math.Sqrt(-2.0 * Math.Log(u1));
        double angle = 2.0 * Math.PI * u2;

        spareNoise = (float)(radius * Math.Sin(angle));
        hasSpareNoise = true;
        return (float)(radius * Math.Cos(angle));
    }
}
