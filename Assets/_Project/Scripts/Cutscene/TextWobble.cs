/*
 * Program:        Echoes of Guilt
 * File:           TextWobble.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-05
 * Description:    Makes text in the textbox wobble or shake
 * External Code:  https://gist.github.com/nndwn/5a6193474da03f20a71c0c184689457c
 *
 * Revision History:
 *   2026-11-30  Ernets Kukurudziak          Logic added (copied)
 */

using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class TextWobble : MonoBehaviour
{
    [Header("Position")]
    public float amplitude = 1.5f;
    public float speed = 6f; 

    [Header("Rotation")]
    public float rotationAmount = 3f; 

    [Header("Shake")]
    [Range(0f, 1f)] public float jitter = 0f;

    TMP_Text text;

    void Awake() => text = GetComponent<TMP_Text>();

    float N(float t, float seed) =>
        (Mathf.PerlinNoise(t, seed) - 0.5f) * 2f;

    void LateUpdate()
    {
        if (amplitude <= 0f && rotationAmount <= 0f) return;

        text.ForceMeshUpdate();
        var info = text.textInfo;
        float t = Time.unscaledTime * speed;

        for (int i = 0; i < info.characterCount; i++)
        {
            if (i >= text.maxVisibleCharacters) break;
            var c = info.characterInfo[i];
            if (!c.isVisible) continue;

            var verts = info.meshInfo[c.materialReferenceIndex].vertices;
            int v = c.vertexIndex;
            Vector3 center = (verts[v] + verts[v + 2]) * 0.5f;

            float seed = i * 7.31f;
            Vector3 off = new Vector3(N(t, seed), N(t, seed + 100f), 0f) * amplitude;
            if (jitter > 0f)
                off += (Vector3)(Random.insideUnitCircle * amplitude * jitter);

            var rot = Quaternion.Euler(0f, 0f, N(t, seed + 200f) * rotationAmount);

            for (int j = 0; j < 4; j++)
                verts[v + j] = rot * (verts[v + j] - center) + center + off;
        }

        for (int m = 0; m < info.meshInfo.Length; m++)
        {
            info.meshInfo[m].mesh.vertices = info.meshInfo[m].vertices;
            text.UpdateGeometry(info.meshInfo[m].mesh, m);
        }
    }
}