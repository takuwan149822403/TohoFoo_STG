using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // どのスクリプトからでもSEを鳴らせるようにするための共有インスタンスです。
    public static AudioManager Instance { get; private set; }

    [Header("BGM")]
    // ステージ開始時に流すBGMです。
    [SerializeField] private AudioClip stageBgm;
    [SerializeField] private AudioClip bossBgm;
    // BGM専用の音量です。Inspectorのスライダーで0から1の範囲に制限しています。
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;
    // trueならStart時に自動でBGMを再生します。
    [SerializeField] private bool playBgmOnStart = true;

    [Header("SE")]
    // Player、Enemy、レーザーで使う効果音です。
    [SerializeField] private AudioClip playerBulletSe;
    [SerializeField] private AudioClip enemyBulletSe;
    [SerializeField] private AudioClip enemyLaserSe;
    [SerializeField] private AudioClip lifeUpSe;
    [SerializeField] private AudioClip bossDefeatSe;
    [SerializeField] private AudioClip bulletDisappearSe;
    [SerializeField] private AudioClip enemyDefeatSe;
    [SerializeField] private AudioClip powerLevelUpSe;
    // SE専用の音量です。BGMとは別に調整できます。
    [SerializeField, Range(0f, 1f)] private float seVolume = 0.7f;

    // BGMとSEを別々のAudioSourceで鳴らし、ループ再生と単発再生を分けます。
    private AudioSource bgmSource;
    private AudioSource seSource;

    private void Awake()
    {
        // シーン内に複数AudioManagerがある場合は、後から生成された方を削除します。
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        bgmSource = CreateAudioSource("BGM", true, bgmVolume);
        seSource = CreateAudioSource("SE", false, seVolume);
    }

    private void Start()
    {
        if (playBgmOnStart)
        {
            PlayStageBgm();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void PlayStageBgm()
    {
        if (stageBgm == null || bgmSource == null)
        {
            return;
        }

        if (bgmSource.clip == stageBgm && bgmSource.isPlaying)
        {
            return;
        }

        bgmSource.clip = stageBgm;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }

    public void PlayBossBgm()
    {
        if (bossBgm == null || bgmSource == null)
        {
            return;
        }

        if (bgmSource.clip == bossBgm && bgmSource.isPlaying)
        {
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = bossBgm;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }

    public void SetStageBgmClips(AudioClip normalBgm, AudioClip stageBossBgm, bool playNormalBgm)
    {
        stageBgm = normalBgm;
        bossBgm = stageBossBgm;

        if (playNormalBgm)
        {
            PlayStageBgm();
        }
    }

    public void PlayPlayerBulletSe()
    {
        PlaySe(playerBulletSe);
    }

    public void PlayEnemyBulletSe()
    {
        PlaySe(enemyBulletSe);
    }

    public void PlayEnemyLaserSe()
    {
        PlaySe(enemyLaserSe);
    }

    public void PlayBombSe(AudioClip bombSe)
    {
        PlaySe(bombSe);
    }

    public void PlayLifeUpSe() => PlaySe(lifeUpSe);
    public void PlayBossDefeatSe()
    {
        if (bossDefeatSe == null || seSource == null)
        {
            return;
        }

        // 撃破スコア由来の1UP音と重なった場合も、Boss撃破音を明瞭に聞かせます。
        seSource.Stop();
        seSource.PlayOneShot(bossDefeatSe, seVolume);
    }
    public void PlayBulletDisappearSe() => PlaySe(bulletDisappearSe);
    public void PlayEnemyDefeatSe() => PlaySe(enemyDefeatSe);
    public void PlayPowerLevelUpSe() => PlaySe(powerLevelUpSe);

    private void PlaySe(AudioClip clip)
    {
        if (clip == null || seSource == null)
        {
            return;
        }

        // PlayOneShotを使うと、連射音のように同じSEが重なっても途中で途切れません。
        seSource.PlayOneShot(clip, seVolume);
    }

    private AudioSource CreateAudioSource(string sourceName, bool loop, float volume)
    {
        // AudioManagerの子オブジェクトとして音源を作ると、Hierarchy上で役割が分かりやすくなります。
        GameObject sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource audioSource = sourceObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = loop;
        audioSource.volume = volume;
        audioSource.spatialBlend = 0f;
        return audioSource;
    }
}
