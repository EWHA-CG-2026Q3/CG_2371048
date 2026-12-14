using UnityEngine;
using UnityEngine.Splines;

// Spline 경로를 따라 카메라를 움직인다.
// 1) 처음 holdTime 동안은 출발점에 멈춰 찻상(holdTarget)을 본다
// 2) insideTime까지는 경로 앞부분(정자 -> 다리 끝)을 진행 방향을 보며 지난다
// 3) 나머지 시간에는 정자(lookTarget)를 바라보며 바깥을 한 바퀴 돈다
public class CameraTour : MonoBehaviour
{
    public SplineContainer path;
    public Transform holdTarget;          // 처음에 바라볼 곳 (찻상)
    public Transform lookTarget;          // 바깥을 돌 때 바라볼 곳 (정자)
    public float holdTime = 9f;
    public float insideTime = 34f;
    public float duration = 85f;
    [Range(0, 1)] public float lookAtStart = 0.5f;   // 경로에서 한 바퀴가 시작되는 지점(비율)
    public Transform focusTarget;         // 한 바퀴 도는 중 잠깐 바라볼 곳 (폭포)
    public float focusStart = 45f, focusEnd = 55f;

    void Update()
    {
        float time = Time.timeSinceLevelLoad;
        float t;
        if (time < holdTime) t = 0f;
        else if (time < insideTime) t = Mathf.Lerp(0f, lookAtStart, (time - holdTime) / (insideTime - holdTime));
        else t = Mathf.Lerp(lookAtStart, 1f, Mathf.Clamp01((time - insideTime) / (duration - insideTime)));

        Vector3 pos = path.EvaluatePosition(t);
        Vector3 tangent = path.EvaluateTangent(t);
        transform.position = pos;

        Quaternion hold = Quaternion.LookRotation(holdTarget.position - pos, Vector3.up);   // 찻상
        Quaternion along = Quaternion.LookRotation(tangent, Vector3.up);                    // 진행 방향
        Quaternion look = Quaternion.LookRotation(lookTarget.position - pos, Vector3.up);   // 정자
        float a = Mathf.SmoothStep(0f, 1f, (time - holdTime) / 2f);                         // 출발하며 2초 동안 고개를 돌림
        float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lookAtStart - 0.07f, lookAtStart, t));   // 다리 끝에 닿기 전에 미리 정자 쪽으로 돌아봄
        Quaternion rot = Quaternion.Slerp(Quaternion.Slerp(hold, along, a), look, w);

        // focusStart~focusEnd 동안은 폭포 쪽으로 고개를 돌린다 (앞뒤 2초는 부드럽게)
        if (focusTarget != null)
        {
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Min((time - focusStart) / 2f, (focusEnd - time) / 2f));
            rot = Quaternion.Slerp(rot, Quaternion.LookRotation(focusTarget.position - pos, Vector3.up), f);
        }
        transform.rotation = rot;
    }
}
