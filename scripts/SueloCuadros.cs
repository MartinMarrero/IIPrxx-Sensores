using UnityEngine;

public class SueloCuadros : MonoBehaviour
{
    [SerializeField] int repeticiones = 20;

    void Start()
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        Color a = new Color(0.25f, 0.45f, 0.25f);
        Color b = new Color(0.35f, 0.60f, 0.35f);
        tex.SetPixels(new[] { a, b, b, a });
        tex.Apply();

        var r = GetComponent<Renderer>();
        r.material.mainTexture = tex;
        r.material.mainTextureScale = new Vector2(repeticiones, repeticiones);
    }
}