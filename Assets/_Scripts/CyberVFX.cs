using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Purely visual/juicy feedback manager:
/// - Hit sparks, coin bursts, deflection sparks
/// - Micro camera shake
/// - Full-screen flash overlay
/// - Floating score / combo / overdrive popups
/// </summary>
public class CyberVFX : MonoBehaviour
{
    public static CyberVFX Instance { get; private set; }

    public Sprite sparkSprite;
    public Image screenFlashImage;
    public TMP_FontAsset popupFont;

    private Camera mainCam;
    private Vector3 camOrigin = new Vector3(0f, 0f, -10f);
    private float shakeTimer = 0f;
    private float shakeDuration = 0.01f;
    private float shakeIntensity = 0f;

    private void Awake()
    {
        Instance = this;
        mainCam = Camera.main;
        if (mainCam != null) camOrigin = mainCam.transform.position;
    }

    private void LateUpdate()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float falloff = Mathf.Clamp01(shakeTimer / Mathf.Max(0.001f, shakeDuration));
            Vector2 offset = Random.insideUnitCircle * (shakeIntensity * falloff);
            mainCam.transform.position = camOrigin + new Vector3(offset.x, offset.y, 0f);
        }
        else if (mainCam.transform.position != camOrigin)
        {
            mainCam.transform.position = camOrigin;
        }
    }

    public void ShakeCamera(float intensity, float duration)
    {
        if (intensity >= shakeIntensity || shakeTimer <= 0f)
        {
            shakeIntensity = intensity;
            shakeDuration = duration;
            shakeTimer = duration;
        }
    }

    public void FlashScreen(Color color, float duration = 0.18f)
    {
        if (screenFlashImage == null) return;
        StopCoroutine(nameof(FlashRoutine));
        StartCoroutine(FlashRoutine(color, duration));
    }

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        screenFlashImage.color = color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            Color c = color;
            c.a = Mathf.Lerp(color.a, 0f, t / duration);
            screenFlashImage.color = c;
            yield return null;
        }
        screenFlashImage.color = Color.clear;
    }

    public void SpawnHitSparks(Vector3 worldPos, Color color, int count = 12)
    {
        if (sparkSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, 360f);
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
            float speed = Random.Range(2.5f, 6.2f);
            float scale = Random.Range(0.08f, 0.20f);
            StartCoroutine(SparkRoutine(worldPos, dir * speed, color, scale, Random.Range(0.18f, 0.34f)));
        }
    }

    public void SpawnCoinBurst(Vector3 worldPos)
    {
        SpawnHitSparks(worldPos, new Color(1f, 0.85f, 0.15f, 1f), 14);
        SpawnFloatingText(worldPos + Vector3.up * 0.25f, "+1 COIN", new Color(1f, 0.88f, 0.2f, 1f), 0.50f);
    }

    public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float size = 0.52f)
    {
        StartCoroutine(FloatingTextRoutine(worldPos, text, color, size));
    }

    private IEnumerator SparkRoutine(Vector3 startPos, Vector2 vel, Color color, float scale, float life)
    {
        GameObject go = new GameObject("SparkFX");
        go.transform.position = startPos;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sparkSprite;
        sr.color = color;
        sr.sortingLayerName = "Core";
        sr.sortingOrder = 25;

        float t = 0f;
        while (t < life && go != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            float p = Mathf.Clamp01(t / life);
            go.transform.position += (Vector3)(vel * dt);
            vel *= (1f - 3.5f * dt);
            Color c = color;
            c.a = 1f - p;
            sr.color = c;
            float s = Mathf.Lerp(scale, scale * 0.15f, p);
            go.transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private IEnumerator FloatingTextRoutine(Vector3 startPos, string text, Color color, float size)
    {
        GameObject go = new GameObject("FloatingPopup");
        go.transform.position = startPos;
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        if (popupFont != null) tmp.font = popupFont;
        tmp.text = text;
        tmp.fontSize = size * 8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.sortingOrder = 30;
        if (tmp.GetComponent<Renderer>() != null)
            tmp.GetComponent<Renderer>().sortingLayerName = "Core";

        float life = 0.72f;
        float t = 0f;
        while (t < life && go != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / life);
            go.transform.position = startPos + Vector3.up * (0.95f * Mathf.Sin(p * Mathf.PI * 0.5f));
            Color c = color;
            c.a = p > 0.55f ? Mathf.Lerp(1f, 0f, (p - 0.55f) / 0.45f) : 1f;
            tmp.color = c;
            yield return null;
        }
        if (go != null) Destroy(go);
    }
}
