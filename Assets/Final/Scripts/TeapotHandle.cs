using System.Collections.Generic;
using UnityEngine;

// [기말] 곡면 메시: 주전자 손잡이
// 3차 베지어 곡선을 따라 단면(타원)을 쓸어서 관 모양 곡면을 만든다.
//  - 곡선을 따라 단면 방향이 비틀리지 않도록 평행 이동 프레임(parallel transport)을 계산
//  - 반지름을 2차 베지어로 바꿔 양 끝은 가늘고 가운데는 두껍게
//  - 단면을 타원(flatten)으로 납작하게 만들어 실제 손잡이처럼 보이게
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TeapotHandle : MonoBehaviour
{
    [Header("곡선 제어점 (로컬 좌표)")]
    public Vector3 p0 = new Vector3(0f, 0.22f, 0f);
    public Vector3 p1 = new Vector3(-0.38f, 0.34f, 0f);
    public Vector3 p2 = new Vector3(-0.38f, -0.16f, 0f);
    public Vector3 p3 = new Vector3(0f, -0.08f, 0f);

    [Header("분할 수")]
    [Range(4, 64)] public int pathSegments = 24;   // 곡선 방향
    [Range(3, 32)] public int radialSegments = 12; // 단면 둘레

    [Header("굵기")]
    public float radiusStart = 0.035f;
    public float radiusMid = 0.055f;
    public float radiusEnd = 0.03f;
    [Range(0.3f, 1f)] public float flatten = 0.6f;  // 1 = 원, 작을수록 납작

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

    Vector3 Bezier(float t)
    {
        float u = 1f - t;
        return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
    }

    Vector3 BezierTangent(float t)
    {
        float u = 1f - t;
        Vector3 d = 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
        return d.sqrMagnitude < 1e-8f ? Vector3.right : d.normalized;
    }

    // 반지름: 2차 베지어 (시작 -> 가운데 -> 끝)
    float Radius(float t)
    {
        float u = 1f - t;
        return u * u * radiusStart + 2f * u * t * radiusMid + t * t * radiusEnd;
    }

    void Build()
    {
        int ring = radialSegments + 1; // 이음매 정점을 한 번 더 넣어 UV가 끊기지 않게
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        // 첫 프레임: 접선에 수직인 아무 방향
        Vector3 T = BezierTangent(0f);
        Vector3 N = Vector3.Cross(T, Vector3.forward);
        if (N.sqrMagnitude < 1e-6f) N = Vector3.Cross(T, Vector3.up);
        N.Normalize();

        for (int i = 0; i <= pathSegments; i++)
        {
            float t = (float)i / pathSegments;
            Vector3 newT = BezierTangent(t);
            // 평행 이동: 이전 접선에서 새 접선으로 돌린 만큼 N도 같이 돌린다 (비틀림 방지)
            N = Quaternion.FromToRotation(T, newT) * N;
            T = newT;
            Vector3 B = Vector3.Cross(T, N).normalized;

            Vector3 c = Bezier(t);
            float r = Radius(t);
            for (int j = 0; j < ring; j++)
            {
                float a = (float)j / radialSegments * Mathf.PI * 2f;
                Vector3 offset = N * Mathf.Cos(a) * r + B * Mathf.Sin(a) * r * flatten;
                verts.Add(c + offset);
                uvs.Add(new Vector2((float)j / radialSegments, t));
            }
        }

        for (int i = 0; i < pathSegments; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int a = i * ring + j;
                int b = a + ring;
                tris.Add(a); tris.Add(a + 1); tris.Add(b);
                tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
            }
        }

        if (mesh == null)
        {
            mesh = new Mesh { name = "TeapotHandle" };
            mesh.hideFlags = HideFlags.DontSave;
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(p0, p1); Gizmos.DrawLine(p2, p3);
        foreach (var p in new[] { p0, p1, p2, p3 }) Gizmos.DrawSphere(p, 0.015f);
    }
}
