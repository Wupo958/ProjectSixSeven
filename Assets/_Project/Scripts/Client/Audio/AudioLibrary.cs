using System;
using UnityEngine;
 
public enum Sfx
{
    None = 0,
 
    TrainHit,
    ProjectileImpact,
    EnemyHit,
    Explosion,
    WagonExplosion,
 
    DefectBroken,
    DefectRepaired,
    FireAlarm,      
    SteamHiss,     
    PanelBuzz,         
    Zap,
    PowerDown,
 
    MaintenanceDue,
    TurretSqueak,
    BoltsClatter,
 
    MinigameStart,
    MinigameSuccess,
    MinigameFail,
 
    AlarmLokCritical,
    AlarmFuelLow,
    AlarmWagonCritical,
 
    Wind,
}
 
[Serializable]
public sealed class Sound
{
    public AudioClip[] Clips = new AudioClip[0];
 
    [Range(0f, 1f)] public float Volume = 1f;
 
    [Tooltip("Random pitch range (min, max). 1 = unchanged.")]
    public Vector2 Pitch = new Vector2(0.95f, 1.05f);
 
    [Tooltip("Up to this many metres away it can be heard (3D sounds).")]
    [Min(1f)] public float MaxDistance = 60f;
 
    public bool HasClips
    {
        get
        {
            if (Clips == null) return false;
            foreach (AudioClip clip in Clips) if (clip != null) return true;
            return false;
        }
    }
 
    public void RepairNewEntry()
    {
        if (Pitch.x > 0f || Pitch.y > 0f) return;
        Pitch = new Vector2(0.95f, 1.05f);
        if (Volume <= 0f) Volume = 1f;
        if (MaxDistance < 1f) MaxDistance = 60f;
    }
 
    public AudioClip Pick()
    {
        if (!HasClips) return null;
        AudioClip clip = null;
        while (clip == null) clip = Clips[UnityEngine.Random.Range(0, Clips.Length)];
        return clip;
    }
}
 
[Serializable]
public sealed class WeaponSounds
{
    public WeaponDefinition Weapon;
    public Sound Fire = new Sound();
    public Sound Reload = new Sound();
}
 
[CreateAssetMenu(menuName = "PCCMT/Audio Library", fileName = "AudioLibrary")]
public sealed class AudioLibrary : ScriptableObject
{
    [Header("Music")]
    public Sound CalmMusic = new Sound();
    public Sound CombatMusic = new Sound();
    [Tooltip("Between levels (route vote, train builder). Empty = Calm Music.")]
    public Sound StationMusic = new Sound();
 
    [Header("Weapons")]
    [Tooltip("Per weapon type. Weapons not listed use the defaults below.")]
    public WeaponSounds[] Weapons = new WeaponSounds[0];
    public Sound DefaultFire = new Sound();
    public Sound DefaultReload = new Sound();
 
    [Header("Hits and explosions")]
    public Sound TrainHit = new Sound();
    public Sound ProjectileImpact = new Sound();
    public Sound EnemyHit = new Sound();
    public Sound Explosion = new Sound();
    public Sound WagonExplosion = new Sound();
 
    [Header("Defects")]
    public Sound DefectBroken = new Sound();
    public Sound DefectRepaired = new Sound();
    [Tooltip("Loops while a fire burns.")] public Sound FireAlarm = new Sound();
    [Tooltip("Loops while a pipe is burst.")] public Sound SteamHiss = new Sound();
    [Tooltip("Loops while an electrical panel is open.")] public Sound PanelBuzz = new Sound();
    public Sound Zap = new Sound();
    public Sound PowerDown = new Sound();
 
    [Header("Maintenance")]
    public Sound MaintenanceDue = new Sound();
    [Tooltip("Rusty Cogs, every Repeat Every seconds while due.")] public Sound TurretSqueak = new Sound();
    [Tooltip("Loose Bolts, every Repeat Every seconds while due.")] public Sound BoltsClatter = new Sound();
 
    [Header("Minigames (2D)")]
    public Sound MinigameStart = new Sound();
    public Sound MinigameSuccess = new Sound();
    public Sound MinigameFail = new Sound();
 
    [Header("Alarms (loop while the state lasts)")]
    [Tooltip("Lok HP low.")] public Sound AlarmLokCritical = new Sound();
    [Tooltip("Fuel low.")] public Sound AlarmFuelLow = new Sound();
    [Tooltip("A wagon is one defect away from being destroyed.")] public Sound AlarmWagonCritical = new Sound();
 
    [Header("Ambience")]
    [Tooltip("2D loop, louder the faster the train goes.")] public Sound Wind = new Sound();
 
    public Sound Get(Sfx id)
    {
        switch (id)
        {
            case Sfx.TrainHit: return TrainHit;
            case Sfx.ProjectileImpact: return ProjectileImpact;
            case Sfx.EnemyHit: return EnemyHit;
            case Sfx.Explosion: return Explosion;
            case Sfx.WagonExplosion: return WagonExplosion;
            case Sfx.DefectBroken: return DefectBroken;
            case Sfx.DefectRepaired: return DefectRepaired;
            case Sfx.FireAlarm: return FireAlarm;
            case Sfx.SteamHiss: return SteamHiss;
            case Sfx.PanelBuzz: return PanelBuzz;
            case Sfx.Zap: return Zap;
            case Sfx.PowerDown: return PowerDown;
            case Sfx.MaintenanceDue: return MaintenanceDue;
            case Sfx.TurretSqueak: return TurretSqueak;
            case Sfx.BoltsClatter: return BoltsClatter;
            case Sfx.MinigameStart: return MinigameStart;
            case Sfx.MinigameSuccess: return MinigameSuccess;
            case Sfx.MinigameFail: return MinigameFail;
            case Sfx.AlarmLokCritical: return AlarmLokCritical;
            case Sfx.AlarmFuelLow: return AlarmFuelLow;
            case Sfx.AlarmWagonCritical: return AlarmWagonCritical;
            case Sfx.Wind: return Wind;
            default: return null;
        }
    }
 
    private void OnValidate()
    {
        if (Weapons == null) return;
        foreach (WeaponSounds set in Weapons)
        {
            if (set == null) continue;
            set.Fire?.RepairNewEntry();
            set.Reload?.RepairNewEntry();
        }
    }
 
    public Sound WeaponSound(WeaponDefinition weapon, bool reload)
    {
        foreach (WeaponSounds set in Weapons)
        {
            if (set == null || set.Weapon != weapon) continue;
            Sound sound = reload ? set.Reload : set.Fire;
            if (sound != null && sound.HasClips) return sound;
        }
        return reload ? DefaultReload : DefaultFire;
    }
}
 