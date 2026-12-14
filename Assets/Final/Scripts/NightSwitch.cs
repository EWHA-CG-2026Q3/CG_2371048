using UnityEngine;
using UnityEngine.Rendering;

// 새벽 <-> 밤을 blendTime 동안 부드럽게 바꾼다 (하늘·안개·햇빛·주변광·포스트프로세싱)
// - Inspector의 isNight 체크박스나 N 키로 직접 바꿀 수 있다
// - useTimer를 켜 두면 startTime에 자동으로 밤이 된다 (영상용)
public class NightSwitch : MonoBehaviour
{
    public bool isNight = false;
    public bool useTimer = true;
    public float startTime = 47f;
    public float blendTime = 5f;
    public Light sun;
    public Camera cam;
    public Volume nightVolume;            // 밤 Volume Profile (weight 0 -> 1)

    public Color dawnFog = new Color(0.56f, 0.6f, 0.74f), nightFog = new Color(0.04f, 0.06f, 0.13f);
    public Color dawnSky = new Color(0.58f, 0.62f, 0.82f), nightSky = new Color(0.1f, 0.13f, 0.25f);
    public Color dawnEquator = new Color(0.66f, 0.58f, 0.64f), nightEquator = new Color(0.07f, 0.08f, 0.14f);
    public Color dawnSun = new Color(1f, 0.76f, 0.68f), nightSun = new Color(0.55f, 0.66f, 1f);
    public float dawnSunIntensity = 1f, nightSunIntensity = 0.25f;

    float blend;        // 0 = 새벽, 1 = 밤
    bool timerDone;     // 자동 전환은 한 번만

    void Update()
    {
        if (useTimer && !timerDone && Time.timeSinceLevelLoad >= startTime) { isNight = true; timerDone = true; }
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.nKey.wasPressedThisFrame) isNight = !isNight;

        blend = Mathf.MoveTowards(blend, isNight ? 1f : 0f, Time.deltaTime / blendTime);
        float k = Mathf.SmoothStep(0f, 1f, blend);
        RenderSettings.fogColor = Color.Lerp(dawnFog, nightFog, k);
        RenderSettings.ambientSkyColor = Color.Lerp(dawnSky, nightSky, k);
        RenderSettings.ambientEquatorColor = Color.Lerp(dawnEquator, nightEquator, k);
        cam.backgroundColor = RenderSettings.fogColor;
        sun.color = Color.Lerp(dawnSun, nightSun, k);
        sun.intensity = Mathf.Lerp(dawnSunIntensity, nightSunIntensity, k);
        nightVolume.weight = k;
    }
}
