using System;
using UnityEngine;
using TMPro;
using PrimeTween;

public class DialogueView : MonoBehaviour
{
    public static DialogueView Instancia;

    [SerializeField] private DialogueRunner runner;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI authorText;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("Configurações Gerais")]
    public bool manterAbertoAoFinal = true;
    public bool italicoNaNarracao = true;
    [SerializeField] private Color corAutorBarista = new Color32(255, 217, 102, 255);
    [SerializeField] private Color corAutorLaUrsa = new Color32(255, 68, 68, 255);
    [SerializeField] private Color corTextoLaUrsa = new Color32(135, 14, 14, 255);
    [SerializeField] private Color corAutorPadrao = Color.white;

    [Header("Animações PrimeTween")]
    [Tooltip("Velocidade da máquina de escrever em caracteres por segundo.")]
    [SerializeField] private float caracteresPorSegundo = 45f;
    [SerializeField] private float duracaoAbrirPainel = 0.28f;
    [SerializeField] private float duracaoFecharPainel = 0.2f;
    [SerializeField] private float forcaPulsoFala = 0.025f;

    [Header("Tremor da Fala (Lá Ursa)")]
    [Tooltip("Intensidade inicial do tremor em pixels quando a fala entra.")]
    [SerializeField] private Vector3 forcaTremorTextoLaUrsa = new Vector3(4f, 4f, 0f);
    [Tooltip("Tempo em segundos até o tremor ir acalmando e parar completamente.")]
    [SerializeField] private float duracaoTremorLaUrsa = 0.75f;
    [SerializeField] private float frequenciaTremorLaUrsa = 28f;

    private NPCVisualController npcVisualAtual;
    private CanvasGroup canvasGroupPainel;
    private Vector3 escalaOriginalPainel = Vector3.one;
    private Vector3 escalaOriginalAutor = Vector3.one;
    private Vector3 posicaoOriginalTexto = Vector3.zero;
    private Color corTextoPadrao = Color.black;

    private Tween tweenPainelEscala;
    private Tween tweenPainelAlpha;
    private Tween tweenDigitacao;
    private Tween tweenAutor;
    private Tween tweenTremorTexto;

    private string textoSalvo = "";
    private string autorSalvo = "";
    private Color corTextoSalva = Color.black;
    private bool autorAtivoSalvo = true;
    private string ultimoAutorExibido = "";
    private bool aInspecionar = false;

    public bool EstaDigitando => tweenDigitacao.isAlive;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Debug.LogWarning($"[DialogueView] Existe mais de um DialogueView na cena! ({Instancia.gameObject.name} e {gameObject.name})");
        }

        Instancia = this;

        if (runner == null)
        {
            runner = FindFirstObjectByType<DialogueRunner>();
        }

        if (authorText != null)
        {
            escalaOriginalAutor = authorText.transform.localScale;
        }

        if (dialogueText != null)
        {
            corTextoPadrao = dialogueText.color;
            posicaoOriginalTexto = dialogueText.rectTransform.localPosition;
        }

        if (dialoguePanel != null)
        {
            escalaOriginalPainel = dialoguePanel.transform.localScale;
            canvasGroupPainel = dialoguePanel.GetComponent<CanvasGroup>();
            if (canvasGroupPainel == null)
            {
                canvasGroupPainel = dialoguePanel.AddComponent<CanvasGroup>();
            }
        }
    }

    public void DefinirPersonagemAtual(NPCVisualController novoNPC)
    {
        npcVisualAtual = novoNPC;
    }

    private void OnEnable()
    {
        if (runner != null)
        {
            runner.OnDialogueStarted += ShowPanel;
            runner.OnLineStarted += DisplayLine;
            runner.OnDialogueEnded += HidePanel;
        }
    }

    private void OnDisable()
    {
        if (runner != null)
        {
            runner.OnDialogueStarted -= ShowPanel;
            runner.OnLineStarted -= DisplayLine;
            runner.OnDialogueEnded -= HidePanel;
        }

        PararTodosTweens();
    }

    private void ShowPanel()
    {
        if (dialoguePanel == null) return;

        PararTweensPainel();

        if (dialoguePanel.activeSelf && canvasGroupPainel.alpha >= 0.95f)
        {
            dialoguePanel.transform.localScale = escalaOriginalPainel;
            canvasGroupPainel.alpha = 1f;
            return;
        }

        dialoguePanel.SetActive(true);
        dialoguePanel.transform.localScale = escalaOriginalPainel * 0.92f;
        canvasGroupPainel.alpha = 0f;

        tweenPainelEscala = Tween.Scale(
            dialoguePanel.transform,
            escalaOriginalPainel,
            duracaoAbrirPainel,
            Ease.OutBack
        );

        tweenPainelAlpha = Tween.Alpha(
            canvasGroupPainel,
            1f,
            duracaoAbrirPainel * 0.8f,
            Ease.OutQuad
        );
    }

    private void HidePanel()
    {
        if (!manterAbertoAoFinal)
        {
            AnimarFechamentoPainel();
        }
    }

    public void ForcarFechamento()
    {
        AnimarFechamentoPainel();
    }

    private void AnimarFechamentoPainel()
    {
        if (dialoguePanel == null || !dialoguePanel.activeSelf) return;

        PararTweensPainel();
        if (tweenDigitacao.isAlive) tweenDigitacao.Stop();
        PararTremorTexto();

        tweenPainelEscala = Tween.Scale(
            dialoguePanel.transform,
            escalaOriginalPainel * 0.94f,
            duracaoFecharPainel,
            Ease.InQuad
        );

        tweenPainelAlpha = Tween.Alpha(
            canvasGroupPainel,
            0f,
            duracaoFecharPainel,
            Ease.InQuad
        ).OnComplete(() =>
        {
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
                dialoguePanel.transform.localScale = escalaOriginalPainel;
            }
        });
    }

    private void DisplayLine(DialogueLine line)
    {
        if (npcVisualAtual == null || !npcVisualAtual.gameObject.activeInHierarchy)
        {
            npcVisualAtual = FindFirstObjectByType<NPCVisualController>();
        }

        bool mostrarAutor = !line.ehNarracao && !string.IsNullOrWhiteSpace(line.author);
        bool ehLaUrsa = EhLinhaLaUrsa(line);

        if (authorText != null)
        {
            authorText.gameObject.SetActive(mostrarAutor);

            if (mostrarAutor)
            {
                authorText.text = line.author;
                authorText.color = ObterCorDoAutor(line, ehLaUrsa);

                if (line.author != ultimoAutorExibido)
                {
                    if (tweenAutor.isAlive) tweenAutor.Stop();
                    authorText.transform.localScale = escalaOriginalAutor;

                    Vector3 forcaProporcional = new Vector3(
                        escalaOriginalAutor.x * 0.1f,
                        escalaOriginalAutor.y * 0.1f,
                        0f
                    );
                    tweenAutor = Tween.PunchScale(authorText.transform, forcaProporcional, 0.22f);
                }

                ultimoAutorExibido = line.author;
            }
            else
            {
                ultimoAutorExibido = "";
            }
        }

        if (dialogueText != null)
        {
            PararTremorTexto();

            bool aplicarEstiloLaUrsa = ehLaUrsa && !line.ehOBarista;
            dialogueText.color = aplicarEstiloLaUrsa ? corTextoLaUrsa : corTextoPadrao;
            dialogueText.text = line.text;
            dialogueText.fontStyle = (line.ehNarracao && italicoNaNarracao) ? FontStyles.Italic : FontStyles.Normal;

            IniciarEfeitoDigitacao();

            if (aplicarEstiloLaUrsa && forcaTremorTextoLaUrsa.sqrMagnitude > 0f && duracaoTremorLaUrsa > 0f)
            {
                tweenTremorTexto = Tween.ShakeLocalPosition(
                    dialogueText.rectTransform,
                    forcaTremorTextoLaUrsa,
                    duracaoTremorLaUrsa,
                    frequency: frequenciaTremorLaUrsa,
                    enableFalloff: true
                ).OnComplete(() =>
                {
                    if (dialogueText != null)
                    {
                        dialogueText.rectTransform.localPosition = posicaoOriginalTexto;
                    }
                });
            }
        }

        if (dialoguePanel != null && dialoguePanel.activeSelf && !tweenPainelEscala.isAlive)
        {
            dialoguePanel.transform.localScale = escalaOriginalPainel;
            Tween.PunchScale(dialoguePanel.transform, new Vector3(forcaPulsoFala, forcaPulsoFala, 0f), 0.18f);
        }

        if (npcVisualAtual != null)
        {
            npcVisualAtual.MudarEstado(line.estadoDoNPC);
            npcVisualAtual.DefinirPausaFala(line.ehOBarista || line.ehNarracao);
        }
    }

    private bool EhLinhaLaUrsa(DialogueLine line)
    {
        if (!string.IsNullOrWhiteSpace(line.author))
        {
            string nomeNormalizado = line.author.Trim().ToLowerInvariant().Replace("á", "a");
            if (nomeNormalizado.Contains("la ursa"))
            {
                return true;
            }
        }

        if (line.tags != null)
        {
            for (int i = 0; i < line.tags.Length; i++)
            {
                if (string.Equals(line.tags[i], "vermelho", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private Color ObterCorDoAutor(DialogueLine line, bool ehLaUrsa)
    {
        if (line.ehOBarista)
        {
            return corAutorBarista;
        }

        if (ehLaUrsa)
        {
            return corAutorLaUrsa;
        }

        return corAutorPadrao;
    }

    private void IniciarEfeitoDigitacao()
    {
        if (tweenDigitacao.isAlive) tweenDigitacao.Stop();

        dialogueText.ForceMeshUpdate();
        int totalCaracteres = dialogueText.textInfo.characterCount;

        if (totalCaracteres <= 0 || caracteresPorSegundo <= 0f)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
            return;
        }

        dialogueText.maxVisibleCharacters = 0;
        float duracao = totalCaracteres / caracteresPorSegundo;

        tweenDigitacao = Tween.Custom(
            0f,
            totalCaracteres,
            duracao,
            valor =>
            {
                if (dialogueText != null)
                {
                    dialogueText.maxVisibleCharacters = Mathf.RoundToInt(valor);
                }
            },
            Ease.Linear
        ).OnComplete(() =>
        {
            if (dialogueText != null)
            {
                dialogueText.maxVisibleCharacters = int.MaxValue;
            }
        });
    }

    public bool TentarCompletarDigitacao()
    {
        if (PauseManager.EstaPausado || Time.timeScale <= 0f) return false;
        if (!tweenDigitacao.isAlive) return false;

        tweenDigitacao.Stop();
        if (dialogueText != null)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }
        return true;
    }

    public void MostrarInspecao(string titulo, string descricao)
    {
        if (tweenDigitacao.isAlive) tweenDigitacao.Stop();
        PararTremorTexto();

        if (!aInspecionar)
        {
            if (authorText != null)
            {
                autorSalvo = authorText.text;
                autorAtivoSalvo = authorText.gameObject.activeSelf;
            }
            textoSalvo = dialogueText.text;
            corTextoSalva = dialogueText.color;
            aInspecionar = true;
        }

        if (authorText != null)
        {
            if (tweenAutor.isAlive) tweenAutor.Stop();
            authorText.transform.localScale = escalaOriginalAutor;
            authorText.gameObject.SetActive(true);
            authorText.text = titulo;
        }

        dialogueText.color = corTextoPadrao;
        dialogueText.maxVisibleCharacters = int.MaxValue;
        dialogueText.text = descricao;
    }

    public void OcultarInspecao()
    {
        if (aInspecionar)
        {
            if (authorText != null)
            {
                authorText.gameObject.SetActive(autorAtivoSalvo);
                authorText.text = autorSalvo;
            }

            dialogueText.color = corTextoSalva;
            dialogueText.maxVisibleCharacters = int.MaxValue;
            dialogueText.text = textoSalvo;
            aInspecionar = false;
        }
    }

    private void PararTremorTexto()
    {
        if (tweenTremorTexto.isAlive) tweenTremorTexto.Stop();
        if (dialogueText != null)
        {
            dialogueText.rectTransform.localPosition = posicaoOriginalTexto;
        }
    }

    private void PararTweensPainel()
    {
        if (tweenPainelEscala.isAlive) tweenPainelEscala.Stop();
        if (tweenPainelAlpha.isAlive) tweenPainelAlpha.Stop();
    }

    private void PararTodosTweens()
    {
        PararTweensPainel();
        if (tweenDigitacao.isAlive) tweenDigitacao.Stop();
        if (tweenAutor.isAlive) tweenAutor.Stop();
        PararTremorTexto();
    }
}