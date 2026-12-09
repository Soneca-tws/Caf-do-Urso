using UnityEngine;
using PrimeTween;

public class AnimacaoCaixaSom : MonoBehaviour
{
    [Header("Animação com Base Fixa (PrimeTween)")]
    [Tooltip("Quanto o topo da caixa estica para cima (0.06 = 6% da altura).")]
    [SerializeField] [Range(0.01f, 0.25f)] private float intensidadeEsticar = 0.08f;
    [Tooltip("Duração de cada subida ou descida (usado como ritmo reserva se o áudio estiver em Streaming).")]
    [SerializeField] private float duracaoBatida = 0.28f;
    [Tooltip("Atraso inicial em segundos (ex: 0 na caixa esquerda e 0.14 na direita para alternarem no ritmo).")]
    [SerializeField] private float atrasoInicial = 0f;
    [Tooltip("Afina levemente as laterais quando estica para cima, dando efeito elástico de desenho.")]
    [SerializeField] private bool manterVolume = true;

    [Header("Sincronização com a Música")]
    [Tooltip("Opcional: se vazio, conecta automaticamente à música do AudioManager.")]
    [SerializeField] private AudioSource fonteAudio;
    [Tooltip("Reage em tempo real ao volume/batida da música.")]
    [SerializeField] private bool reagirAoRitmoReal = true;
    [SerializeField] private float sensibilidadeBatida = 6f;
    [SerializeField] private float velocidadeReacao = 18f;

    private Vector3 posInicialLocal;
    private Vector3 escalaInicial;
    private float offsetBaseLocalY;
    private float fatorVerticalAtual = 1f;
    private float energiaSuavizada = 0f;

    private Tween tweenBatida;
    private Tween tweenRetorno;
    private bool animandoFallback = false;
    private readonly float[] amostrasAudio = new float[128];

    private void Awake()
    {
        posInicialLocal = transform.localPosition;
        escalaInicial = transform.localScale;
        CalcularOffsetDaBase();
    }

    private AudioSource ObterFonteMusicaAtiva()
    {
        if (fonteAudio != null) return fonteAudio;
        if (AudioManager.Instance != null) return AudioManager.Instance.FonteMusica;
        return null;
    }

    private void CalcularOffsetDaBase()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            offsetBaseLocalY = 0f;
            return;
        }

        Bounds boundsTotais = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            boundsTotais.Encapsulate(renderers[i].bounds);
        }

        Vector3 pontoBaseMundo = new Vector3(transform.position.x, boundsTotais.min.y, transform.position.z);
        Vector3 pontoBaseNoPai = transform.parent != null
            ? transform.parent.InverseTransformPoint(pontoBaseMundo)
            : pontoBaseMundo;

        offsetBaseLocalY = pontoBaseNoPai.y - posInicialLocal.y;
    }

    private void OnEnable()
    {
        AplicarDeformacaoComBaseFixa(1f);
    }

    private void Update()
    {
        AudioSource fonteAlvo = ObterFonteMusicaAtiva();
        bool musicaTocando = fonteAlvo != null && fonteAlvo.isPlaying;

        if (!musicaTocando)
        {
            if (animandoFallback || fatorVerticalAtual > 1.001f)
            {
                PararAnimacao();
            }
            return;
        }

        if (reagirAoRitmoReal)
        {
            float energiaAtual = CalcularEnergiaAudio(fonteAlvo);

            // Se o AudioClip estiver em "Streaming", GetOutputData retorna 0: ativa o pulso rítmico automático
            if (energiaAtual <= 0.0001f)
            {
                if (!animandoFallback) IniciarAnimacao();
                return;
            }

            if (animandoFallback)
            {
                animandoFallback = false;
                PararTweens();
            }

            float pulsoAlvo = Mathf.Clamp01(energiaAtual * sensibilidadeBatida);
            energiaSuavizada = Mathf.Lerp(energiaSuavizada, pulsoAlvo, Time.deltaTime * velocidadeReacao);
            AplicarDeformacaoComBaseFixa(1f + (energiaSuavizada * intensidadeEsticar));
        }
        else if (!animandoFallback)
        {
            IniciarAnimacao();
        }
    }

    private float CalcularEnergiaAudio(AudioSource fonte)
    {
        fonte.GetOutputData(amostrasAudio, 0);
        float somaQuadrados = 0f;
        for (int i = 0; i < amostrasAudio.Length; i++)
        {
            somaQuadrados += amostrasAudio[i] * amostrasAudio[i];
        }

        float rms = Mathf.Sqrt(somaQuadrados / amostrasAudio.Length);
        float volumeFonte = Mathf.Max(0.05f, fonte.volume);
        return rms / volumeFonte;
    }

    public void IniciarAnimacao()
    {
        if (animandoFallback) return;
        animandoFallback = true;

        PararTweens();

        tweenBatida = Tween.Custom(
            startValue: 1f,
            endValue: 1f + intensidadeEsticar,
            duration: duracaoBatida,
            onValueChange: valor => AplicarDeformacaoComBaseFixa(valor),
            ease: Ease.InOutSine,
            cycles: -1,
            cycleMode: CycleMode.Yoyo,
            startDelay: atrasoInicial
        );
    }

    public void PararAnimacao()
    {
        animandoFallback = false;
        energiaSuavizada = 0f;
        PararTweens();

        tweenRetorno = Tween.Custom(
            startValue: fatorVerticalAtual,
            endValue: 1f,
            duration: 0.2f,
            onValueChange: valor => AplicarDeformacaoComBaseFixa(valor),
            ease: Ease.OutQuad
        );
    }

    private void AplicarDeformacaoComBaseFixa(float fatorY)
    {
        fatorVerticalAtual = fatorY;

        float fatorLateral = manterVolume ? 1f - ((fatorY - 1f) * 0.35f) : 1f;

        transform.localScale = new Vector3(
            escalaInicial.x * fatorLateral,
            escalaInicial.y * fatorY,
            escalaInicial.z * fatorLateral
        );

        float novaPosY = posInicialLocal.y + offsetBaseLocalY * (1f - fatorY);
        transform.localPosition = new Vector3(posInicialLocal.x, novaPosY, posInicialLocal.z);
    }

    private void PararTweens()
    {
        if (tweenBatida.isAlive) tweenBatida.Stop();
        if (tweenRetorno.isAlive) tweenRetorno.Stop();
    }

    private void OnDisable()
    {
        animandoFallback = false;
        PararTweens();
    }
}