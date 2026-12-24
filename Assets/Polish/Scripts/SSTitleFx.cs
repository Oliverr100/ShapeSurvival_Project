using TMPro;
using UnityEngine;

/// <summary>POLISH: animated title text - letters drop in one by one, then gently wave, with a light shimmer running across.</summary>
public class SSTitleFx : MonoBehaviour
{
    public float Delay;
    public float Amp = 5f;
    public float Speed = 2f;
    public float Phase;
    public float Drop = 140f;
    public bool Shimmer = true;

    TMP_Text _t;
    float _born;

    void Awake()
    {
        _t = GetComponent<TMP_Text>();
        _born = Time.unscaledTime;
    }

    public void Restart() { _born = Time.unscaledTime; }

    void LateUpdate()
    {
        if (_t == null) return;
        _t.ForceMeshUpdate();
        var ti = _t.textInfo;
        float now = Time.unscaledTime;
        float life = now - _born;
        int count = ti.characterCount;
        float hl = Mathf.Repeat(now * 7f, count + 14f) - 4f;
        Color32 baseCol = _t.color;
        for (int i = 0; i < count; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int mi = ci.materialReferenceIndex, vi = ci.vertexIndex;
            var verts = ti.meshInfo[mi].vertices;
            var cols = ti.meshInfo[mi].colors32;
            float k = Mathf.Clamp01((life - Delay - i * 0.055f) / 0.55f);
            float e = SSTheme.BackOut(k);
            float drop = (1f - e) * Drop;
            float wave = Mathf.Sin(now * Speed + i * 0.5f + Phase) * Amp * Mathf.Clamp01(life - Delay - 0.6f);
            Vector3 off = new Vector3(0f, wave + drop, 0f);
            Vector3 mid = (verts[vi] + verts[vi + 2]) * 0.5f;
            float sc = Mathf.Lerp(1.6f, 1f, SSTheme.EaseOut(k));
            for (int j = 0; j < 4; j++) verts[vi + j] = mid + (verts[vi + j] - mid) * sc + off;
            float bright = Shimmer ? Mathf.Exp(-(i - hl) * (i - hl) / 3f) * 0.55f : 0f;
            Color32 c = Color32.Lerp(baseCol, new Color32(255, 255, 255, 255), bright);
            c.a = (byte)(baseCol.a * Mathf.Clamp01(k * 2f));
            for (int j = 0; j < 4; j++) cols[vi + j] = c;
        }
        _t.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }
}
