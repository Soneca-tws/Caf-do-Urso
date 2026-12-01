using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PrimeTween;

public enum EstadoMaosUI
{
    Idle,
    Tiro,
    Grab,
    Melee
}

[System.Serializable]
public class AnimacaoFramesUI
{
    [Tooltip("Lista de sprites em ordem de execução.")]
    public List<Sprite> frames = new List<Sprite>();
    [Tooltip("Velocidade de reprodução em frames por segundo.")]
    public float fps = 18f;
}

public class MaosUIManager : MonoBehaviour
{
    public static MaosUIManager Instancia { get; private set; }

    [Header("Referências de UI")]
    [Tooltip("Componente Image que exibe os sprites das mãos/arma.")]
    [SerializeField] private Image imagemMaos;
    [Tooltip("RectTransform pai usado para o balanço de caminhada e respiração.")]
    [SerializeField] private RectTransform containerBalanco;
    [Tooltip("Ajusta automaticamente o tamanho do Image para a resolução original de cada frame.")]
    [SerializeField] private bool usarTamanhoNativoPorFrame = true;

    [Header("Encaixe no Canto Inferior Direito (Evita Gap)")]
    [Tooltip("Empurra a base da mão levemente para dentro da borda (X positivo = direita, Y negativo = baixo) para não abrir fresta ao correr.")]
    [SerializeField] private Vector2 margemEncaixeCanto = new Vector2(28f, -28f);
    [SerializeField] private bool fixarPivoNoCantoInferiorDireito = true;

    [Header("Slots de Sprites das Animações")]
    [SerializeField] private Sprite frameIdle;
    [SerializeField] private AnimacaoFramesUI animacaoTiro = new AnimacaoFramesUI { fps = 20f };
    [SerializeField] private AnimacaoFramesUI animacaoGrab = new AnimacaoFramesUI { fps = 16f };
    [SerializeField] private AnimacaoFramesUI animacaoMelee = new AnimacaoFramesUI { fps = 20f };

    [Header("PrimeTween - Respiração (Idle Parado)")]
    [SerializeField] private float amplitudeRespiracaoY = 5f;
    [SerializeField] private float duracaoRespiracao = 1.2f;

    [Header("PrimeTween - Caminhada (Andando)")]
    [SerializeField] private float amplitudePassoX = 16f;
    [SerializeField] private float amplitudePassoY = 14f;
    [SerializeField] private float inclinacaoPassoZ = 2.2f;
    [SerializeField] private float tempoPasso = 0.24f;

    [Header("PrimeTween - Impactos de Ação")]
    [Tooltip("Empurrão de coice ao atirar (X, Y em pixels).")]
    [SerializeField] private Vector3 forcaCoiceTiro = new Vector3(36f, -40f, 0f);
    [SerializeField] private Vector3 forcaEscalaTiro = new Vector3(0.08f, 0.08f, 0f);
    [SerializeField] private float duracaoCoiceTiro = 0.22f;

    [Tooltip("Avanço rápido da mão ao tentar agarrar.")]
    [SerializeField] private Vector3 forcaAvancoGrab = new Vector3(-24f, 20f, 0f);
    [SerializeField] private float duracaoAvancoGrab = 0.2f;

    [Tooltip("Golpe lateral/diagonal no ataque melee.")]
    [SerializeField] private Vector3 forcaGolpeMelee = new Vector3(-35f, -15f, 0f);
    [SerializeField] private float duracaoGolpeMelee = 0.24f;

    private EstadoMaosUI estadoAtual = EstadoMaosUI.Idle;
    private AnimacaoFramesUI animacaoAtiva;
    private int frameAtual = 0;
    private float cronometroFrame = 0f;
    private bool estaAndando = false;
    private bool segurandoUltimoFrameGrab = false;

    private RectTransform rectImagem;
    private Vector2 posBaseContainer;
    private Vector3 rotBaseContainer;
    private Vector3 posBaseImagem;
    private Vector3 escalaBaseImagem;
    private Vector3 rotBaseImagem;

    private Tween tweenBalancoX;
    private Tween tweenBalancoY;
    private Tween tweenBalancoRot;
    private Tween tweenAcaoPos;
    private Tween tweenAcaoEscala;
    private Tween tweenAcaoRot;

    public EstadoMaosUI EstadoAtual => estadoAtual;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        if (imagemMaos == null)
        {
            imagemMaos = GetComponentInChildren<Image>();
        }

        if (imagemMaos != null)
        {
            rectImagem = imagemMaos.rectTransform;

            if (fixarPivoNoCantoInferiorDireito)
            {
                rectImagem.anchorMin = new Vector2(1f, 0f);
                rectImagem.anchorMax = new Vector2(1f, 0f);
                rectImagem.pivot = new Vector2(1f, 0f);
                rectImagem.anchoredPosition = Vector2.zero;
            }

            posBaseImagem = rectImagem.localPosition;
            escalaBaseImagem = rectImagem.localScale;
            rotBaseImagem = rectImagem.localEulerAngles;
        }

        if (containerBalanco == null)
        {
            containerBalanco = GetComponent<RectTransform>();
        }

        if (containerBalanco != null)
        {
            posBaseContainer = containerBalanco.anchoredPosition + margemEncaixeCanto;
            containerBalanco.anchoredPosition = posBaseContainer;
            rotBaseContainer = containerBalanco.localEulerAngles;
        }
    }

    private void Start()
    {
        VoltarParaIdle();
    }

    private void Update()
    {
        if (estadoAtual == EstadoMaosUI.Idle || animacaoAtiva == null || animacaoAtiva.frames.Count == 0)
        {
            return;
        }

        if (estadoAtual == EstadoMaosUI.Grab && segurandoUltimoFrameGrab && frameAtual >= animacaoAtiva.frames.Count - 1)
        {
            return;
        }

        cronometroFrame += Time.deltaTime;
        float intervalo = 1f / Mathf.Max(1f, animacaoAtiva.fps);

        if (cronometroFrame >= intervalo)
        {
            cronometroFrame -= intervalo;
            frameAtual++;

            if (frameAtual < animacaoAtiva.frames.Count)
            {
                AplicarSprite(animacaoAtiva.frames[frameAtual]);
            }
            else if (estadoAtual == EstadoMaosUI.Grab && segurandoUltimoFrameGrab)
            {
                frameAtual = animacaoAtiva.frames.Count - 1;
                AplicarSprite(animacaoAtiva.frames[frameAtual]);
            }
            else
            {
                VoltarParaIdle();
            }
        }
    }

    public void DefinirAndando(bool andando)
    {
        if (estaAndando == andando) return;

        estaAndando = andando;
        AtualizarTweenLocomocao();
    }

    public void TocarTiro()
    {
        segurandoUltimoFrameGrab = false;
        IniciarAnimacaoFrames(EstadoMaosUI.Tiro, animacaoTiro, "Animacao Tiro");

        if (rectImagem != null)
        {
            ResetarTransformImagem();
            tweenAcaoPos = Tween.PunchLocalPosition(rectImagem, forcaCoiceTiro, duracaoCoiceTiro, frequency: 12);
            tweenAcaoEscala = Tween.PunchScale(rectImagem, forcaEscalaTiro, duracaoCoiceTiro * 0.9f, frequency: 12);
        }
    }

    public void TocarGrab(bool segurarNoFinal = false)
    {
        segurandoUltimoFrameGrab = segurarNoFinal;
        IniciarAnimacaoFrames(EstadoMaosUI.Grab, animacaoGrab, "Animacao Grab");

        if (rectImagem != null)
        {
            ResetarTransformImagem();
            tweenAcaoPos = Tween.PunchLocalPosition(rectImagem, forcaAvancoGrab, duracaoAvancoGrab, frequency: 10);
        }
    }

    public void FinalizarGrab()
    {
        segurandoUltimoFrameGrab = false;
        if (estadoAtual == EstadoMaosUI.Grab)
        {
            VoltarParaIdle();
        }
    }

    public void TocarMelee()
    {
        segurandoUltimoFrameGrab = false;
        IniciarAnimacaoFrames(EstadoMaosUI.Melee, animacaoMelee, "Animacao Melee");

        if (rectImagem != null)
        {
            ResetarTransformImagem();
            tweenAcaoPos = Tween.PunchLocalPosition(rectImagem, forcaGolpeMelee, duracaoGolpeMelee, frequency: 10);
            tweenAcaoRot = Tween.PunchLocalRotation(rectImagem, new Vector3(0f, 0f, 12f), duracaoGolpeMelee, frequency: 10);
        }
    }

    public void VoltarParaIdle()
    {
        estadoAtual = EstadoMaosUI.Idle;
        animacaoAtiva = null;
        frameAtual = 0;
        cronometroFrame = 0f;

        AplicarSprite(frameIdle);
        AtualizarTweenLocomocao();
    }

    private void IniciarAnimacaoFrames(EstadoMaosUI novoEstado, AnimacaoFramesUI dadosAnimacao, string nomeAnimacao)
    {
        estadoAtual = novoEstado;
        animacaoAtiva = dadosAnimacao;
        frameAtual = 0;
        cronometroFrame = 0f;

        if (dadosAnimacao != null && dadosAnimacao.frames != null && dadosAnimacao.frames.Count > 0 && dadosAnimacao.frames[0] != null)
        {
            AplicarSprite(dadosAnimacao.frames[0]);
        }
        else
        {
            Debug.LogWarning($"[MaosUIManager] '{nomeAnimacao}' está sem frames atribuídos no Inspector!");
            VoltarParaIdle();
        }
    }

    private void AplicarSprite(Sprite sprite)
    {
        if (imagemMaos == null || sprite == null) return;

        imagemMaos.sprite = sprite;

        if (usarTamanhoNativoPorFrame)
        {
            imagemMaos.SetNativeSize();
        }
    }

    private void AtualizarTweenLocomocao()
    {
        if (containerBalanco == null) return;

        PararTweensLocomocao();
        containerBalanco.anchoredPosition = posBaseContainer;
        containerBalanco.localEulerAngles = rotBaseContainer;

        if (estaAndando)
        {
            containerBalanco.anchoredPosition = new Vector2(posBaseContainer.x - amplitudePassoX, posBaseContainer.y);
            tweenBalancoX = Tween.UIAnchoredPositionX(
                containerBalanco,
                posBaseContainer.x + amplitudePassoX,
                tempoPasso * 2f,
                Ease.InOutSine,
                cycles: -1,
                cycleMode: CycleMode.Yoyo
            );

            tweenBalancoY = Tween.UIAnchoredPositionY(
                containerBalanco,
                posBaseContainer.y + amplitudePassoY,
                tempoPasso,
                Ease.OutQuad,
                cycles: -1,
                cycleMode: CycleMode.Yoyo
            );

            containerBalanco.localEulerAngles = rotBaseContainer + new Vector3(0f, 0f, -inclinacaoPassoZ);
            tweenBalancoRot = Tween.LocalRotation(
                containerBalanco,
                rotBaseContainer + new Vector3(0f, 0f, inclinacaoPassoZ),
                tempoPasso * 2f,
                Ease.InOutSine,
                cycles: -1,
                cycleMode: CycleMode.Yoyo
            );
        }
        else
        {
            tweenBalancoY = Tween.UIAnchoredPositionY(
                containerBalanco,
                posBaseContainer.y + amplitudeRespiracaoY,
                duracaoRespiracao,
                Ease.InOutSine,
                cycles: -1,
                cycleMode: CycleMode.Yoyo
            );
        }
    }

    private void ResetarTransformImagem()
    {
        if (tweenAcaoPos.isAlive) tweenAcaoPos.Stop();
        if (tweenAcaoEscala.isAlive) tweenAcaoEscala.Stop();
        if (tweenAcaoRot.isAlive) tweenAcaoRot.Stop();

        if (rectImagem != null)
        {
            rectImagem.localPosition = posBaseImagem;
            rectImagem.localScale = escalaBaseImagem;
            rectImagem.localEulerAngles = rotBaseImagem;
        }
    }

    private void PararTweensLocomocao()
    {
        if (tweenBalancoX.isAlive) tweenBalancoX.Stop();
        if (tweenBalancoY.isAlive) tweenBalancoY.Stop();
        if (tweenBalancoRot.isAlive) tweenBalancoRot.Stop();
    }

    private void OnDisable()
    {
        PararTweensLocomocao();
        ResetarTransformImagem();
    }
}