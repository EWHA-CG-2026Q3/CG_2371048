using System.Collections.Generic;
using UnityEngine;

// [기말] 코드 메시: 아치 다리
// 판자, 옆 보, 난간 기둥, 손잡이를 모두 상자(box)로 만들고
// 상자의 면마다 정점을 따로 만들어(정점 분할) 모서리가 각지게 보이게 한다.
// plankCount, postCount를 Inspector에서 바꾸면 다리 형태가 바뀐다.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ArchBridge : MonoBehaviour
{
    [Header("개수 (바꾸면 형태가 바뀜)")]
    [Range(3, 40)] public int plankCount = 14;   // 판자 수
    [Range(0, 12)] public int postCount = 4;     // 한쪽 난간 기둥 수 (0이면 난간 없음)

    [Header("크기 (m)")]
    public float length = 6f;          // 다리 전체 길이 (X축)
    public float width = 1.4f;         // 다리 폭 (Z축)
    public float archHeight = 0.9f;    // 가운데가 솟는 높이
    public float plankThickness = 0.08f;
    public float plankGap = 0.03f;     // 판자 사이 틈
    public float beamHeight = 0.18f;   // 옆 보 높이
    public float railHeight = 0.7f;    // 난간 높이

    [Header("UV")]
    public float uvPerMeter = 1f;      // 1m에 텍스처 몇 번 반복할지

    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();
    Mesh mesh;
    bool dirty = true;

    void OnEnable() { dirty = false; Build(); }   // 장면을 열자마자 바로 메시를 만든다
    void OnValidate() { dirty = true; }

    void Update()
    {
        if (!dirty) return;
        dirty = false;
        Build();
    }

    // 아치 곡선: t(0~1) -> 다리 위 중심선의 점. y = h * sin(pi * t)
    Vector3 ArchPoint(float t)
    {
        float x = (t - 0.5f) * length;
        float y = archHeight * Mathf.Sin(Mathf.PI * t);
        return new Vector3(x, y, 0f);
    }

    // 아치 곡선의 접선 방향 (미분: dx/dt = L, dy/dt = h*pi*cos(pi*t))
    Vector3 ArchTangent(float t)
    {
        return new Vector3(length, archHeight * Mathf.PI * Mathf.Cos(Mathf.PI * t), 0f).normalized;
    }

    float ArcLength()
    {
        float sum = 0f;
        Vector3 prev = ArchPoint(0f);
        for (int i = 1; i <= 64; i++)
        {
            Vector3 p = ArchPoint(i / 64f);
            sum += Vector3.Distance(prev, p);
            prev = p;
        }
        return sum;
    }

    void Build()
    {
        verts.Clear(); uvs.Clear(); tris.Clear();

        Vector3 az = Vector3.forward; // 다리 폭 방향
        float plankLen = ArcLength() / plankCount;

        // 1) 판자: 아치를 따라 plankCount개를 놓고, 접선 방향으로 기울인다
        for (int i = 0; i < plankCount; i++)
        {
            float t = (i + 0.5f) / plankCount;
            Vector3 ax = ArchTangent(t);
            Vector3 ay = Vector3.Cross(az, ax).normalized;
            Vector3 half = new Vector3(Mathf.Max(0.01f, plankLen - plankGap) * 0.5f,
                                       plankThickness * 0.5f, width * 0.5f);
            AddBox(ArchPoint(t), ax, ay, az, half);
        }

        // 2) 옆 보: 판자 아래 양옆에서 아치를 따라 이어지는 나무 보
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 zOff = az * side * (width * 0.5f + 0.06f);
            for (int i = 0; i < plankCount; i++)
            {
                Vector3 a = ArchPoint((float)i / plankCount);
                Vector3 b = ArchPoint((float)(i + 1) / plankCount);
                Vector3 ax = (b - a).normalized;
                Vector3 ay = Vector3.Cross(az, ax).normalized;
                Vector3 c = (a + b) * 0.5f - ay * (beamHeight * 0.5f - plankThickness * 0.5f) + zOff;
                AddBox(c, ax, ay, az, new Vector3(Vector3.Distance(a, b) * 0.5f + 0.01f, beamHeight * 0.5f, 0.06f));
            }
        }

        // 3) 난간: 기둥 postCount개 + 기둥 사이를 잇는 손잡이
        if (postCount >= 2)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 zOff = az * side * (width * 0.5f + 0.06f);
                for (int k = 0; k < postCount; k++)
                {
                    float t = Mathf.Lerp(0.04f, 0.96f, (float)k / (postCount - 1));
                    Vector3 basePt = ArchPoint(t) + zOff;
                    AddBox(basePt + Vector3.up * railHeight * 0.5f, Vector3.right, Vector3.up, az,
                           new Vector3(0.05f, railHeight * 0.5f, 0.05f));
                }
                int railSegs = (postCount - 1) * 4;
                for (int i = 0; i < railSegs; i++)
                {
                    float t0 = Mathf.Lerp(0.04f, 0.96f, (float)i / railSegs);
                    float t1 = Mathf.Lerp(0.04f, 0.96f, (float)(i + 1) / railSegs);
                    Vector3 a = ArchPoint(t0) + zOff + Vector3.up * railHeight;
                    Vector3 b = ArchPoint(t1) + zOff + Vector3.up * railHeight;
                    Vector3 ax = (b - a).normalized;
                    Vector3 ay = Vector3.Cross(az, ax).normalized;
                    AddBox((a + b) * 0.5f, ax, ay, az, new Vector3(Vector3.Distance(a, b) * 0.5f + 0.01f, 0.035f, 0.04f));
                }
            }
        }

        if (mesh == null)
        {
            mesh = new Mesh { name = "ArchBridge" };
            mesh.hideFlags = HideFlags.DontSave;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();   // 면마다 정점이 분리돼 있어 각진 법선이 됨
        mesh.RecalculateTangents();  // Normal Map용
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        // 걸어서 건널 수 있게 같은 메시로 충돌체를 만든다
        MeshCollider col = GetComponent<MeshCollider>();
        if (col == null) col = gameObject.AddComponent<MeshCollider>();
        col.sharedMesh = null;
        col.sharedMesh = mesh;
    }

    // 중심 c, 세 축(ax, ay, az), 반 크기 h인 상자: 6면 x 정점 4개 = 정점 24개, 삼각형 12개
    void AddBox(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h)
    {
        AddFace(c + ax * h.x,  ax, az * h.z, ay * h.y);
        AddFace(c - ax * h.x, -ax, az * h.z, ay * h.y);
        AddFace(c + ay * h.y,  ay, ax * h.x, az * h.z);
        AddFace(c - ay * h.y, -ay, ax * h.x, az * h.z);
        AddFace(c + az * h.z,  az, ax * h.x, ay * h.y);
        AddFace(c - az * h.z, -az, ax * h.x, ay * h.y);
    }

    // 면 하나: 중심 fc, 바깥 방향 n, 반 변 u, v. UV는 실제 길이(m)에 비례해 나무결이 늘어나지 않게 함
    void AddFace(Vector3 fc, Vector3 n, Vector3 u, Vector3 v)
    {
        int s = verts.Count;
        verts.Add(fc - u - v);
        verts.Add(fc - u + v);
        verts.Add(fc + u + v);
        verts.Add(fc + u - v);

        float lu = u.magnitude * 2f * uvPerMeter;
        float lv = v.magnitude * 2f * uvPerMeter;
        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, lv));
        uvs.Add(new Vector2(lu, lv));
        uvs.Add(new Vector2(lu, 0));

        // Unity는 시계 방향이 앞면: 계산한 면 방향이 n과 반대면 순서를 뒤집는다
        Vector3 faceN = Vector3.Cross(verts[s + 1] - verts[s], verts[s + 2] - verts[s]);
        if (Vector3.Dot(faceN, n) >= 0f)
            tris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        else
            tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
    }
}
