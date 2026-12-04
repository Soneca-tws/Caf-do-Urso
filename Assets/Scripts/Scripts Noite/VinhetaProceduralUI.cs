using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class VinhetaProceduralUI : MonoBehaviour
{
    [Header("Ajuste Fino da Borda")]
    [Tooltip("Onde a sombra começa a aparecer (0.75 = mantém 75% da tela totalmente limpa).")]
    [Range(0.5f, 0.95f)] [SerializeField] private float inicioBorda = 0.74f;

    [Tooltip("Onde a sombra atinge o limite máximo nos cantos.")]
    [Range(1.0f, 1.6f)] [SerializeField] private float fimBorda = 1.32f;

    [Tooltip("Suaviza a transição para evitar marcação dura (valores maiores deixam mais sutil).")]
    [Range(1.0f, 4.0f)] [SerializeField] private float suavidade = 2.3f;

    [Tooltip("Opacidade máxima nas pontas dos cantos (evita preto chapado).")]
    [Range(0.1f, 1.0f)] [SerializeField] private float intensidadeMaxima = 0.55f;

    [SerializeField] private Color corBordas = Color.black;

    private Texture2D texturaGerada;
    private Sprite spriteGerado;

    private void OnEnable()
    {
        AtualizarVinheta();
    }

    private void OnValidate()
    {
        AtualizarVinheta();
    }

    public void AtualizarVinheta()
    {
        Image img = GetComponent<Image>();
        if (img == null) return;

        img.raycastTarget = false;
        img.type = Image.Type.Simple;

        LimparRecursos();
        img.sprite = CriarSpriteVinheta();
    }

    private Sprite CriarSpriteVinheta()
    {
        const int tamanho = 256;
        texturaGerada = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        // Formato retangular com cantos arredondados para acompanhar telas 16:9 sem invadir o topo/base
        const float arredondamento = 3.2f;
        float limiteFinal = Mathf.Max(inicioBorda + 0.05f, fimBorda);

        for (int y = 0; y < tamanho; y++)
        {
            float ny = Mathf.Abs((y / (float)(tamanho - 1)) * 2f - 1f);

            for (int x = 0; x < tamanho; x++)
            {
                float nx = Mathf.Abs((x / (float)(tamanho - 1)) * 2f - 1f);

                float distancia = Mathf.Pow(
                    Mathf.Pow(nx, arredondamento) + Mathf.Pow(ny, arredondamento),
                    1f / arredondamento
                );

                float t = Mathf.Clamp01((distancia - inicioBorda) / (limiteFinal - inicioBorda));
                float alpha = Mathf.Pow(t, suavidade) * intensidadeMaxima;

                Color pixel = corBordas;
                pixel.a = alpha;
                texturaGerada.SetPixel(x, y, pixel);
            }
        }

        texturaGerada.Apply();
        spriteGerado = Sprite.Create(texturaGerada, new Rect(0f, 0f, tamanho, tamanho), new Vector2(0.5f, 0.5f));
        return spriteGerado;
    }

    private void LimparRecursos()
    {
        if (spriteGerado != null)
        {
            if (Application.isPlaying) Destroy(spriteGerado);
            else DestroyImmediate(spriteGerado);
            spriteGerado = null;
        }

        if (texturaGerada != null)
        {
            if (Application.isPlaying) Destroy(texturaGerada);
            else DestroyImmediate(texturaGerada);
            texturaGerada = null;
        }
    }

    private void OnDestroy()
    {
        LimparRecursos();
    }
}