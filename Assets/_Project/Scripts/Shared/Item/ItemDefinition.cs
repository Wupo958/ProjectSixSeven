using UnityEngine;
 
public enum ItemType
{
    Ammo = 0,        //fired by weapons, one tag per weapon
    Fuel = 1,        //keeps the Lokomotive at speed
    SpareParts = 2,  //used up repairing defects
    Tool = 3,        //used for maintenance, kept afterwards
}

public enum AmmoKind
{
    Standard = 0,
    HighExplosive = 1,  //area damage
    ArmorPiercing = 2,  //ignores armor
    Scatter = 3,        //several pellets in a cone
    Incendiary = 4,     //status effect on hit (Burning)
}

[CreateAssetMenu(menuName = "PCCMT/Item Definition", fileName = "Item_")]
public sealed class ItemDefinition : ScriptableObject
{
    [Header("Display")]
    public string DisplayName = "Item";

    [Header("World")]
    [Tooltip("Placed in the world when the item is dropped or thrown. Needs NetworkObject, WorldItemPickup, a collider and a Rigidbody, and must be in the NetworkManager's prefab list. Pivot at the bottom.")]
    public GameObject WorldPrefab;

    [Tooltip("In kg. Heavier items are thrown less far.")]
    public float Weight = 1f;
 
    [Tooltip("Visual spawned in the player's hand while held. Visual only: no colliders, no rigidbody")]
    public GameObject HeldPrefab;

    [Header("Type")]
    [Tooltip("GDD item category. Changing it fills in the usual values below; you can still override them.")]
    public ItemType Type = ItemType.SpareParts;
 
    [Tooltip("Used up when used: loaded into a weapon, fed to the Lok, spent on a repair. Tools usually aren't.")]
    public bool ConsumeOnUse = true;

    [Tooltip("Storing it in a wagon makes that wagon explosive (Ammo, Fuel). Data only for now.")]
    public bool ExplosiveWhenStored;

    [Tooltip("Breaks when it hits anything (floor, wall, ...) without being caught.")]
    public bool Breakable;

    [Tooltip("Optional effect spawned where it breaks, e.g. a particle system. Empty = placeholder shards.")]
    public GameObject BreakEffect;

    [Tooltip("Carrying it slows the player down (and can block jumping). Tuned on the player's Player Inventory.")]
    public bool Heavy;

    [Header("Abilities")]
    [Tooltip("Used with [LMB] while held. Optional.")]
    public ItemAbility PrimaryAbility;

    [Tooltip("Used with [RMB] while held. Optional.")]
    public ItemAbility SecondaryAbility;

    [Header("Ammo only")]
    [Tooltip("Which weapons this fits (their Accepted Ammo Tag). Empty = fits every weapon.")]
    public string AmmoTag = "";

    [Tooltip("GDD ammo type. Changing it fills in the usual values below; you can still override them.")]
    public AmmoKind AmmoKind = AmmoKind.Standard;

    [Tooltip("Multiplier on the weapon's base damage, per projectile.")]
    public float AmmoDamageMultiplier = 1f;

    [Tooltip("HE: everything within this many metres of the impact takes the damage. 0 = only what's hit. Scaled by the weapon's Impact Scale.")]
    [Min(0f)] public float ExplosionRadius = 0f;

    [Tooltip("AP: ignores the target's armor.")]
    public bool ArmorPiercing;

    [Tooltip("Scatter: projectiles per shot (one round is used). 1 = normal.")]
    [Min(1)] public int Pellets = 1;

    [Tooltip("Scatter: full opening angle of the cone in degrees.")]
    [Range(0f, 170f)] public float ScatterAngle = 0f;

    [Tooltip("Incendiary: status effect put on every enemy damaged, e.g. Burning. Optional.")]
    public StatusEffect HitEffect;

    [Tooltip("Optional. Spawned on every machine where the shot lands (explosion, sparks).")]
    public GameObject ImpactEffect;

    [SerializeField, HideInInspector] private AmmoKind _ammoDefaultsAppliedFor = AmmoKind.Standard;

    //remembers which type the defaults were last filled in for, so changing the type applies them once without undoing later manual tweaks.
    [SerializeField, HideInInspector] private ItemType _defaultsAppliedFor = (ItemType)(-1);

    private void OnValidate()
    {
        ApplyAmmoDefaults();

        if (_defaultsAppliedFor == Type) return;
        _defaultsAppliedFor = Type;
 
        switch (Type)
        {
            case ItemType.Ammo:
            case ItemType.Fuel:
                ConsumeOnUse = true;
                ExplosiveWhenStored = true;
                Breakable = false;
                break;
 
            case ItemType.SpareParts:
                ConsumeOnUse = true;
                ExplosiveWhenStored = false;
                break;
 
            case ItemType.Tool:
                ConsumeOnUse = false;
                ExplosiveWhenStored = false;
                Breakable = false;
                break;
        }
    }

    private void ApplyAmmoDefaults()
    {
        if (_ammoDefaultsAppliedFor == AmmoKind) return;
        _ammoDefaultsAppliedFor = AmmoKind;

        AmmoDamageMultiplier = 1f;
        ExplosionRadius = 0f;
        ArmorPiercing = false;
        Pellets = 1;
        ScatterAngle = 0f;
        if (AmmoKind != AmmoKind.Incendiary) HitEffect = null;

        switch (AmmoKind)
        {
            case AmmoKind.HighExplosive: ExplosionRadius = 5f; break;
            case AmmoKind.ArmorPiercing: ArmorPiercing = true; break;
            case AmmoKind.Scatter: Pellets = 8; ScatterAngle = 60f; AmmoDamageMultiplier = 0.25f; break;
            case AmmoKind.Incendiary:
                if (HitEffect == null) Debug.LogWarning($"{name}: assign a Hit Effect (e.g. Burning).", this);
                break;
        }
    }

}
 
