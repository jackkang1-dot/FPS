using System.Collections;
using UnityEngine;

public class DisplayDamage : MonoBehaviour
{
    // The Canvas on the Impact UI object (a Scene object).
    [SerializeField] Canvas impactCanvas;
    [SerializeField] float impactTime = 0.3f;

    void Start()
    {
        impactCanvas.enabled = false;
    }

    public void ShowDamageImpact()
    {
        StartCoroutine(ShowSplatter());
    }

    // A coroutine can pause partway through: show the image, wait, then hide it.
    IEnumerator ShowSplatter()
    {
        impactCanvas.enabled = true;
        yield return new WaitForSeconds(impactTime);
        impactCanvas.enabled = false;
    }
}
