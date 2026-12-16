using UnityEngine;

public sealed class LevelSoundEffects : MonoBehaviour
{
    private AudioSource _audioSource;
    private AudioClip _toggleSound;
    private AudioClip _switchSound;
    private AudioClip _completeSound;
    private AudioClip _jump;
    private AudioClip _fall;
    private AudioClip _splash;

    public void SetVolume(float volume) => _audioSource.volume = 0.55f * Mathf.Clamp01(volume);
    public void PlayToggle() => PlaySound(_toggleSound);
    public void PlayReward() => PlaySound(_switchSound);
    public void PlayComplete() => PlaySound(_completeSound);
    public void PlayJump() => PlaySound(_jump);
    public void PlayFall() => PlaySound(_fall);
    public void PlaySplash() => PlaySound(_splash);

    private void OnDestroy()
    {
        Destroy(_toggleSound);
        Destroy(_switchSound);
        Destroy(_completeSound);
    }

    private void Awake()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 0f;
        _audioSource.volume = 0.55f;
        _jump = Resources.Load<AudioClip>("PipiJump");
        _fall = Resources.Load<AudioClip>("PipiFall");
        _splash = Resources.Load<AudioClip>("PipiSplash");
        _toggleSound = CreateChime("PipiToggle", new[] { 660f }, 0.11f);
        _switchSound = CreateChime("PawSwitch", new[] { 523f, 659f, 784f }, 0.13f);
        _completeSound = CreateChime("LevelComplete", new[] { 523f, 659f, 784f, 1047f }, 0.16f);
    }

    private static AudioClip CreateChime(string clipName, float[] notes, float noteDuration)
    {
        const int sampleRate = 22050;
        var samplesPerNote = Mathf.CeilToInt(sampleRate * noteDuration);
        var samples = new float[samplesPerNote * notes.Length];
        for (var note = 0; note < notes.Length; note++)
        {
            for (var sample = 0; sample < samplesPerNote; sample++)
            {
                var progress = sample / (float)samplesPerNote;
                var envelope = Mathf.Min(Mathf.Clamp01(progress * 12f), Mathf.Clamp01((1f - progress) * 5f));
                samples[note * samplesPerNote + sample] =
                    Mathf.Sin(2f * Mathf.PI * notes[note] * sample / sampleRate) * envelope * 0.28f;
            }
        }

        var clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlaySound(AudioClip clip)
    {
        if (_audioSource != null && clip != null)
        {
            _audioSource.PlayOneShot(clip);
        }
    }
}
