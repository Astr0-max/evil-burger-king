using UnityEngine;

//makes ceiling light blocks flicker like old failing yellow neon tubes
public class NeonFlicker : MonoBehaviour
{
    [Header("Light")]
    public float baseIntensity = 8f;       //normal brightness
    public float minFlicker = 0.08f;       //lowest dip when it sputters
    public float maxFlicker = 1.05f;       //slight surge when it buzzes

    [Header("Timing")]
    public float minWait = 1.5f;           //min seconds between glitches
    public float maxWait = 6f;             //max seconds between glitches
    public float buzzSpeed = 28f;          //subtle hum speed

    [Header("Tube Glow")]
    public Color glowColor = new Color(2.4f, 1.7f, 0.2f, 1f); //hdr yellow neon glow

    Light pointLight;
    Renderer tubeRenderer;
    MaterialPropertyBlock propBlock;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    float nextGlitchTime;
    float glitchEndTime;
    float seed;

    void Awake()
    {
        pointLight = GetComponentInChildren<Light>();
        tubeRenderer = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();

        //offset each light so they dont flicker in sync
        seed = Random.Range(0f, 100f);
        nextGlitchTime = Time.time + Random.Range(0.5f, maxWait);
    }

    void Update()
    {
        float level;

        if (Time.time >= nextGlitchTime)
        {
            //start a short failing-tube stutter
            if (glitchEndTime <= nextGlitchTime)
                glitchEndTime = Time.time + Random.Range(0.15f, 0.75f);

            //erratic rapid drops while glitching
            level = Random.value < 0.45f
                ? Random.Range(minFlicker, 0.25f)
                : Random.Range(0.55f, maxFlicker);

            if (Time.time >= glitchEndTime)
                nextGlitchTime = Time.time + Random.Range(minWait, maxWait);
        }
        else
        {
            //subtle old fluorescent hum
            float noise = Mathf.PerlinNoise(Time.time * buzzSpeed, seed);
            level = Mathf.Lerp(0.88f, maxFlicker, noise);
        }

        if (pointLight != null)
            pointLight.intensity = baseIntensity * level;

        //dim the yellow block emission together with the light
        if (tubeRenderer != null)
        {
            tubeRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionId, glowColor * level);
            tubeRenderer.SetPropertyBlock(propBlock);
        }
    }
}
