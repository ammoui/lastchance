using UnityEngine;
using System.Collections.Generic;

internal static class GameplaySounds
{
    private static AudioClip slimeLanding;
    private static AudioClip playerHit;
    private static AudioClip doorOpening;
    // Magic clips: Kenney Interface Sounds (confirmation_003, error_003),
    // artisticdude RPG Sound Pack (spell, magic1, slime3, slime6), both CC0.
    private static readonly Dictionary<string, AudioClip> magicClips = new();

    private static AudioClip GetMagicClip(string name)
    {
        if (!magicClips.TryGetValue(name, out var clip))
        {
            clip = Resources.Load<AudioClip>("GameplaySounds/" + name);
            magicClips[name] = clip;
        }
        return clip;
    }

    public static AudioSource CreateDrawingSource(GameObject owner)
    {
        var source = CreateSlimeSource(owner);
        source.clip = GetMagicClip("RuneDrawing");
        source.loop = true;
        source.volume = 0.23f;
        return source;
    }

    public static void PlayRuneResult(Vector3 position, bool success)
    {
        PlayMagicAt(success ? "RuneSuccess" : "RuneFailure", position, 0.34f, false);
    }

    public static void PlaySpark(Vector3 position)
    {
        PlayMagicAt("SparkCast", position, 0.34f, true);
    }

    public static void PlaySlimeHit(Vector3 position)
    {
        PlayMagicAt("SlimeHit", position, 0.45f, true);
    }

    public static void PlaySlimeDeath(Vector3 position)
    {
        PlayMagicAt("SlimeDeath", position, 0.45f, true);
    }

    private static void PlayMagicAt(string name, Vector3 position, float volume, bool spatial)
    {
        var clip = GetMagicClip(name);
        if (clip == null)
            return;

        var sound = new GameObject(name + " sound");
        sound.transform.position = position;
        var source = CreateSlimeSource(sound);
        source.spatialBlend = spatial ? 1f : 0f;
        source.PlayOneShot(clip, volume);
        Object.Destroy(sound, clip.length + 0.1f);
    }

    public static AudioSource CreateSlimeSource(GameObject owner)
    {
        var source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = 6f;
        return source;
    }

    public static void PlaySlimeLanding(AudioSource source)
    {
        if (slimeLanding == null)
            slimeLanding = Resources.Load<AudioClip>("GameplaySounds/SlimeLanding");

        if (slimeLanding != null)
        {
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(slimeLanding, 0.3f);
        }
    }

    public static void PlayPlayerHit(AudioSource source)
    {
        if (playerHit == null)
            playerHit = Resources.Load<AudioClip>("GameplaySounds/PlayerHit");

        if (playerHit != null)
            source.PlayOneShot(playerHit, 0.55f);
    }

    public static void PlayDoorOpening()
    {
        if (doorOpening == null)
            doorOpening = Resources.Load<AudioClip>("GameplaySounds/DoorOpening");

        if (doorOpening == null)
            return;

        // Keep the click and tail audible after the old scene unloads.
        var sound = new GameObject("Door transition sound");
        Object.DontDestroyOnLoad(sound);
        var source = sound.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.PlayOneShot(doorOpening, 0.55f);
        Object.Destroy(sound, doorOpening.length + 0.1f);
    }
}
