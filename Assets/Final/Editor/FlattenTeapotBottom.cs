using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

// 메뉴: Tools > Final > Flatten Teapot Bottom
// 선택한 ProBuilder 메시(선택이 없으면 "Teapot")의 아래쪽 정점을 같은 높이로 모아 바닥을 평평하게 만든다.
// Ctrl+Z로 되돌릴 수 있음
public static class FlattenTeapotBottom
{
    const float CutRatio = 0.12f; // 아래에서 전체 높이의 12%를 잘라낸 높이로 평평하게

    [MenuItem("Tools/Final/Flatten Teapot Bottom")]
    static void Flatten()
    {
        ProBuilderMesh pb = null;
        if (Selection.activeGameObject != null) pb = Selection.activeGameObject.GetComponent<ProBuilderMesh>();
        if (pb == null)
        {
            GameObject go = GameObject.Find("Teapot");
            if (go != null) pb = go.GetComponent<ProBuilderMesh>();
        }
        if (pb == null)
        {
            EditorUtility.DisplayDialog("Flatten Teapot Bottom", "ProBuilder 주전자를 선택하고 다시 눌러 주세요.", "OK");
            return;
        }

        Undo.RecordObject(pb, "Flatten Teapot Bottom");
        var positions = new List<Vector3>(pb.positions);
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var p in positions) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
        float cut = minY + (maxY - minY) * CutRatio;

        int moved = 0;
        for (int i = 0; i < positions.Count; i++)
        {
            if (positions[i].y < cut)
            {
                positions[i] = new Vector3(positions[i].x, cut, positions[i].z);
                moved++;
            }
        }

        pb.positions = positions;
        pb.ToMesh();
        pb.Refresh();
        EditorUtility.SetDirty(pb);
        Debug.Log($"Flatten Teapot Bottom: 정점 {moved}개를 평평하게 모았어요.");
    }
}
