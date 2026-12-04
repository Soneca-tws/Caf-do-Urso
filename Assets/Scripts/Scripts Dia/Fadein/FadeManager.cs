using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using PrimeTween;

public class FadeManager : MonoBehaviour
{
    public static FadeManager Instancia;

    [Header("Interface")]
    public CanvasGroup fadePanel; // Arraste a sua TelaPreta para cá
    public float tempoFade = 1.5f;

    [Header("Imagem na Tela Preta")]
    [Tooltip("Imagem filha da TelaPreta que vai aparecer, sumir e reaparecer durante os interlúdios.")]
    public Image imagemInterludio;
    [Range(0f, 1f)] public float alphaMaximoPiscada = 1f;
    [Tooltip("Tempo para a imagem surgir e sumir (fade in / fade out).")]
    public float duracaoTransicaoPiscada = 0.6f;
    [Tooltip("Quanto tempo ela fica totalmente visível antes de sumir.")]
    public float tempoVisivel = 0.8f;
    [Tooltip("Quanto tempo ela fica totalmente apagada antes de reaparecer.")]
    public float tempoApagada = 0.5f;

    [Header("Cena da Noite")]
    public string nomeCenaNoite = "CenaShooter";

    [HideInInspector] public bool fadeInAutomatico = true;

    private Coroutine rotinaAtual;
    private Tween tweenDelayImagem;
    private Sequence sequenciaPiscada;

    private void Awake()
    {
        Instancia = this;

        if (fadePanel != null)
        {
            fadePanel.alpha = 1f;
            fadePanel.blocksRaycasts = true;
        }

        PararImagemInterludio();
    }

    private void Start()
    {
        if (fadePanel != null && fadeInAutomatico)
        {
            RevelarCena();
        }
    }

    public void IniciarImagemInterludio(float atrasoEmSegundos)
    {
        if (imagemInterludio == null) return;

        PararImagemInterludio();

        if (atrasoEmSegundos > 0f)
        {
            tweenDelayImagem = Tween.Delay(atrasoEmSegundos, ComecarAPiscar);
        }
        else
        {
            ComecarAPiscar();
        }
    }

    private void ComecarAPiscar()
    {
        if (imagemInterludio == null) return;

        imagemInterludio.gameObject.SetActive(true);
        Color cor = imagemInterludio.color;
        cor.a = 0f;
        imagemInterludio.color = cor;

        // Sequência em loop infinito: Aparece -> Espera visível -> Some -> Espera apagada -> Repete
        sequenciaPiscada = Sequence.Create(cycles: -1)
            .Chain(Tween.Alpha(imagemInterludio, alphaMaximoPiscada, duracaoTransicaoPiscada, Ease.InOutSine))
            .ChainDelay(tempoVisivel)
            .Chain(Tween.Alpha(imagemInterludio, 0f, duracaoTransicaoPiscada, Ease.InOutSine))
            .ChainDelay(tempoApagada);
    }

    public void PararImagemInterludio()
    {
        tweenDelayImagem.Stop();
        sequenciaPiscada.Stop();

        if (imagemInterludio != null)
        {
            Color cor = imagemInterludio.color;
            cor.a = 0f;
            imagemInterludio.color = cor;
            imagemInterludio.gameObject.SetActive(false);
        }
    }

    public void EscurecerCena(Action aoConcluir = null)
    {
        if (fadePanel == null)
        {
            aoConcluir?.Invoke();
            return;
        }

        if (rotinaAtual != null) StopCoroutine(rotinaAtual);
        rotinaAtual = StartCoroutine(FadeRotina(fadePanel.alpha, 1f, false, aoConcluir));
    }

    public void RevelarCena()
    {
        if (fadePanel == null) return;

        PararImagemInterludio();

        if (rotinaAtual != null) StopCoroutine(rotinaAtual);
        rotinaAtual = StartCoroutine(FadeRotina(fadePanel.alpha, 0f, false, null));
    }

    public void TransicaoParaNoite()
    {
        PararImagemInterludio();

        if (fadePanel == null)
        {
            SceneManager.LoadScene(nomeCenaNoite);
            return;
        }

        if (rotinaAtual != null) StopCoroutine(rotinaAtual);
        rotinaAtual = StartCoroutine(FadeRotina(fadePanel.alpha, 1f, true, null));
    }

    private IEnumerator FadeRotina(float inicio, float fim, bool carregarCena, Action aoConcluir)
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

        aoConcluir?.Invoke();

        if (carregarCena)
        {
            SceneManager.LoadScene(nomeCenaNoite);
        }
    }

    private void OnDestroy()
    {
        tweenDelayImagem.Stop();
        sequenciaPiscada.Stop();
    }
}