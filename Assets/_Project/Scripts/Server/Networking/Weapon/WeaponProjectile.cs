using Unity.Netcode;
using UnityEngine;

public class WeaponProjectile : NetworkBehaviour
{
    private float maxRange;
    private float damage;
    private float travelled;
    private Vector3 velocity;
    private ulong shooterClientId = WeaponBase.NoOccupant;
    private ItemDefinition ammo;

    public void Launch(Vector3 direction, float speed, float launchMaxRange, float launchDamage, Vector3 inherited, ulong shooter, ItemDefinition loadedAmmo)
    {
        shooterClientId = shooter;
        velocity = direction.normalized * speed + inherited;
        maxRange = launchMaxRange;
        damage = launchDamage;
        ammo = loadedAmmo;
    }

    private void Update()
    {
        if (!IsServer || velocity.sqrMagnitude <= 0f)
        {
            return;
        }

        Vector3 step = velocity * Time.deltaTime;
        float distance = step.magnitude;
        Vector3 stepDirection = step / distance;

        if (Physics.Raycast(transform.position, stepDirection, out RaycastHit hit, distance))
        {
            ApplyHitEffect(hit.collider);
            ApplyHitDamage(hit.collider, hit.point);
            Despawn();
            return;
        }

        transform.position += step;
        travelled += distance;
        if (travelled > maxRange)
        {
            Despawn();
        }
    }

    private void ApplyHitEffect(Collider hitCollider)
    {
        if (ammo.HitEffect == null)
        {
            return;
        }

        StatusEffectReceiver receiver = hitCollider.GetComponentInParent<StatusEffectReceiver>();
        if (receiver != null)
        {
            receiver.Apply(ammo.HitEffect, shooterClientId);
        }
    }

    private void ApplyHitDamage(Collider hitCollider, Vector3 hitPoint)
    {
        EnemyBase enemy = hitCollider.GetComponentInParent<EnemyBase>();
        if (enemy != null && ammo.IgnoresArmor)
        {
            enemy.ApplyPiercingDamage(damage, hitPoint, shooterClientId);
            return;
        }

        IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.ApplyDamage(damage, hitPoint, shooterClientId);
        }
    }

    private void Despawn()
    {
        if (NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn();
        }
    }
}
