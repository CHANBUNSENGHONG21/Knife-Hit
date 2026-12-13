using UnityEngine;

/// <summary>
/// Orbiting energy barrier spawned on Boss stages (5, 10, 15, 20).
/// Rotates independently around the core; hitting it deflects the player's knife.
/// </summary>
public class BossShield : MonoBehaviour
{
    public float orbitSpeed = -75f;
    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        gameObject.tag = "Blade";
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            return;

        transform.Rotate(0f, 0f, orbitSpeed * Time.deltaTime);

        if (sr != null)
        {
            Color c = sr.color;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            sr.color = c;
        }
    }
}
