using UnityEngine;
using Project.Architecture;

public class AudioManager : PersistentSingleton<AudioManager>
{
    [Header("Sources")]

    [SerializeField] private AudioSource _musicSource;

    [SerializeField] private AudioSource _effectsSource;

    [SerializeField] private AudioSource _whooshSource;

    [Header("One-shot clips")]

    [SerializeField] private AudioClip _lion;

    [SerializeField] private AudioClip _saw;

    [SerializeField] private AudioClip _blade;

    [SerializeField] private AudioClip _bat;

    [SerializeField] private AudioClip _bird;

    [SerializeField] private AudioClip _bee;

    [SerializeField] private AudioClip _axKill;
    [SerializeField] private AudioClip _copter;

    [Header("Explosion, coin, whoosh")]

    [SerializeField] private AudioClip _axKillExplosion;

    [SerializeField] private AudioClip _coinBonus;

    [SerializeField] private AudioClip _healthPotion;

    [SerializeField] private AudioClip _powerWhoosh;
    private const string SoundEnabledKey = "Audio.SoundEnabled";
    private bool _soundEnabled;
    protected override void Awake()

    {

        base.Awake();

        if (Instance != this)

            return;

        _soundEnabled = PlayerPrefs.GetInt(SoundEnabledKey, 1) != 0;

        _musicSource.mute = !_soundEnabled;

        _effectsSource.mute = !_soundEnabled;

        if (_soundEnabled)
            PlayMusic();

        _effectsSource.spatialBlend = 0f;
        _effectsSource.volume = 1f;

        EnsureWhooshSource();

    }

    public bool SoundEnabled => _soundEnabled;

    public void PlayMusic()
    {
        if (Instance != this || _musicSource == null || !_soundEnabled)
            return;

        _musicSource.loop = true;
        _musicSource.mute = false;
        if (_musicSource.isPlaying)
            return;

        if (_musicSource.clip != null || _musicSource.resource != null)
            _musicSource.Play();
    }

    public void ToggleSound()
    {
        SetSoundEnabled(!_soundEnabled);
    }

    public void SoundOn()
    {
        SetSoundEnabled(true);
    }

    public void SoundOff()
    {
        SetSoundEnabled(false);
    }

    void SetSoundEnabled(bool enabled)
    {
        if (Instance != this)
            return;

        _soundEnabled = enabled;

        if (_musicSource != null)
        {
            _musicSource.mute = !enabled;
            if (enabled && _musicSource.clip != null && !_musicSource.isPlaying)
                _musicSource.Play();
        }

        if (_effectsSource != null)
        {
            _effectsSource.mute = !enabled;
            if (!enabled)
                _effectsSource.Stop();
        }

        if (_whooshSource != null)
        {
            _whooshSource.mute = !enabled;
            if (!enabled)
                _whooshSource.Stop();
        }

        PlayerPrefs.SetInt(SoundEnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void PlayLion() => PlayEffect(_lion);

    public void PlaySaw() => PlayEffect(_saw);

    public void PlayBlade() => PlayEffect(_blade);

    public void PlayBat() => PlayEffect(_bat);

    public void PlayBird() => PlayEffect(_bird);

    public void PlayBee() => PlayEffect(_bee);

    public void PlayAxKill() => PlayEffect(_axKill);
    public void PlayCopter() => PlayEffect(_copter);

    public void PlayAxKillExplosion() => PlayEffect(_axKillExplosion);

    public void PlayCoinBonus() => PlayEffect(_coinBonus);

    public void PlayHealthPotion() => PlayEffect(_healthPotion);

    public void StartPowerWhoosh()
    {
        if (Instance != this)
            return;

        EnsureWhooshSource();
        if (_whooshSource == null || _powerWhoosh == null)
            return;

        _whooshSource.clip = _powerWhoosh;
        _whooshSource.loop = true;
        if (!_whooshSource.isPlaying)
            _whooshSource.Play();
    }

    public void StopPowerWhoosh()
    {
        if (Instance != this || _whooshSource == null)
            return;

        _whooshSource.Stop();
    }

    public bool PlayEnemy(BaseEnemy enemy)

    {

        if (enemy is Lion)

            return PlayEffect(_lion);

        if (enemy is Saw)

            return PlayEffect(_saw);

        if (enemy is Blade)

            return true;

        if (enemy is Bat)

            return PlayEffect(_bat);

        if (enemy is Bird)

            return PlayEffect(_bird);

        if (enemy is Bee)

            return PlayEffect(_bee);

        if (enemy is AxKill)

            return PlayEffect(_axKill);
        
        if (enemy is Copter)
            return PlayEffect(_copter);

        return true;

    }

    bool PlayEffect(AudioClip clip)

    {

        if (_effectsSource == null || clip == null)

            return true;

        _effectsSource.PlayOneShot(clip, 1f);

        return true;

    }

    void EnsureWhooshSource()
    {
        if (_whooshSource == null)
        {
            GameObject whooshObject = new GameObject("Whoosh");
            whooshObject.transform.SetParent(transform, false);
            _whooshSource = whooshObject.AddComponent<AudioSource>();
        }

        _whooshSource.playOnAwake = false;
        _whooshSource.loop = true;
        _whooshSource.spatialBlend = 0f;
        _whooshSource.volume = 1f;
        _whooshSource.mute = !_soundEnabled;
    }

}
