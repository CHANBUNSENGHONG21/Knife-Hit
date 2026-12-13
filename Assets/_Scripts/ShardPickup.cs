// ShardPickup.cs - Attach to EnergyShardPrefab (coin collectible)
using UnityEngine;

public class ShardPickup : MonoBehaviour
{
    private bool collected = false;

    public void Collect()
    {
        if (collected) return;
        collected = true;
        CyberVFX.Instance?.SpawnCoinBurst(transform.position);
        GameManager.Instance?.AddShards(1);
        GameManager.Instance?.ChargeOverdrive(22f);
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (other.CompareTag("Blade") || other.CompareTag("PlayerKnife"))
        {
            Collect();
        }
    }
}
