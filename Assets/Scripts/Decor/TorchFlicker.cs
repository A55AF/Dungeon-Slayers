using UnityEngine;

/// <summary>
/// Makes a torch light flicker by changing its brightness with smooth noise.
/// </summary>
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    public float baseIntensity = 1.8f;
    public float flickerAmount = 0.4f;
    public float flickerSpeed = 6f;

    Light torchLight;
    float seed;

    void Awake()
    {
        torchLight = GetComponent<Light>();
        seed = Random.value * 100f; // so torches do not flicker in sync
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed); // 0..1
        torchLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
    }
}
