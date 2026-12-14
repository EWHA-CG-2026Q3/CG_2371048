using UnityEngine;

// 주전자가 기울 때 물줄기를 보이고, 찻잔 속 차 수면을 올린다.
// 주기는 TeapotLidMove와 같다: 6초마다 1초 쉬고 4초 동안 기울었다가 돌아온다.
public class TeaPour : MonoBehaviour
{
    public Transform spoutTip;    // 주둥이 끝 (Teapot의 자식 빈 오브젝트)
    public Transform stream;      // 물줄기 (원기둥)
    public Transform teaSurface;  // 찻잔 안 차 수면 (납작한 원기둥, TeaCup2의 자식)
    public float streamWidth = 0.012f;

    void Update()
    {
        float phase = Mathf.Clamp01((Time.timeSinceLevelLoad % 6f - 1f) / 4f);
        float pour = Mathf.Sin(Mathf.PI * phase);   // TeapotLidMove와 같은 계산

        // 1) 물줄기: 많이 기울었을 때만 보이고, 주둥이 끝에서 차 수면까지 늘인다
        bool pouring = pour > 0.6f;
        stream.gameObject.SetActive(pouring);
        if (pouring)
        {
            Vector3 a = spoutTip.position;
            Vector3 b = teaSurface.position;
            stream.position = (a + b) * 0.5f;
            stream.up = (a - b).normalized;
            stream.localScale = new Vector3(streamWidth, Vector3.Distance(a, b) * 0.5f, streamWidth);
        }

        // 2) 차 수면: 따르는 동안(phase 0.3~0.7) 차오르고, 다음 주기 처음 1초 동안 비어 있다
        float fill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, phase));
        if (Time.timeSinceLevelLoad % 6f < 1f) fill = 0f;
        float y = Mathf.Lerp(-0.30f, 0.10f, fill);   // 찻잔 바닥 근처 -> 입구 아래
        float r = Mathf.Lerp(0.33f, 0.64f, fill);    // 찻잔 안쪽은 아래가 좁고 위가 넓다
        teaSurface.localPosition = new Vector3(0f, y, 0f);
        teaSurface.localScale = new Vector3(r * 2f, 0.005f, r * 2f);
        teaSurface.gameObject.SetActive(fill > 0.01f);
    }
}
