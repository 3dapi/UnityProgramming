using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShootingAudio : MonoBehaviour
{
    private AudioSource source;
    private AudioClip gun, missile, blast, heavyBlast, upgrade, warning;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = .6f;

        gun = Tone("Pulse Cannon", .078f, 740f, 210f, .15f, .19f);
        missile = Tone("Missile Launch", .23f, 340f, 85f, .46f, .12f);
        blast = Tone("Alien Burst", .31f, 165f, 42f, .82f, .32f);
        heavyBlast = Tone("Heavy Burst", .66f, 125f, 28f, .87f, .4f);
        warning = Tone("Warning", .62f, 280f, 540f, 0, .27f, true);
        upgrade = Tone("Power Up", .32f, 540f, 1550f, 0, .28f);
    }

    public void Gun() => source.PlayOneShot(gun);
    public void Missile() => source.PlayOneShot(missile);
    public void Explosion(bool large) => source.PlayOneShot(large ? heavyBlast : blast);
    public void Upgrade() => source.PlayOneShot(upgrade);
    public void Warning() => source.PlayOneShot(warning);

    private static AudioClip Tone(string name, float duration, float from, float to, float noiseMix, float volume, bool alarm = false)
    {
        const int frequency = 22050;
        int length = Mathf.RoundToInt(duration * frequency);
        float[] samples = new float[length];
        float phase = 0;
        var random = new System.Random(2468);
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / length;
            float pitch = alarm ? Mathf.Lerp(from, to, Mathf.PingPong(t * 3f, 1)) : Mathf.Lerp(from, to, t);
            phase += 2f * Mathf.PI * pitch / frequency;
            float envelope = Mathf.Min(1f, t * 45f) * Mathf.Pow(1f - t, alarm ? .55f : 1.8f);
            float oscillator = Mathf.Sin(phase) * .75f + Mathf.Sin(phase * 2f) * .25f;
            float noise = (float)random.NextDouble() * 2f - 1f;
            samples[i] = Mathf.Lerp(oscillator, noise, noiseMix) * envelope * volume;
        }
        AudioClip clip = AudioClip.Create(name, length, 1, frequency, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        Destroy(gun);
        Destroy(missile);
        Destroy(blast);
        Destroy(heavyBlast);
        Destroy(upgrade);
        Destroy(warning);
    }
}
