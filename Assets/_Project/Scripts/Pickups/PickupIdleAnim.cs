/*
 * Program:        Echoes of Guilt
 * File:           PickupIdleAnim.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-07
 * Description:    Idle rotate / float / scale animation for pickup models.
 * External Code:  Based on SimpleGemsAnim by Benjathemaker (BTM_Assets package) - see note above the class
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Add pickup models and add particle/light on pickups
 */
using UnityEngine;

// Copied from Benjathemaker.SimpleGemsAnim (BTM_Assets).
// Floats in local space so it follows its parent when the pickup is pooled and respawned elsewhere.
/// <summary>Simple idle animation for pickups: optional rotation, floating (ping-pong) and scaling.</summary>
public class PickupIdleAnim : MonoBehaviour
{
    public bool isRotating = false;
    public bool rotateX = false;
    public bool rotateY = false;
    public bool rotateZ = false;
    public float rotationSpeed = 90f; // Degrees per second

    public bool isFloating = false;
    public bool useEasingForFloating = false;
    public float floatHeight = 1f; // Max height displacement
    public float floatSpeed = 1f;
    private Vector3 initialPosition;
    private float floatTimer;

    private Vector3 initialScale;
    public Vector3 startScale;
    public Vector3 endScale;

    public bool isScaling = false;
    public bool useEasingForScaling = false;
    public float scaleLerpSpeed = 1f;
    private float scaleTimer;

    /// <summary>Saves the starting position and scale used as the animation base.</summary>
    private void Start()
    {
        initialScale = transform.localScale;
        initialPosition = transform.localPosition;

        // Adjust start and end scale based on initial scale
        startScale = initialScale;
        endScale = initialScale * (endScale.magnitude / startScale.magnitude);
    }

    /// <summary>Applies the enabled rotation, floating and scaling every frame.</summary>
    private void Update()
    {
        if (isRotating)
        {
            Vector3 rotationVector = new Vector3(
                rotateX ? 1 : 0,
                rotateY ? 1 : 0,
                rotateZ ? 1 : 0
            );
            transform.Rotate(rotationVector * rotationSpeed * Time.deltaTime);
        }

        if (isFloating)
        {
            floatTimer += Time.deltaTime * floatSpeed;
            // PingPong moves t 0 -> 1 -> 0 so the motion loops smoothly.
            float t = Mathf.PingPong(floatTimer, 1f);
            if (useEasingForFloating) t = EaseInOutQuad(t);

            transform.localPosition = initialPosition + new Vector3(0, t * floatHeight, 0);
        }

        if (isScaling)
        {
            scaleTimer += Time.deltaTime * scaleLerpSpeed;
            float t = Mathf.PingPong(scaleTimer, 1f);
            if (useEasingForScaling) t = EaseInOutQuad(t);

            transform.localScale = Vector3.Lerp(startScale, endScale, t);
        }
    }

    /// <summary>Quadratic ease-in-out curve.</summary>
    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
    }
}
