using System.Collections;
using UnityEngine;
using PrimeTween;

public class LaUrsaVisual : MonoBehaviour
{
    [Header("Alvo Visual (Opcional - busca o SpriteRenderer filho)")]
    [SerializeField] private Transform alvoVisual;

    [Header("Intervalo Entre Tremidas (Segundos)")]
    [SerializeField] private float intervaloMinimo = 1.6f;
    [SerializeField] private float intervaloMaximo = 4.2f;
    [Range(0f, 1f)]
    [Tooltip("Chance de dar duas tremidinhas rápidas seguidas.")]
    [SerializeField] private float chanceEspasmoDuplo = 0.35f;

    [Header("Intensidade do Tremor (Unidades de Mundo)")]
    [SerializeField] private Vector3 forcaTremorPosicao = new Vector3(0.045f, 0.015f, 0f);
    [Tooltip("Leve inclinação em graus na cabeça/corpo durante o espasmo.")]
    [SerializeField] private float inclinacaoTremorZ = 2.5f;
    [SerializeField] private float duracaoTremor = 0.26f;
    [SerializeField] private float frequenciaTremor = 26f;

    private Vector3 posicaoBase;
    private Vector3 rotacaoBase;
    private bool inicializado = false;

    private Tween tweenPosicao;
    private Tween tweenRotacao;
    private Coroutine rotinaTremor;

    private void Awake()
    {
        Inicializar();
    }

    private void Inicializar()
    {
        if (inicializado) return;

        if (alvoVisual == null)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>(true);
            alvoVisual = sr != null ? sr.transform : transform;
        }

        posicaoBase = alvoVisual.localPosition;
        rotacaoBase = alvoVisual.localEulerAngles;
        inicializado = true;
    }

    private void OnEnable()
    {
        Inicializar();
        ResetarTransform();
        rotinaTremor = StartCoroutine(LoopTremores());
    }

    private void OnDisable()
    {
        if (rotinaTremor != null)
        {
            StopCoroutine(rotinaTremor);
            rotinaTremor = null;
        }

        PararTweens();
        ResetarTransform();
    }

    private IEnumerator LoopTremores()
    {
        // Pequena pausa inicial para a primeira tremida acontecer logo após a tela clarear
        yield return new WaitForSeconds(Random.Range(0.7f, 1.4f));

        while (true)
        {
            DispararTremida();
            yield return new WaitForSeconds(duracaoTremor);

            if (Random.value < chanceEspasmoDuplo)
            {
                yield return new WaitForSeconds(0.1f);
                DispararTremida();
                yield return new WaitForSeconds(duracaoTremor);
            }

            float espera = Random.Range(
                Mathf.Max(0.2f, intervaloMinimo),
                Mathf.Max(intervaloMinimo, intervaloMaximo)
            );
            yield return new WaitForSeconds(espera);
        }
    }

    public void DispararTremida()
    {
        if (alvoVisual == null) return;

        PararTweens();
        ResetarTransform();

        if (forcaTremorPosicao.sqrMagnitude > 0f)
        {
            tweenPosicao = Tween.ShakeLocalPosition(
                alvoVisual,
                forcaTremorPosicao,
                duracaoTremor,
                frequency: frequenciaTremor,
                enableFalloff: true
            ).OnComplete(() =>
            {
                if (alvoVisual != null) alvoVisual.localPosition = posicaoBase;
            });
        }

        if (Mathf.Abs(inclinacaoTremorZ) > 0.01f)
        {
            tweenRotacao = Tween.ShakeLocalRotation(
                alvoVisual,
                new Vector3(0f, 0f, inclinacaoTremorZ),
                duracaoTremor,
                frequency: frequenciaTremor,
                enableFalloff: true
            ).OnComplete(() =>
            {
                if (alvoVisual != null) alvoVisual.localEulerAngles = rotacaoBase;
            });
        }
    }

    private void PararTweens()
    {
        if (tweenPosicao.isAlive) tweenPosicao.Stop();
        if (tweenRotacao.isAlive) tweenRotacao.Stop();
    }

    private void ResetarTransform()
    {
        if (alvoVisual == null) return;
        alvoVisual.localPosition = posicaoBase;
        alvoVisual.localEulerAngles = rotacaoBase;
    }
}