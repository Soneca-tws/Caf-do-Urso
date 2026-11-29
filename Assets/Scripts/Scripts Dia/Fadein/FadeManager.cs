using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class FadeManager : MonoBehaviour
{
    public static FadeManager Instancia;

    [Header("Interface")]
    public CanvasGroup fadePanel; // Arraste a sua TelaPreta para cá
    public float tempoFade = 1.5f;

    [Header("Cena da Noite")]
    public string nomeCenaNoite = "CenaShooter";

    [HideInInspector] public bool fadeInAutomatico = true;

    private Coroutine rotinaAtual;

    private void Awake()
    {
        Instancia = this;

        if (fadePanel != null)
        {
            fadePanel.alpha = 1f;
            fadePanel.blocksRaycasts = true;
        }
    }

    private void Start()
    {
        if (fadePanel != null && fadeInAutomatico)
        {
            RevelarCena();
        }
    }

    public void RevelarCena()
    {
        if (fadePanel == null) return;

        if (rotinaAtual != null) StopCoroutine(rotinaAtual);
        rotinaAtual = StartCoroutine(FadeRotina(fadePanel.alpha, 0f, false));
    }

    public void TransicaoParaNoite()
    {
        if (fadePanel == null) return;

        if (rotinaAtual != null) StopCoroutine(rotinaAtual);
        rotinaAtual = StartCoroutine(FadeRotina(fadePanel.alpha, 1f, true));
    }

    private IEnumerator FadeRotina(float inicio, float fim, bool carregarCena = false)
    {
        float tempoDecorrido = 0f;

        if (fim > 0f) fadePanel.blocksRaycasts = true;

        while (tempoDecorrido < tempoFade)
        {
            tempoDecorrido += Time.deltaTime;
            fadePanel.alpha = Mathf.Lerp(inicio, fim, tempoDecorrido / tempoFade);
            yield return null;
        }

        fadePanel.alpha = fim;

        if (fim == 0f) fadePanel.blocksRaycasts = false;

        if (carregarCena)
        {
            SceneManager.LoadScene(nomeCenaNoite);
        }
    }
}