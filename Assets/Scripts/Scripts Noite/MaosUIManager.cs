using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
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

    [Header("Alinhamento na Tela")]
    [Tooltip("(1, 0) = Canto Inferior Direito | (0, 0) = Canto Inferior Esquerdo | (0.5, 0) = Centro Inferior")]
    public Vector2 ancoraEPivo = new Vector2(1f, 0f);
    [Tooltip("Ajuste fino em pixels (X, Y) para encostar a manga na borda da tela sem deixar fresta na corrida.")]
    public Vector2 offsetPosicao = Vector2.zero;
    [Tooltip("Multiplicador de tamanho para esta animação.")]
    public float escala = 1f;
}

public class MaosUIManager : MonoBehaviour
{
    public static MaosUIManager Instancia { get; private set; }

    public event Action<bool> AoAlterarVisibilidadeArmas;

    [Header("Referências de UI (Duas Mãos)")]
    [FormerlySerializedAs("imagemMaos")]
    [Tooltip("Image da mão direita (Escopeta: Idle e Tiro). Permanece visível durante o Melee.")]
    [SerializeField] private Image imagemMaoDireita;
    [Tooltip("Image da mão esquerda (Bastão / Grab). Aparece apenas durante o ataque Melee ou Grab.")]
    [SerializeField] private Image imagemMaoEsquerda;
    [Tooltip("RectTransform pai usado para o balanço de caminhada e respiração.")]
    [SerializeField] private RectTransform containerBalanco;
    [Tooltip("Estica o container para ocupar a tela inteira, permitindo alinhar animações na esquerda (0,0) e na direita (1,0).")]
    [SerializeField] private bool esticarContainerTelaCheia = true;
    [Tooltip("Ajusta automaticamente o tamanho do Image para a resolução original de cada frame.")]
    [SerializeField] private bool usarTamanhoNativoPorFrame = true;

    [Header("Máscara da Intro (Turno da Noite)")]
    [Tooltip("Arraste aqui o sprite 'Máscara de Urso Sombria nas Mãos'.")]
    [SerializeField] private Sprite spriteMascaraIntro;
    [Tooltip("Opcional: se deixado vazio, será criado automaticamente dentro de Maos_Container.")]
    [SerializeField] private Image imagemMascaraIntro;
    [Tooltip("Ajuste de escala base do sprite da máscara antes de vestir.")]
    [SerializeField] private float escalaBaseMascara = 1f;

    [Header("Configuração Idle - Mão Direita")]
    [SerializeField] private Sprite frameIdle;
    [SerializeField] private Vector2 ancoraEPivoIdle = new Vector2(1f, 0f);
    [SerializeField] private Vector2 offsetPosicaoIdle = new Vector2(30f, -35f);
    [SerializeField] private float escalaIdle = 1f;

    [Header("Slots das Animações de Ação")]
    [SerializeField] private AnimacaoFramesUI animacaoTiro = new AnimacaoFramesUI
    {
        fps = 20f,
        ancoraEPivo = new Vector2(1f, 0f),
        offsetPosicao = new Vector2(30f, -35f),
        escala = 1f
    };

    [SerializeField] private AnimacaoFramesUI animacaoGrab = new AnimacaoFramesUI
    {
        fps = 16f,
        ancoraEPivo = new Vector2(0f, 0f),
        offsetPosicao = new Vector2(-35f, -25f),
        escala = 1f
    };

    [SerializeField] private AnimacaoFramesUI animacaoMelee = new AnimacaoFramesUI
    {
        fps = 24f,
        ancoraEPivo = new Vector2(0f, 0f),
        offsetPosicao = new Vector2(-35f, -25f),
        escala = 1f
    };

    [Header("PrimeTween - Respiração (Idle Parado)")]
    [SerializeField] private float amplitudeRespiracaoY = 5f;
    [SerializeField] private float duracaoRespiracao = 1.2f;

    [Header("PrimeTween - Caminhada (Andando)")]
    [SerializeField] private float amplitudePassoX = 16f;
    [SerializeField] private float amplitudePassoY = 14f;
    [SerializeField] private float inclinacaoPassoZ = 1.8f;
    [SerializeField] private float tempoPasso = 0.24f;

    [Header("PrimeTween - Recarga (Apenas Mão Direita)")]
    [Tooltip("Quantos pixels a escopeta desce para sair completamente da tela.")]
    [SerializeField] private float distanciaDescidaRecarga = 550f;
    [Tooltip("Inclinação leve da escopeta ao abaixar para recarregar.")]
    [SerializeField] private float inclinacaoRecargaZ = -10f;

    [Header("PrimeTween - Impactos de Ação")]
    [Tooltip("Empurrão de coice ao atirar (X, Y em pixels).")]
    [SerializeField] private Vector3 forcaCoiceTiro = new Vector3(36f, -40f, 0f);
    [SerializeField] private Vector3 forcaEscalaTiro = new Vector3(0.08f, 0.08f, 0f);
    [SerializeField] private float duracaoCoiceTiro = 0.22f;

    [Tooltip("Avanço rápido da mão ao tentar agarrar.")]
    [SerializeField] private Vector3 forcaAvancoGrab = new Vector3(24f, 20f, 0f);
    [SerializeField] private float duracaoAvancoGrab = 0.2f;

    [Tooltip("Impulso do golpe no ataque melee.")]
    [SerializeField] private Vector3 forcaGolpeMelee = new Vector3(35f, -15f, 0f);
    [SerializeField] private float duracaoGolpeMelee = 0.24f;

    // Estado independente da Mão Direita (Idle / Tiro / Recarga)
    private bool atirandoDireita = false;
    private int frameDireita = 0;
    private float cronometroDireita = 0f;

    // Estado independente da Mão Esquerda (Oculta / Melee / Grab)
    private EstadoMaosUI estadoEsquerda = EstadoMaosUI.Idle;
    private AnimacaoFramesUI animacaoAtivaEsquerda;
    private int frameEsquerda = 0;
    private float cronometroEsquerda = 0f;
    private bool segurandoUltimoFrameGrab = false;

    private bool estaAndando = false;
    private bool armasOcultasPorCutscene = false;
    private bool estaRecarregando = false;

    private RectTransform rectDireita;
    private RectTransform rectEsquerda;
    private RectTransform rectMascara;
    private Vector2 posBaseContainer;
    private Vector3 rotBaseContainer;

    private Vector3 posBaseDireita;
    private Vector3 escalaBaseDireita;
    private Vector3 rotBaseDireita;

    private Vector3 posBaseEsquerda;
    private Vector3 escalaBaseEsquerda;
    private Vector3 rotBaseEsquerda;

    private Tween tweenBalancoX;
    private Tween tweenBalancoY;
    private Tween tweenBalancoRot;

    private Tween tweenDireitaPos;
    private Tween tweenDireitaEscala;

    private Tween tweenEsquerdaPos;
    private Tween tweenEsquerdaRot;

    private Tween tweenRecargaSeq;
    private Tween tweenRecargaRot;

    public bool EstaRecarregando => estaRecarregando;
    public bool ArmasVisiveis => !armasOcultasPorCutscene;

    public EstadoMaosUI EstadoAtual
    {
        get
        {
            if (estadoEsquerda == EstadoMaosUI.Melee || estadoEsquerda == EstadoMaosUI.Grab)
                return estadoEsquerda;
            if (atirandoDireita)
                return EstadoMaosUI.Tiro;
            return EstadoMaosUI.Idle;
        }
    }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        if (containerBalanco == null)
        {
            containerBalanco = GetComponent<RectTransform>();
        }

        if (imagemMaoDireita == null)
        {
            imagemMaoDireita = GetComponentInChildren<Image>();
        }

        if (imagemMaoEsquerda == null && imagemMaoDireita != null)
        {
            Image clone = Instantiate(imagemMaoDireita, containerBalanco != null ? containerBalanco : transform);
            clone.name = "Imagem_Mao_Esquerda";
            imagemMaoEsquerda = clone;
        }

        GarantirImagemMascara();

        if (imagemMaoDireita != null)
        {
            rectDireita = imagemMaoDireita.rectTransform;
            rotBaseDireita = rectDireita.localEulerAngles;
        }

        if (imagemMaoEsquerda != null)
        {
            rectEsquerda = imagemMaoEsquerda.rectTransform;
            rotBaseEsquerda = rectEsquerda.localEulerAngles;
        }

        if (containerBalanco != null)
        {
            if (esticarContainerTelaCheia)
            {
                containerBalanco.anchorMin = Vector2.zero;
                containerBalanco.anchorMax = Vector2.one;
                containerBalanco.pivot = new Vector2(0.5f, 0.5f);
                containerBalanco.offsetMin = Vector2.zero;
                containerBalanco.offsetMax = Vector2.zero;
            }

            posBaseContainer = containerBalanco.anchoredPosition;
            rotBaseContainer = containerBalanco.localEulerAngles;
        }
    }

    private void Start()
    {
        if (!armasOcultasPorCutscene)
        {
            VoltarParaIdle();
        }
    }

    private void Update()
    {
        AtualizarAnimacaoMaoDireita();
        AtualizarAnimacaoMaoEsquerda();
    }

    // =========================================================
    // RECARGA (APENAS MÃO DIREITA DESCE E VOLTA)
    // =========================================================

    public void IniciarRecarga(
        float atrasoAntesDeDescer,
        float duracaoDescer,
        float tempoForaDeTela,
        float duracaoSubir,
        Action aoConcluirRecarga = null)
    {
        if (estaRecarregando) return;

        estaRecarregando = true;
        PararTweensRecarga();

        if (rectDireita == null)
        {
            tweenRecargaSeq = Tween.Delay(
                Mathf.Max(0.05f, atrasoAntesDeDescer + duracaoDescer + tempoForaDeTela + duracaoSubir),
                () => FinalizarRecarga(aoConcluirRecarga)
            );
            return;
        }

        tweenRecargaSeq = Tween.Delay(Mathf.Max(0f, atrasoAntesDeDescer), () =>
        {
            VoltarMaoDireitaParaIdle();

            float tempoDescer = Mathf.Max(0.05f, duracaoDescer);
            float tempoEspera = Mathf.Max(0f, tempoForaDeTela);
            float tempoSubir = Mathf.Max(0.05f, duracaoSubir);

            Vector3 posAbaixada = posBaseDireita + new Vector3(0f, -Mathf.Abs(distanciaDescidaRecarga), 0f);
            Vector3 rotAbaixada = rotBaseDireita + new Vector3(0f, 0f, inclinacaoRecargaZ);

            tweenRecargaRot = Tween.LocalRotation(
                rectDireita,
                rotAbaixada,
                tempoDescer,
                Ease.InQuad
            );

            tweenRecargaSeq = Tween.LocalPosition(
                rectDireita,
                posAbaixada,
                tempoDescer,
                Ease.InBack
            ).OnComplete(() =>
            {
                tweenRecargaSeq = Tween.Delay(tempoEspera, () =>
                {
                    tweenRecargaRot = Tween.LocalRotation(
                        rectDireita,
                        rotBaseDireita,
                        tempoSubir,
                        Ease.OutQuad
                    );

                    tweenRecargaSeq = Tween.LocalPosition(
                        rectDireita,
                        posBaseDireita,
                        tempoSubir,
                        Ease.OutBack
                    ).OnComplete(() => FinalizarRecarga(aoConcluirRecarga));
                });
            });
        });
    }

    private void FinalizarRecarga(Action aoConcluirRecarga)
    {
        estaRecarregando = false;

        if (rectDireita != null)
        {
            rectDireita.localPosition = posBaseDireita;
            rectDireita.localEulerAngles = rotBaseDireita;
        }

        aoConcluirRecarga?.Invoke();
    }

    private void PararTweensRecarga()
    {
        if (tweenRecargaSeq.isAlive) tweenRecargaSeq.Stop();
        if (tweenRecargaRot.isAlive) tweenRecargaRot.Stop();
    }

    // =========================================================
    // CONTROLE DA MÁSCARA DA INTRO (TURNO DA NOITE)
    // =========================================================

    private void GarantirImagemMascara()
    {
        if (imagemMascaraIntro == null)
        {
            Transform pai = containerBalanco != null ? containerBalanco : transform;
            GameObject objMascara = new GameObject("Imagem_Mascara_Intro", typeof(RectTransform), typeof(Image));
            objMascara.transform.SetParent(pai, false);
            imagemMascaraIntro = objMascara.GetComponent<Image>();
        }

        imagemMascaraIntro.raycastTarget = false;
        imagemMascaraIntro.preserveAspect = true;
        rectMascara = imagemMascaraIntro.rectTransform;

        rectMascara.anchorMin = new Vector2(0.5f, 0f);
        rectMascara.anchorMax = new Vector2(0.5f, 0f);
        rectMascara.pivot = new Vector2(0.5f, 0f);

        imagemMascaraIntro.enabled = false;
    }

    public void PrepararMascaraIntro(float posYInicial)
    {
        DefinirArmasVisiveis(false);
        GarantirImagemMascara();

        if (spriteMascaraIntro == null)
        {
            Debug.LogWarning("[MaosUIManager] 'Sprite Mascara Intro' não foi atribuído no Inspector!");
            return;
        }

        imagemMascaraIntro.sprite = spriteMascaraIntro;
        imagemMascaraIntro.SetNativeSize();
        imagemMascaraIntro.enabled = true;

        rectMascara.anchoredPosition = new Vector2(0f, posYInicial);
        rectMascara.localScale = Vector3.one * Mathf.Max(0.01f, escalaBaseMascara);
        rectMascara.localEulerAngles = Vector3.zero;
    }

    public Tween ErguerMascaraIntro(float posYAlvo, float duracao)
    {
        if (rectMascara == null) return default;
        return Tween.UIAnchoredPositionY(rectMascara, posYAlvo, duracao, Ease.OutCubic);
    }

    public Tween VestirMascaraIntro(float posYAlvo, float multiplicadorEscalaFinal, float duracao)
    {
        if (rectMascara == null) return default;

        Vector3 escalaAlvo = Vector3.one * (Mathf.Max(0.01f, escalaBaseMascara) * multiplicadorEscalaFinal);
        Tween.Scale(rectMascara, escalaAlvo, duracao, Ease.InBack);
        return Tween.UIAnchoredPositionY(rectMascara, posYAlvo, duracao, Ease.InBack);
    }

    public void OcultarMascaraIntro()
    {
        if (imagemMascaraIntro != null)
        {
            imagemMascaraIntro.enabled = false;
        }
    }

    public void DefinirArmasVisiveis(bool visivel)
    {
        armasOcultasPorCutscene = !visivel;

        if (!visivel)
        {
            PararTweensRecarga();
            estaRecarregando = false;
            atirandoDireita = false;
            ResetarTransformDireita();
            if (imagemMaoDireita != null) imagemMaoDireita.enabled = false;
            OcultarMaoEsquerda();
        }
        else
        {
            VoltarParaIdle();
        }

        AoAlterarVisibilidadeArmas?.Invoke(visivel);
    }

    // =========================================================

    private void AtualizarAnimacaoMaoDireita()
    {
        if (armasOcultasPorCutscene || !atirandoDireita || animacaoTiro == null || animacaoTiro.frames.Count == 0)
            return;

        cronometroDireita += Time.deltaTime;
        float intervalo = 1f / Mathf.Max(1f, animacaoTiro.fps);

        if (cronometroDireita >= intervalo)
        {
            cronometroDireita -= intervalo;
            frameDireita++;

            if (frameDireita < animacaoTiro.frames.Count)
            {
                AplicarSprite(imagemMaoDireita, animacaoTiro.frames[frameDireita]);
            }
            else
            {
                VoltarMaoDireitaParaIdle();
            }
        }
    }

    private void AtualizarAnimacaoMaoEsquerda()
    {
        if (armasOcultasPorCutscene || estadoEsquerda == EstadoMaosUI.Idle || animacaoAtivaEsquerda == null || animacaoAtivaEsquerda.frames.Count == 0)
            return;

        if (estadoEsquerda == EstadoMaosUI.Grab && segurandoUltimoFrameGrab && frameEsquerda >= animacaoAtivaEsquerda.frames.Count - 1)
            return;

        cronometroEsquerda += Time.deltaTime;
        float intervalo = 1f / Mathf.Max(1f, animacaoAtivaEsquerda.fps);

        if (cronometroEsquerda >= intervalo)
        {
            cronometroEsquerda -= intervalo;
            frameEsquerda++;

            if (frameEsquerda < animacaoAtivaEsquerda.frames.Count)
            {
                AplicarSprite(imagemMaoEsquerda, animacaoAtivaEsquerda.frames[frameEsquerda]);
            }
            else if (estadoEsquerda == EstadoMaosUI.Grab && segurandoUltimoFrameGrab)
            {
                frameEsquerda = animacaoAtivaEsquerda.frames.Count - 1;
                AplicarSprite(imagemMaoEsquerda, animacaoAtivaEsquerda.frames[frameEsquerda]);
            }
            else
            {
                OcultarMaoEsquerda();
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
        if (armasOcultasPorCutscene || estaRecarregando) return;

        if (animacaoTiro == null || animacaoTiro.frames == null || animacaoTiro.frames.Count == 0 || animacaoTiro.frames[0] == null)
        {
            Debug.LogWarning("[MaosUIManager] 'Animacao Tiro' está sem frames atribuídos no Inspector!");
            VoltarMaoDireitaParaIdle();
            return;
        }

        atirandoDireita = true;
        frameDireita = 0;
        cronometroDireita = 0f;

        if (imagemMaoDireita != null) imagemMaoDireita.enabled = true;
        AplicarAlinhamentoDireita(animacaoTiro.ancoraEPivo, animacaoTiro.offsetPosicao, animacaoTiro.escala);
        AplicarSprite(imagemMaoDireita, animacaoTiro.frames[0]);

        if (rectDireita != null)
        {
            ResetarTransformDireita();
            tweenDireitaPos = Tween.PunchLocalPosition(rectDireita, forcaCoiceTiro, duracaoCoiceTiro, frequency: 12);
            tweenDireitaEscala = Tween.PunchScale(rectDireita, forcaEscalaTiro, duracaoCoiceTiro * 0.9f, frequency: 12);
        }
    }

    public void TocarGrab(bool segurarNoFinal = false)
    {
        if (armasOcultasPorCutscene) return;

        segurandoUltimoFrameGrab = segurarNoFinal;
        IniciarAnimacaoMaoEsquerda(EstadoMaosUI.Grab, animacaoGrab, "Animacao Grab");

        if (rectEsquerda != null)
        {
            ResetarTransformEsquerda();
            tweenEsquerdaPos = Tween.PunchLocalPosition(rectEsquerda, forcaAvancoGrab, duracaoAvancoGrab, frequency: 10);
        }
    }

    public void FinalizarGrab()
    {
        segurandoUltimoFrameGrab = false;
        if (estadoEsquerda == EstadoMaosUI.Grab)
        {
            OcultarMaoEsquerda();
        }
    }

    public void TocarMelee()
    {
        if (armasOcultasPorCutscene) return;

        segurandoUltimoFrameGrab = false;
        IniciarAnimacaoMaoEsquerda(EstadoMaosUI.Melee, animacaoMelee, "Animacao Melee");

        if (rectEsquerda != null)
        {
            ResetarTransformEsquerda();
            tweenEsquerdaPos = Tween.PunchLocalPosition(rectEsquerda, forcaGolpeMelee, duracaoGolpeMelee, frequency: 10);
            tweenEsquerdaRot = Tween.PunchLocalRotation(rectEsquerda, new Vector3(0f, 0f, -10f), duracaoGolpeMelee, frequency: 10);
        }
    }

    public void VoltarParaIdle()
    {
        VoltarMaoDireitaParaIdle();
        OcultarMaoEsquerda();
        AtualizarTweenLocomocao();
    }

    private void VoltarMaoDireitaParaIdle()
    {
        atirandoDireita = false;
        frameDireita = 0;
        cronometroDireita = 0f;

        if (imagemMaoDireita != null) imagemMaoDireita.enabled = !armasOcultasPorCutscene;
        AplicarAlinhamentoDireita(ancoraEPivoIdle, offsetPosicaoIdle, escalaIdle);
        AplicarSprite(imagemMaoDireita, frameIdle);
        ResetarTransformDireita();
    }

    private void OcultarMaoEsquerda()
    {
        estadoEsquerda = EstadoMaosUI.Idle;
        animacaoAtivaEsquerda = null;
        frameEsquerda = 0;
        cronometroEsquerda = 0f;
        segurandoUltimoFrameGrab = false;

        ResetarTransformEsquerda();
        if (imagemMaoEsquerda != null)
        {
            imagemMaoEsquerda.enabled = false;
        }
    }

    private void IniciarAnimacaoMaoEsquerda(EstadoMaosUI novoEstado, AnimacaoFramesUI dadosAnimacao, string nomeAnimacao)
    {
        if (dadosAnimacao == null || dadosAnimacao.frames == null || dadosAnimacao.frames.Count == 0 || dadosAnimacao.frames[0] == null)
        {
            Debug.LogWarning($"[MaosUIManager] '{nomeAnimacao}' está sem frames atribuídos no Inspector!");
            OcultarMaoEsquerda();
            return;
        }

        estadoEsquerda = novoEstado;
        animacaoAtivaEsquerda = dadosAnimacao;
        frameEsquerda = 0;
        cronometroEsquerda = 0f;

        if (imagemMaoEsquerda != null) imagemMaoEsquerda.enabled = !armasOcultasPorCutscene;
        AplicarAlinhamentoEsquerda(dadosAnimacao.ancoraEPivo, dadosAnimacao.offsetPosicao, dadosAnimacao.escala);
        AplicarSprite(imagemMaoEsquerda, dadosAnimacao.frames[0]);
    }

    private void AplicarAlinhamentoDireita(Vector2 ancoraEPivo, Vector2 offset, float escala)
    {
        if (rectDireita == null) return;

        PararTweensDireita();

        rectDireita.anchorMin = ancoraEPivo;
        rectDireita.anchorMax = ancoraEPivo;
        rectDireita.pivot = ancoraEPivo;
        rectDireita.anchoredPosition = offset;
        rectDireita.localScale = Vector3.one * Mathf.Max(0.01f, escala);
        rectDireita.localEulerAngles = rotBaseDireita;

        posBaseDireita = rectDireita.localPosition;
        escalaBaseDireita = rectDireita.localScale;
    }

    private void AplicarAlinhamentoEsquerda(Vector2 ancoraEPivo, Vector2 offset, float escala)
    {
        if (rectEsquerda == null) return;

        PararTweensEsquerda();

        rectEsquerda.anchorMin = ancoraEPivo;
        rectEsquerda.anchorMax = ancoraEPivo;
        rectEsquerda.pivot = ancoraEPivo;
        rectEsquerda.anchoredPosition = offset;
        rectEsquerda.localScale = Vector3.one * Mathf.Max(0.01f, escala);
        rectEsquerda.localEulerAngles = rotBaseEsquerda;

        posBaseEsquerda = rectEsquerda.localPosition;
        escalaBaseEsquerda = rectEsquerda.localScale;
    }

    private void AplicarSprite(Image destino, Sprite sprite)
    {
        if (destino == null || sprite == null) return;

        destino.sprite = sprite;

        if (usarTamanhoNativoPorFrame)
        {
            destino.SetNativeSize();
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

    private void ResetarTransformDireita()
    {
        PararTweensDireita();

        if (rectDireita != null)
        {
            rectDireita.localPosition = posBaseDireita;
            rectDireita.localScale = escalaBaseDireita;
            rectDireita.localEulerAngles = rotBaseDireita;
        }
    }

    private void ResetarTransformEsquerda()
    {
        PararTweensEsquerda();

        if (rectEsquerda != null)
        {
            rectEsquerda.localPosition = posBaseEsquerda;
            rectEsquerda.localScale = escalaBaseEsquerda;
            rectEsquerda.localEulerAngles = rotBaseEsquerda;
        }
    }

    private void PararTweensDireita()
    {
        if (tweenDireitaPos.isAlive) tweenDireitaPos.Stop();
        if (tweenDireitaEscala.isAlive) tweenDireitaEscala.Stop();
    }

    private void PararTweensEsquerda()
    {
        if (tweenEsquerdaPos.isAlive) tweenEsquerdaPos.Stop();
        if (tweenEsquerdaRot.isAlive) tweenEsquerdaRot.Stop();
    }

    private void PararTweensLocomocao()
    {
        if (tweenBalancoX.isAlive) tweenBalancoX.Stop();
        if (tweenBalancoY.isAlive) tweenBalancoY.Stop();
        if (tweenBalancoRot.isAlive) tweenBalancoRot.Stop();
    }

    private void OnDisable()
    {
        PararTweensRecarga();
        estaRecarregando = false;
        PararTweensLocomocao();
        ResetarTransformDireita();
        ResetarTransformEsquerda();
    }
}