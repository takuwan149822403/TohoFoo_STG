using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // AudioManagerは各Stage Sceneの所有物とし、Scene遷移時に音源も破棄します。
    // DontDestroyOnLoadにしないことで、旧SceneのBGMが次Sceneへ残る競合を防ぎます。
    public static AudioManager Instance { get; private set; }

    [Header("BGM")]
    // ステージ開始時に流すBGMです。
    [SerializeField] private AudioClip stageBgm;
    [SerializeField] private AudioClip bossBgm;
    // BGM専用の音量です。Inspectorのスライダーで0から1の範囲に制限しています。
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;
    [Header("SE")]
    // Player、Enemy、レーザーで使う効果音です。
    [SerializeField] private AudioClip playerBulletSe;
    [SerializeField, Range(0f, 1f)] private float playerBulletSeVolumeMultiplier = 0.5f;
    [SerializeField] private AudioClip enemyBulletSe;
    [SerializeField] private AudioClip enemyLaserSe;
    [SerializeField] private AudioClip bossCFrontSparkChargeSe;
    [SerializeField] private AudioClip bossCFrontSparkFireSe;
    [SerializeField] private AudioClip lifeUpSe;
    [SerializeField] private AudioClip bossDefeatSe;
    [SerializeField] private AudioClip bulletDisappearSe;
    [SerializeField] private AudioClip enemyDefeatSe;
    [SerializeField] private AudioClip powerLevelUpSe;
    [Header("Player Feedback")]
    [SerializeField] private AudioClip playerHitSe;
    [SerializeField] private AudioClip playerRespawnSe;
    [SerializeField] private AudioClip invincibilityEndSe;
    [SerializeField] private AudioClip playerBulletHitSe;
    [Header("Item / Graze")]
    [SerializeField] private AudioClip powerItemSe;
    [SerializeField] private AudioClip scoreItemSe;
    [SerializeField] private AudioClip bombItemSe;
    [SerializeField] private AudioClip grazeSe;
    [Header("Boss / Stage")]
    [SerializeField] private AudioClip midBossDefeatSe;
    [SerializeField] private AudioClip bossAppearSe;
    [SerializeField] private AudioClip bossPhaseSe;
    [SerializeField] private AudioClip spellStartSe;
    [SerializeField] private AudioClip spellTimerWarningSe;
    [SerializeField] private AudioClip spellCaptureSe;
    [SerializeField] private AudioClip spellFailSe;
    [SerializeField] private AudioClip stageStartSe;
    [SerializeField] private AudioClip stageClearSe;
    [SerializeField] private AudioClip gameOverSe;
    [Header("UI / Event")]
    [SerializeField] private AudioClip pauseOpenSe;
    [SerializeField] private AudioClip pauseCloseSe;
    [SerializeField] private AudioClip menuSelectSe;
    [SerializeField] private AudioClip menuConfirmSe;
    [SerializeField] private AudioClip dialogueAdvanceSe;
    [SerializeField] private AudioClip motherArrivalSe;
    [SerializeField] private AudioClip motherDepartSe;
    [SerializeField] private AudioClip motherRewardSe;
    // SE専用の音量です。BGMとは別に調整できます。
    [SerializeField, Range(0f, 1f)] private float seVolume = 0.7f;
    [SerializeField, Range(0.1f, 1f)] private float motherArrivalBgmVolumeMultiplier = 0.6f;

    // BGMとSEを別々のAudioSourceで鳴らし、ループ再生と単発再生を分けます。
    private AudioSource bgmSource;
    private AudioSource seSource;
    private int bgmOperationVersion;
    private int motherArrivalMixUserCount;
    private float nextGrazeSeTime;
    private float nextPlayerBulletHitSeTime;
    private float nextPowerItemSeTime;
    private float nextScoreItemSeTime;
    private float nextMenuSelectSeTime;
    private float nextMotherRewardSeTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        // Domain Reload無効でPlay Modeを繰り返しても、前回のScene参照を持ち越さないようにします。
        Instance = null;
    }

    private void Awake()
    {
        // 同一Scene内の重複だけを除去します。Scene切り替え中に旧Instanceが
        // まだ破棄されていない場合は、新Scene側を正しいInstanceとして採用します。
        if (Instance != null && Instance != this)
        {
            if (Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
        }

        Instance = this;
        bgmSource = CreateAudioSource("BGM", true, bgmVolume);
        seSource = CreateAudioSource("SE", false, seVolume);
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
        PlayBgm(stageBgm);
    }

    public void PlayBossBgm()
    {
        PlayBgm(bossBgm);
    }

    public AudioClip StageBgm => stageBgm;
    public AudioClip BossBgm => bossBgm;

    public void SetStageBgmClips(AudioClip normalBgm, AudioClip stageBossBgm, bool playNormalBgm)
    {
        stageBgm = normalBgm;
        bossBgm = stageBossBgm;

        if (playNormalBgm)
        {
            PlayStageBgm();
        }
    }

    public IEnumerator FadeOutBgmByFrames(int frameCount)
    {
        if (bgmSource == null || !bgmSource.isPlaying)
        {
            yield break;
        }

        int operationVersion = ++bgmOperationVersion;
        int frames = Mathf.Max(1, frameCount);
        float startVolume = bgmSource.volume;
        for (int frame = 0; frame < frames; frame++)
        {
            if (operationVersion != bgmOperationVersion)
            {
                yield break;
            }

            float progress = (frame + 1f) / frames;
            bgmSource.volume = Mathf.Lerp(startVolume, 0f, Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        if (operationVersion == bgmOperationVersion)
        {
            bgmSource.Stop();
            bgmSource.volume = GetEffectiveBgmVolume();
        }
    }

    public IEnumerator FadeInBgmByFrames(int frameCount)
    {
        if (bgmSource == null || !bgmSource.isPlaying)
        {
            yield break;
        }

        int operationVersion = ++bgmOperationVersion;
        int frames = Mathf.Max(1, frameCount);
        bgmSource.volume = 0f;
        for (int frame = 0; frame < frames; frame++)
        {
            if (operationVersion != bgmOperationVersion)
            {
                yield break;
            }

            float progress = (frame + 1f) / frames;
            bgmSource.volume = Mathf.Lerp(0f, GetEffectiveBgmVolume(), Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        if (operationVersion == bgmOperationVersion)
        {
            bgmSource.volume = GetEffectiveBgmVolume();
        }
    }

    public void PlayPlayerBulletSe()
    {
        PlaySe(playerBulletSe, playerBulletSeVolumeMultiplier);
    }

    public void PlayEnemyBulletSe()
    {
        PlaySe(enemyBulletSe);
    }

    public void PlayEnemyLaserSe()
    {
        PlaySe(enemyLaserSe);
    }

    public void PlayBossCFrontSparkChargeSe()
    {
        PlaySe(bossCFrontSparkChargeSe != null ? bossCFrontSparkChargeSe : spellStartSe, 0.92f);
    }

    public void PlayBossCFrontSparkFireSe()
    {
        PlaySe(bossCFrontSparkFireSe != null ? bossCFrontSparkFireSe : enemyLaserSe, 1f);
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
    public void PlayPlayerHitSe() => PlaySe(playerHitSe, 1.05f);
    public void PlayPlayerRespawnSe() => PlaySe(playerRespawnSe);
    public void PlayInvincibilityEndSe() => PlaySe(invincibilityEndSe, 0.8f);
    public void PlayPlayerBulletHitSe() => PlayThrottledSe(
        playerBulletHitSe,
        ref nextPlayerBulletHitSeTime,
        0.045f,
        0.36f);
    public void PlayPowerItemSe() => PlayThrottledSe(
        powerItemSe,
        ref nextPowerItemSeTime,
        0.045f,
        0.72f);
    public void PlayScoreItemSe() => PlayThrottledSe(
        scoreItemSe,
        ref nextScoreItemSeTime,
        0.055f,
        0.62f);
    public void PlayBombItemSe() => PlaySe(bombItemSe, 0.85f);
    public void PlayGrazeSe() => PlayThrottledSe(grazeSe, ref nextGrazeSeTime, 0.075f, 0.42f);
    public void PlayMidBossDefeatSe() => PlaySe(midBossDefeatSe);
    public void PlayBossAppearSe() => PlaySe(bossAppearSe, 0.9f);
    public void PlayBossPhaseSe() => PlaySe(bossPhaseSe, 0.95f);
    public void PlaySpellStartSe() => PlaySe(spellStartSe, 0.9f);
    public void PlaySpellTimerWarningSe() => PlaySe(spellTimerWarningSe, 0.7f);
    public void PlaySpellCaptureSe() => PlaySe(spellCaptureSe);
    public void PlaySpellFailSe() => PlaySe(spellFailSe, 0.8f);
    public void PlayStageStartSe() => PlaySe(stageStartSe, 0.9f);
    public void PlayStageClearSe() => PlaySe(stageClearSe);
    public void PlayGameOverSe() => PlaySe(gameOverSe);
    public void PlayPauseOpenSe() => PlaySe(pauseOpenSe, 0.75f);
    public void PlayPauseCloseSe() => PlaySe(pauseCloseSe, 0.75f);
    public void PlayMenuSelectSe() => PlayThrottledSe(
        menuSelectSe,
        ref nextMenuSelectSeTime,
        0.05f,
        0.75f);
    public void PlayMenuConfirmSe() => PlaySe(menuConfirmSe, 0.85f);
    public void PlayDialogueAdvanceSe() => PlaySe(dialogueAdvanceSe, 0.62f);
    public void PlayMotherArrivalSe() => PlaySe(motherArrivalSe, 0.85f);
    public void PlayMotherDepartSe() => PlaySe(motherDepartSe, 0.78f);
    public void PlayMotherRewardSe() => PlayThrottledSe(
        motherRewardSe,
        ref nextMotherRewardSeTime,
        0.11f,
        0.58f);

    public void BeginMotherArrivalMix()
    {
        motherArrivalMixUserCount++;
        ApplyEffectiveBgmVolume();
    }

    public void EndMotherArrivalMix()
    {
        motherArrivalMixUserCount = Mathf.Max(0, motherArrivalMixUserCount - 1);
        ApplyEffectiveBgmVolume();
    }

    private float GetEffectiveBgmVolume()
    {
        float multiplier = motherArrivalMixUserCount > 0
            ? motherArrivalBgmVolumeMultiplier
            : 1f;
        return bgmVolume * multiplier;
    }

    private void ApplyEffectiveBgmVolume()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.volume = GetEffectiveBgmVolume();
        }
    }

    private void PlayBgm(AudioClip clip)
    {
        if (clip == null || bgmSource == null)
        {
            return;
        }

        ++bgmOperationVersion;
        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            bgmSource.volume = GetEffectiveBgmVolume();
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.volume = GetEffectiveBgmVolume();
        bgmSource.Play();
    }

    private void PlaySe(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null || seSource == null)
        {
            return;
        }

        // PlayOneShotを使うと、連射音のように同じSEが重なっても途中で途切れません。
        seSource.PlayOneShot(clip, seVolume * Mathf.Clamp01(volumeMultiplier));
    }

    private void PlayThrottledSe(
        AudioClip clip,
        ref float nextPlayableTime,
        float minimumInterval,
        float volumeMultiplier)
    {
        float currentTime = Time.unscaledTime;
        if (currentTime < nextPlayableTime)
        {
            return;
        }

        nextPlayableTime = currentTime + Mathf.Max(0f, minimumInterval);
        PlaySe(clip, volumeMultiplier);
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
