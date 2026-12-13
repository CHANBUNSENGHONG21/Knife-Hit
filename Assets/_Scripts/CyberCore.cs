using UnityEngine;
using System.Collections.Generic;

public class CyberCore : MonoBehaviour
{
    [Header("Prefabs & References")]
    public GameObject obstacleBladePrefab;
    public GameObject energyShardPrefab;
    public GameObject bossShieldPrefab;
    public Transform attachedItemsHolder;
    public SpriteRenderer coreSpriteRenderer;

    private LevelData activeLevel;
    private float patternTimer;
    private float currentSpeed;
    private float recoilOffset;
    private float stressLevel;
    private Vector3 initialPos;
    private Vector3 baseCoreSpriteScale = new Vector3(2.7f, 2.7f, 1f);

    private void Awake()
    {
        initialPos = transform.position;
        if (coreSpriteRenderer != null)
            baseCoreSpriteScale = coreSpriteRenderer.transform.localScale;
    }

    public void SetStressLevel(float stress01)
    {
        stressLevel = Mathf.Clamp01(stress01);
    }

    public void ConfigureForLevel(LevelData data)
    {
        activeLevel = data;
        patternTimer = 0f;
        recoilOffset = 0f;
        stressLevel = 0f;
        transform.position = initialPos;
        transform.rotation = Quaternion.identity;

        if (coreSpriteRenderer != null)
        {
            coreSpriteRenderer.enabled = true;
            coreSpriteRenderer.color = data.coreAccentColor;
            coreSpriteRenderer.transform.localScale = baseCoreSpriteScale;
        }

        // Clear previous level objects
        foreach (Transform child in attachedItemsHolder)
        {
            Destroy(child.gameObject);
        }

        // Spawn Boss Energy Shield Arc on Boss stages
        if (data.isBossLevel && bossShieldPrefab != null)
        {
            GameObject shield = Instantiate(bossShieldPrefab, attachedItemsHolder);
            shield.transform.localPosition = Vector3.zero;
            shield.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        List<float> occupiedAngles = new List<float>();
        float coreRadius = 1.32f;

        // 1. Spawn Pre-Mounted Obstacle Blades (scaled by Easy / Medium / Hard difficulty)
        int obstacleCount = DifficultyManager.GetEffectiveObstacleCount(data.preMountedObstacles);
        for (int i = 0; i < obstacleCount; i++)
        {
            float angleDeg = (360f / obstacleCount) * i;
            SpawnOnRim(obstacleBladePrefab, angleDeg, coreRadius + 0.13f, true);
            occupiedAngles.Add(angleDeg);
        }

        // 2. Spawn Collectible Coins/Shards in safe angular gaps
        for (int s = 0; s < data.collectibleShards; s++)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float candidate = Random.Range(0f, 360f);
                bool safe = true;
                foreach (float used in occupiedAngles)
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(candidate, used)) < 28f)
                    {
                        safe = false;
                        break;
                    }
                }
                if (safe)
                {
                    SpawnOnRim(energyShardPrefab, candidate, coreRadius + 0.30f, false);
                    occupiedAngles.Add(candidate);
                    break;
                }
            }
        }
    }

    private void SpawnOnRim(GameObject prefab, float angleDeg, float distance, bool isBlade)
    {
        if (prefab == null || attachedItemsHolder == null) return;

        Quaternion rot = Quaternion.Euler(0f, 0f, angleDeg);
        Vector3 localPos = rot * Vector3.up * distance;

        GameObject item = Instantiate(prefab, attachedItemsHolder);
        item.transform.localPosition = localPos;
        // Blades point inward into the core with handle/crossguard sticking outward
        item.transform.localRotation = isBlade ? rot * Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
    }

    public void TriggerHitRecoil()
    {
        recoilOffset = 0.09f;
    }

    public void ShatterCore()
    {
        if (coreSpriteRenderer != null)
        {
            coreSpriteRenderer.enabled = false;
        }

        // 1. Blast all embedded knives & obstacles outward
        List<Transform> children = new List<Transform>();
        foreach (Transform child in attachedItemsHolder)
        {
            children.Add(child);
        }

        foreach (Transform item in children)
        {
            item.SetParent(null);
            Collider2D col = item.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            Rigidbody2D rb = item.GetComponent<Rigidbody2D>();
            if (rb == null) rb = item.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 2.8f;

            Vector2 dir = ((Vector2)(item.position - transform.position)).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Random.insideUnitCircle.normalized;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = dir * Random.Range(6f, 11f) + Vector2.up * Random.Range(2f, 5f);
#else
            rb.velocity = dir * Random.Range(6f, 11f) + Vector2.up * Random.Range(2f, 5f);
#endif
            rb.angularVelocity = Random.Range(-540f, 540f);
            Destroy(item.gameObject, 1.4f);
        }

        // 2. Spawn 8 glowing reactor shatter fragments
        Color shardCol = activeLevel != null ? activeLevel.coreAccentColor : new Color(0f, 0.95f, 1f, 1f);
        if (shardCol == Color.white) shardCol = new Color(0f, 0.95f, 1f, 1f);

        for (int i = 0; i < 8; i++)
        {
            GameObject frag = new GameObject($"CoreFragment_{i}");
            float angle = (360f / 8f) * i + Random.Range(-15f, 15f);
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
            frag.transform.position = transform.position + (Vector3)(dir * 0.45f);
            frag.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            frag.transform.localScale = new Vector3(Random.Range(0.28f, 0.48f), Random.Range(0.22f, 0.42f), 1f);

            SpriteRenderer sr = frag.AddComponent<SpriteRenderer>();
            if (coreSpriteRenderer != null) sr.sprite = coreSpriteRenderer.sprite;
            sr.color = shardCol;
            sr.sortingLayerName = "Core";

            Rigidbody2D rb = frag.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.0f;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = dir * Random.Range(7f, 13f) + Vector2.up * Random.Range(2f, 5f);
#else
            rb.velocity = dir * Random.Range(7f, 13f) + Vector2.up * Random.Range(2f, 5f);
#endif
            rb.angularVelocity = Random.Range(-720f, 720f);
            Destroy(frag, 1.2f);
        }
    }

    private void Update()
    {
        if (activeLevel == null) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        patternTimer += Time.deltaTime;
        UpdateRotationSpeed();

        transform.Rotate(0f, 0f, currentSpeed * Time.deltaTime);

        if (recoilOffset > 0.001f)
        {
            recoilOffset = Mathf.Lerp(recoilOffset, 0f, Time.deltaTime * 18f);
            transform.position = initialPos + Vector3.up * recoilOffset;
        }
        else
        {
            transform.position = initialPos;
        }

        // Core Stress Pulse when few knives remain before shatter
        if (coreSpriteRenderer != null && stressLevel > 0.55f)
        {
            float pulseSpeed = Mathf.Lerp(6f, 15f, stressLevel);
            float pulseAmp = Mathf.Lerp(0.015f, 0.055f, stressLevel);
            float mult = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmp;
            coreSpriteRenderer.transform.localScale = baseCoreSpriteScale * mult;
        }
        else if (coreSpriteRenderer != null)
        {
            coreSpriteRenderer.transform.localScale = baseCoreSpriteScale;
        }
    }

    private void UpdateRotationSpeed()
    {
        float baseSpeed = DifficultyManager.GetEffectiveSpeed(activeLevel.baseAngularSpeed);

        switch (activeLevel.rotationMode)
        {
            case RotationMode.Steady:
                currentSpeed = baseSpeed;
                break;

            case RotationMode.Oscillate:
                // Smooth sinusoidal direction reversals
                currentSpeed = baseSpeed * Mathf.Sin(patternTimer * 1.4f);
                break;

            case RotationMode.PulseStop:
                // Alternating burst spin and brief stall
                float cycle = patternTimer % 2.4f;
                if (cycle < 1.5f)
                {
                    currentSpeed = baseSpeed * 1.25f;
                }
                else if (cycle < 2.0f)
                {
                    currentSpeed = 0f;
                }
                else
                {
                    currentSpeed = baseSpeed * 0.6f;
                }
                break;

            case RotationMode.ErraticBoss:
                // Multi-phase boss pattern: overdrive, sudden reversal, stall
                float bossCycle = patternTimer % 4.5f;
                if (bossCycle < 1.4f)
                {
                    currentSpeed = baseSpeed;
                }
                else if (bossCycle < 2.0f)
                {
                    currentSpeed = 0f;
                }
                else if (bossCycle < 3.4f)
                {
                    currentSpeed = -baseSpeed * 1.2f;
                }
                else
                {
                    currentSpeed = baseSpeed * 1.45f * Mathf.Sin(patternTimer * 4f);
                }
                break;
        }
    }
}
