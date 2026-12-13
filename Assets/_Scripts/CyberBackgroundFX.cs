using UnityEngine;

/// <summary>
/// Purely visual animated cyberpunk background controller:
/// - Scrolls the cyber grid subtly
/// - Rotates triple ambient reactor HUD rings
/// - Pulses dual cyan/violet nebula auras & side energy rails
/// - Sweeps a neon scanline across the screen
/// - Floats glowing energy motes & rising cyber data streaks
/// Does not affect any gameplay or physics.
/// </summary>
public class CyberBackgroundFX : MonoBehaviour
{
    [Header("Background Layers")]
    public Transform gridTransform;
    public Transform outerRingTransform;
    public Transform innerRingTransform;
    public Transform techReticleTransform;
    public Transform scanlineTransform;
    public SpriteRenderer ambientGlowRenderer;
    public SpriteRenderer secondaryGlowRenderer;
    public SpriteRenderer leftRailRenderer;
    public SpriteRenderer rightRailRenderer;
    public Sprite moteSprite;

    private struct Mote
    {
        public Transform tr;
        public SpriteRenderer sr;
        public float speed;
        public float driftFreq;
        public float phase;
        public Color baseColor;
    }

    private struct Streak
    {
        public Transform tr;
        public SpriteRenderer sr;
        public float speed;
        public float baseAlpha;
    }

    private Mote[] motes;
    private Streak[] streaks;
    private Vector3 gridOrigin;
    private float scanY = 6.2f;

    private void Start()
    {
        if (gridTransform != null)
            gridOrigin = gridTransform.position;

        CreateFloatingMotes(26);
        CreateDataStreaks(6);
    }

    private void CreateFloatingMotes(int count)
    {
        if (moteSprite == null) return;

        motes = new Mote[count];
        Color cyan   = new Color(0.0f, 0.95f, 1.0f, 1f);
        Color blue   = new Color(0.25f, 0.62f, 1.0f, 1f);
        Color violet = new Color(0.68f, 0.28f, 1.0f, 1f);
        Color gold   = new Color(1.0f, 0.82f, 0.22f, 1f);

        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject($"BgMote_{i}");
            go.transform.SetParent(transform, false);
            float scale = Random.Range(0.05f, 0.17f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.position = new Vector3(Random.Range(-3.1f, 3.1f), Random.Range(-5.5f, 5.5f), 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = moteSprite;
            sr.sortingLayerName = "Background";
            sr.sortingOrder = -5;

            Color c = (i % 8 == 0) ? gold : (i % 3 == 0 ? violet : (i % 2 == 0 ? cyan : blue));
            c.a = Random.Range(0.20f, 0.60f);
            sr.color = c;

            motes[i] = new Mote
            {
                tr = go.transform,
                sr = sr,
                speed = Random.Range(0.28f, 0.90f),
                driftFreq = Random.Range(0.7f, 1.8f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                baseColor = c
            };
        }
    }

    private void CreateDataStreaks(int count)
    {
        if (moteSprite == null) return;

        streaks = new Streak[count];
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject($"BgStreak_{i}");
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(0.03f, Random.Range(0.55f, 1.15f), 1f);
            go.transform.position = new Vector3(Random.Range(-2.65f, 2.65f), Random.Range(-6.0f, 6.0f), 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = moteSprite;
            sr.sortingLayerName = "Background";
            sr.sortingOrder = -7;

            float alpha = Random.Range(0.14f, 0.28f);
            sr.color = (i % 2 == 0)
                ? new Color(0f, 0.92f, 1f, alpha)
                : new Color(0.65f, 0.3f, 1f, alpha);

            streaks[i] = new Streak
            {
                tr = go.transform,
                sr = sr,
                speed = Random.Range(2.4f, 4.4f),
                baseAlpha = alpha
            };
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        // 1. Gentle continuous grid drift (wraps cleanly every tile step)
        if (gridTransform != null)
        {
            float yOffset = Mathf.Repeat(t * 0.16f, 0.64f);
            gridTransform.position = gridOrigin + new Vector3(0f, -yOffset, 0f);
        }

        // 2. Triple counter-rotating cyber HUD rings behind the core
        if (outerRingTransform != null)
            outerRingTransform.Rotate(0f, 0f, 10f * dt);
        if (innerRingTransform != null)
            innerRingTransform.Rotate(0f, 0f, -16f * dt);
        if (techReticleTransform != null)
            techReticleTransform.Rotate(0f, 0f, 6.5f * dt);

        // 3. Dual cyan/violet atmospheric nebula breathing
        if (ambientGlowRenderer != null)
        {
            Color c = ambientGlowRenderer.color;
            c.a = 0.28f + 0.10f * Mathf.Sin(t * 1.8f);
            ambientGlowRenderer.color = c;
        }
        if (secondaryGlowRenderer != null)
        {
            Color c = secondaryGlowRenderer.color;
            c.a = 0.16f + 0.08f * Mathf.Sin(t * 1.3f + 1.4f);
            secondaryGlowRenderer.color = c;
        }

        // 4. Side energy rail pulse
        float railAlpha = 0.20f + 0.10f * Mathf.Sin(t * 2.6f);
        if (leftRailRenderer != null)
        {
            Color c = leftRailRenderer.color;
            c.a = railAlpha;
            leftRailRenderer.color = c;
        }
        if (rightRailRenderer != null)
        {
            Color c = rightRailRenderer.color;
            c.a = railAlpha;
            rightRailRenderer.color = c;
        }

        // 5. Sweeping cyber scanline
        if (scanlineTransform != null)
        {
            scanY -= 1.45f * dt;
            if (scanY < -6.2f) scanY = 6.2f;
            scanlineTransform.position = new Vector3(0f, scanY, 0f);
        }

        // 6. Floating neon motes
        if (motes != null)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                Vector3 p = motes[i].tr.position;
                p.y += motes[i].speed * dt;
                p.x += Mathf.Sin(t * motes[i].driftFreq + motes[i].phase) * 0.18f * dt;

                if (p.y > 5.6f)
                {
                    p.y = -5.6f;
                    p.x = Random.Range(-3.1f, 3.1f);
                }

                motes[i].tr.position = p;

                Color c = motes[i].baseColor;
                c.a = motes[i].baseColor.a * (0.65f + 0.35f * Mathf.Sin(t * 2.5f + motes[i].phase));
                motes[i].sr.color = c;
            }
        }

        // 7. Rising cyber data streaks
        if (streaks != null)
        {
            for (int i = 0; i < streaks.Length; i++)
            {
                Vector3 p = streaks[i].tr.position;
                p.y += streaks[i].speed * dt;
                if (p.y > 6.5f)
                {
                    p.y = -6.5f;
                    p.x = Random.Range(-2.65f, 2.65f);
                }
                streaks[i].tr.position = p;
            }
        }
    }
}
