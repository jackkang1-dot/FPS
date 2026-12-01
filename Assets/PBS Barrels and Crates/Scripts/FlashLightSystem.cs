using UnityEngine;

public class FlashLightSystem : MonoBehaviour
{
    // How fast the light dims, in intensity per second.
    [SerializeField] float lightDecay = 0.1f;
    // How fast the cone narrows, in degrees per second.
    [SerializeField] float angleDecay = 1f;
    // The cone never gets narrower than this.
    [SerializeField] float minimumAngle = 40f;

    Light myLight;

    void Start()
    {
        myLight = GetComponentInChildren<Light>();
    }

    void Update()
    {
        DecreaseLightAngle();
        DecreaseLightIntensity();
    }

    public void RestoreLightAngle(float restoreAngle)
    {
        myLight.spotAngle = restoreAngle;
    }

    public void AddLightIntensity(float intensityAmount)
    {
        myLight.intensity += intensityAmount;
    }

    // Multiplying by Time.deltaTime makes the fade the same speed at any frame rate.
    private void DecreaseLightAngle()
    {
        if (myLight.spotAngle <= minimumAngle)
        {
            return;
        }
        myLight.spotAngle -= angleDecay * Time.deltaTime;
    }

    // Mathf.Max keeps the intensity from going below zero.
    private void DecreaseLightIntensity()
    {
        myLight.intensity = Mathf.Max(0f, myLight.intensity - lightDecay * Time.deltaTime);
    }
}
