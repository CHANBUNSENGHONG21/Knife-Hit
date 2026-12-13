using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Purely visual UI animation for the Main Menu title card:
/// - Breathing neon outer aura
/// - Periodic glowing light sweep across the title card
/// - Gentle floating energy blades flanking the title
/// - Subtle pulse on the primary LAUNCH button
/// </summary>
public class CyberTitleFX : MonoBehaviour
{
    public Image outerGlowImage;
    public RectTransform sweepBar;
    public Image dividerImage;
    public RectTransform leftBlade;
    public RectTransform rightBlade;
    public RectTransform launchButton;

    private float sweepTimer = 0f;
    private Vector2 leftOrigin;
    private Vector2 rightOrigin;
    private bool originsCaptured = false;

    private void OnEnable()
    {
        if (!originsCaptured)
        {
            if (leftBlade != null) leftOrigin = leftBlade.anchoredPosition;
            if (rightBlade != null) rightOrigin = rightBlade.anchoredPosition;
            originsCaptured = true;
        }
        sweepTimer = 0.5f;
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        // 1. Breathing outer aura
        if (outerGlowImage != null)
        {
            Color c = outerGlowImage.color;
            c.a = 0.22f + 0.14f * Mathf.Sin(t * 2.2f);
            outerGlowImage.color = c;
        }

        // 2. Pulsing divider bar
        if (dividerImage != null)
        {
            Color c = dividerImage.color;
            c.a = 0.65f + 0.35f * Mathf.Sin(t * 3.0f);
            dividerImage.color = c;
        }

        // 3. Periodic glowing sweep across the title card (every 2.8s)
        if (sweepBar != null)
        {
            sweepTimer += dt;
            float cycle = sweepTimer % 2.8f;
            if (cycle < 0.85f)
            {
                float p = cycle / 0.85f;
                float x = Mathf.Lerp(-620f, 620f, p);
                sweepBar.anchoredPosition = new Vector2(x, 0f);
                Image img = sweepBar.GetComponent<Image>();
                if (img != null)
                {
                    Color c = img.color;
                    c.a = Mathf.Sin(p * Mathf.PI) * 0.22f;
                    img.color = c;
                }
            }
            else
            {
                sweepBar.anchoredPosition = new Vector2(-800f, 0f);
            }
        }

        // 4. Floating flanking energy blades
        if (leftBlade != null)
        {
            float bob = Mathf.Sin(t * 2.4f) * 8f;
            leftBlade.anchoredPosition = leftOrigin + new Vector2(0f, bob);
        }
        if (rightBlade != null)
        {
            float bob = Mathf.Sin(t * 2.4f + Mathf.PI * 0.5f) * 8f;
            rightBlade.anchoredPosition = rightOrigin + new Vector2(0f, bob);
        }

        // 5. Gentle breathing scale on LAUNCH button (only when not hovered/pressed)
        if (launchButton != null)
        {
            float pulse = 1f + 0.018f * Mathf.Sin(t * 3.2f);
            // Only modulate if near resting scale so CyberButtonFX hover/press still feels crisp
            if (launchButton.localScale.x > 0.98f && launchButton.localScale.x < 1.03f)
                launchButton.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
