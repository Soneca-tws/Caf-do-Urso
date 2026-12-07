using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PrimeTween;

public class CoffeeHUDManager : MonoBehaviour
{
    public static CoffeeHUDManager Instance { get; private set; }

    [Header("Referências de UI")]
    [Tooltip("Objeto pai no canto superior direito (pode conter o texto e um ícone de saca/caixa).")]
    [SerializeField] private GameObject containerContador;
    [Tooltip("TextMeshProUGUI que exibirá a quantidade coletada.")]
    [SerializeField] private TMP_Text textoContadorCafe;

    [Header("Formatação")]
    [Tooltip("{0} será substituído pela quantidade total (ex: 'Caixas: {0}').")]
    [SerializeField] private string formatoTexto = "Caixas: {0}";

    [Header("Tempos e Animação (PrimeTween)")]
    [Tooltip("Tempo para o número aparecer na tela (fade-in).")]
    [SerializeField] private float duracaoFadeEntrada = 0.2f;
    [Tooltip("Quanto tempo o número fica visível antes de começar a sumir.")]
    [SerializeField] private float tempoVisivel = 1.8f;
    [Tooltip("Tempo para o número desaparecer suavemente (fade-out).")]
    [SerializeField] private float duracaoFadeSaida = 0.35f;
    [Tooltip("Força do pulso de escala quando a contagem aumenta.")]
    [SerializeField] private Vector3 forcaPulsoEscala = new Vector3(0.28f, 0.28f, 0f);

    [Header("Áudio (Opcional)")]
    [SerializeField] private AudioClip somColetaCafe;

    private int totalCafeColetado = 0;
    private CanvasGroup canvasGroup;

    private Tween tweenAlpha;
    private Tween tweenEscala;
    private Tween tweenDelaySumir;

    public int TotalCafeColetado => totalCafeColetado;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (containerContador == null && textoContadorCafe != null)
        {
            containerContador = textoContadorCafe.gameObject;
        }

        if (containerContador != null)
        {
            if (!containerContador.TryGetComponent(out canvasGroup))
            {
                canvasGroup = containerContador.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            containerContador.SetActive(false);
        }
    }

    public void AdicionarCafe(int quantidade)
    {
        totalCafeColetado = Mathf.Max(0, totalCafeColetado + quantidade);

        if (somColetaCafe != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSFX(somColetaCafe);
        }

        ExibirEAtualizarContador();
    }

    public void RemoverCafe(int quantidade)
    {
        totalCafeColetado = Mathf.Max(0, totalCafeColetado - quantidade);
        ExibirEAtualizarContador();
    }

    private void ExibirEAtualizarContador()
    {
        if (textoContadorCafe != null)
        {
            textoContadorCafe.text = string.Format(formatoTexto, totalCafeColetado);
        }

        if (containerContador == null || canvasGroup == null) return;

        PararTweens();

        containerContador.SetActive(true);

        float duracaoEntrada = Mathf.Max(0.01f, duracaoFadeEntrada);
        tweenAlpha = Tween.Alpha(canvasGroup, 1f, duracaoEntrada, Ease.OutQuad);

        Transform alvoEscala = textoContadorCafe != null ? textoContadorCafe.transform : containerContador.transform;
        alvoEscala.localScale = Vector3.one;
        tweenEscala = Tween.PunchScale(alvoEscala, forcaPulsoEscala, 0.24f, frequency: 10);

        tweenDelaySumir = Tween.Delay(duracaoEntrada + Mathf.Max(0.1f, tempoVisivel), () =>
        {
            tweenAlpha = Tween.Alpha(canvasGroup, 0f, Mathf.Max(0.05f, duracaoFadeSaida), Ease.InQuad).OnComplete(() =>
            {
                if (containerContador != null)
                {
                    containerContador.SetActive(false);
                }
            });
        });
    }

    private void PararTweens()
    {
        if (tweenAlpha.isAlive) tweenAlpha.Stop();
        if (tweenEscala.isAlive) tweenEscala.Stop();
        if (tweenDelaySumir.isAlive) tweenDelaySumir.Stop();
    }

    private void OnDisable()
    {
        PararTweens();
    }
}