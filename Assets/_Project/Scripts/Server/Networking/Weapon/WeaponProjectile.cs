using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
 
public sealed class WeaponProjectile : NetworkBehaviour
{
    private static readonly Collider[] _overlap = new Collider[64];
    private static readonly HashSet<IDamageable> _damaged = new HashSet<IDamageable>();
 
    private Vector3 _velocity;
    private float _maxRange;
    private float _damage;
    private float _travelled;
    private ulong _shooterClientId = WeaponBase.NoOccupant;
    private ItemDefinition _ammo;
    private float _impactScale = 1f;  
 
    public void Launch(Vector3 direction, float speed, float maxRange, float damage, Vector3 inherited, ulong shooter, ItemDefinition ammo, float impactScale)
    {
        _velocity = direction.normalized * speed + inherited;
        _maxRange = maxRange;
        _damage = damage;
        _shooterClientId = shooter;
        _ammo = ammo;
        _impactScale = impactScale;
    }
 
    private void Update()
    {
        if (!IsServer || _velocity.sqrMagnitude <= 0f) return;
 
        Vector3 step = _velocity * Time.deltaTime;
        float dist = step.magnitude;
        Vector3 dir = step / dist;
 
        if (Physics.Raycast(transform.position, dir, out RaycastHit hit, dist))
        {
            Impact(hit.collider, hit.point);
            if (NetworkObject.IsSpawned) NetworkObject.Despawn();
            return;
        }
 
        transform.position += step;
        _travelled += dist;
        if (_travelled > _maxRange && NetworkObject.IsSpawned) NetworkObject.Despawn();
    }
 
    private void Impact(Collider hitCollider, Vector3 point)
    {
        float radius = _ammo != null ? _ammo.ExplosionRadius * _impactScale : 0f;
        Sfx sound;

        if (radius > 0f)
        {
            Explode(point, radius);
            sound = Sfx.Explosion;
        }
        else
        {
            IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
            if (target != null) Hit(target, point);
            sound = target is EnemyBase ? Sfx.EnemyHit : Sfx.ProjectileImpact;
        }

        TrainAudio.PlayAt(sound, point);
        if (TrainWeapons.Instance != null) TrainWeapons.Instance.PlayImpact(_ammo, point, _impactScale);
    }
 
    private void Explode(Vector3 center, float radius)
    {
        int count = Physics.OverlapSphereNonAlloc(center, radius, _overlap, ~0, QueryTriggerInteraction.Collide);
 
        _damaged.Clear();
        for (int i = 0; i < count; i++)
        {
            IDamageable target = _overlap[i].GetComponentInParent<IDamageable>();
            if (target != null && _damaged.Add(target)) Hit(target, center);
        }
        _damaged.Clear();
    }
 
    private void Hit(IDamageable target, Vector3 point)
    {
        bool armorPiercing = _ammo != null && _ammo.ArmorPiercing;
        target.ApplyDamage(_damage, point, _shooterClientId, armorPiercing);
 
        StatusEffect effect = _ammo != null ? _ammo.HitEffect : null;
        if (effect == null || !(target is Component component)) return;
 
        if (component.GetComponent<PlayerHealth>() != null) return;
 
        StatusEffectReceiver receiver = component.GetComponent<StatusEffectReceiver>();
        if (receiver != null) receiver.Apply(effect, _shooterClientId);
    }
}