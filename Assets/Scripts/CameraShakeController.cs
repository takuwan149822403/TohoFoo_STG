using UnityEngine;

[DisallowMultipleComponent]
public sealed class CameraShakeController : MonoBehaviour
{
    private Vector3 appliedOffset;
    private float shakeStartTime;
    private float shakeEndTime;
    private float shakeDuration;
    private float shakeAmplitude;
    private float shakeFrequency;
    private float noiseSeed;

    public static void Shake(Camera targetCamera, float duration, float amplitude, float frequency = 28f)
    {
        if (targetCamera == null || duration <= 0f || amplitude <= 0f)
        {
            return;
        }

        CameraShakeController controller = targetCamera.GetComponent<CameraShakeController>();
        if (controller == null)
        {
            controller = targetCamera.gameObject.AddComponent<CameraShakeController>();
        }

        controller.RequestShake(duration, amplitude, frequency);
    }

    public void RequestShake(float duration, float amplitude, float frequency)
    {
        float now = Time.unscaledTime;
        shakeStartTime = now;
        shakeDuration = Mathf.Max(0.01f, duration);
        shakeEndTime = Mathf.Max(shakeEndTime, now + shakeDuration);
        shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
        shakeFrequency = Mathf.Max(1f, frequency);
        noiseSeed = Random.Range(0f, 1000f);
    }

    private void LateUpdate()
    {
        // 前フレームに自分で加えた分だけを除き、ほかのカメラ制御が動かした座標は保持します。
        Vector3 restPosition = transform.localPosition - appliedOffset;
        float now = Time.unscaledTime;
        if (now >= shakeEndTime)
        {
            transform.localPosition = restPosition;
            appliedOffset = Vector3.zero;
            shakeAmplitude = 0f;
            return;
        }

        float elapsed = Mathf.Max(0f, now - shakeStartTime);
        float remainingRate = Mathf.Clamp01((shakeEndTime - now) / shakeDuration);
        float envelope = Mathf.SmoothStep(0f, 1f, remainingRate);
        float sample = elapsed * shakeFrequency;
        float x = Mathf.PerlinNoise(noiseSeed, sample) * 2f - 1f;
        float y = Mathf.PerlinNoise(noiseSeed + 37.1f, sample) * 2f - 1f;
        appliedOffset = new Vector3(x, y, 0f) * (shakeAmplitude * envelope);
        transform.localPosition = restPosition + appliedOffset;
    }

    private void OnDisable()
    {
        transform.localPosition -= appliedOffset;
        appliedOffset = Vector3.zero;
    }
}
