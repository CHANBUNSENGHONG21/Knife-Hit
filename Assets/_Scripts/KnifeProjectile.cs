using UnityEngine;

/// <summary>
/// Knife projectile – handles smooth slide-up reload animation, idle bob,
/// rapid launch, embedding, coin pickup, and deflection.
/// Rotation is ALWAYS locked upright while idle, in-flight, or embedded.
/// </summary>
public class KnifeProjectile : MonoBehaviour
{
    public float launchSpeed = 36f;

    private bool   isLaunched    = false;
    private bool   isEmbedded    = false;
    private Vector3 readyOrigin;
    private bool   hasReadyOrigin = false;
    private float  spawnProgress = 0f;
    private const float SPAWN_DURATION = 0.08f;
    private Rigidbody2D rb;

    private Quaternion embeddedLocalRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }
    }

    private void Start()
    {
        readyOrigin    = transform.position;
        hasReadyOrigin = true;
        spawnProgress  = 0f;
        transform.position = readyOrigin + Vector3.down * 0.42f;
        transform.localScale = Vector3.one * 0.72f;
        transform.rotation = Quaternion.identity;
    }

    public void Launch()
    {
        if (isEmbedded) return;
        if (hasReadyOrigin)
            transform.position = readyOrigin;
        transform.localScale = Vector3.one;
        spawnProgress = 1f;
        isLaunched = true;
        transform.rotation = Quaternion.identity;

        if (rb != null)
        {
            rb.bodyType    = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }
    }

    private void Update()
    {
        if (isEmbedded)
        {
            transform.localRotation = embeddedLocalRotation;
            return;
        }

        if (isLaunched)
        {
            transform.position += Vector3.up * (launchSpeed * Time.deltaTime);
            transform.rotation  = Quaternion.identity;
        }
        else if (hasReadyOrigin)
        {
            if (spawnProgress < 1f)
            {
                spawnProgress = Mathf.Min(1f, spawnProgress + Time.unscaledDeltaTime / SPAWN_DURATION);
                float ease = 1f - Mathf.Pow(1f - spawnProgress, 3f);
                transform.position = Vector3.Lerp(readyOrigin + Vector3.down * 0.42f, readyOrigin, ease);
                transform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, ease);
            }
            else
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.08f;
                transform.position = readyOrigin + Vector3.up * bob;
                transform.localScale = Vector3.one;
            }
            transform.rotation = Quaternion.identity;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isEmbedded || !isLaunched) return;

        if (other.CompareTag("Blade"))
        {
            isLaunched = false;

            if (rb != null)
            {
                rb.bodyType    = RigidbodyType2D.Dynamic;
                rb.gravityScale = 3.5f;
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = new Vector2(Random.Range(-4f, 4f), -5f);
#else
                rb.velocity = new Vector2(Random.Range(-4f, 4f), -5f);
#endif
                rb.angularVelocity = 720f;
            }

            CyberVFX.Instance?.SpawnHitSparks(transform.position, new Color(1f, 0.2f, 0.4f, 1f), 16);
            Destroy(gameObject, 2.5f);

            GameManager.Instance?.OnKnifeDeflected();
        }
        else if (other.CompareTag("Core"))
        {
            isEmbedded = true;
            isLaunched = false;

            if (rb != null)
            {
                rb.bodyType        = RigidbodyType2D.Kinematic;
                rb.gravityScale    = 0f;
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity  = Vector2.zero;
#else
                rb.velocity        = Vector2.zero;
#endif
                rb.angularVelocity = 0f;
            }

            CyberCore core = other.GetComponentInParent<CyberCore>();
            if (core != null)
            {
                Vector3 embedPos = core.transform.position + Vector3.down * 1.45f;
                transform.position = embedPos;
                transform.SetParent(core.attachedItemsHolder);
                embeddedLocalRotation = Quaternion.Inverse(core.attachedItemsHolder.rotation) * Quaternion.identity;
                core.TriggerHitRecoil();
            }

            GameManager.Instance?.OnKnifeEmbedded();
        }
        else if (other.CompareTag("Coin") || other.CompareTag("Shard"))
        {
            ShardPickup pickup = other.GetComponent<ShardPickup>();
            pickup?.Collect();
        }
    }
}
