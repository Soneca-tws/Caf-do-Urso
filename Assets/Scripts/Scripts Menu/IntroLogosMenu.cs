using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using PrimeTween;

public class IntroLogosMenu : MonoBehaviour
{
    [Header("Painéis e Logos (CanvasGroup)")]
    [Tooltip("Painel preto em tela cheia que cobre todo o menu no início e na saída.")]
    [SerializeField] private CanvasGroup painelFundoPreto;
    [Tooltip("Primeira logo a aparecer (ex: Estúdio / Desenvolvedor).")]
    [SerializeField] private CanvasGroup logo1;
    [Tooltip("Segunda logo a aparecer (ex: Engine / Jam / Parceiro).")]
    [SerializeField] private CanvasGroup logo2;

    [Header("Transição ao Clicar em Jogar")]
    [Tooltip("Nome exato da cena carregada ao clicar em Jogar (ex: CafeDoUrso_Dia).")]
    [SerializeField] private string cenaAoJogar = "CafeDoUrso_Dia";
    [Tooltip("Duração do fade para preto antes de carregar a cena.")]
    [SerializeField] private float duracaoFadeJogar = 0.8f;

    [Header("Modo de Exibição")]
    [Tooltip("Desmarcado: mostra a Logo 1 e depois a Logo 2. Marcado: mostra as duas ao mesmo tempo.")]
    [SerializeField] private bool exibirLogosJuntas = false;
    [Tooltip("Se marcado, a intro só toca na primeira vez que o jogo abre (não repete ao voltar da partida para o Menu).")]
    [SerializeField] private bool apenasAoAbrirJogo = true;
    [Tooltip("Permite pular as logos clicando com o mouse ou apertando qualquer tecla.")]
    [SerializeField] private bool permitirPular = true;

    [Header("Tempos (em segundos)")]
    [SerializeField] private float atrasoInicialPreto = 0.4f;
    [SerializeField] private float duracaoFadeLogo = 0.6f;
    [SerializeField] private float tempoExibicaoLogo = 1.4f;
    [SerializeField] private float intervaloEntreLogos = 0.25f;
    [SerializeField] private float duracaoFadeSaidaPreto = 0.8f;

    [Header("Animação de Zoom (Escala)")]
    [Tooltip("Aplica um crescimento suave na logo enquanto ela aparece e fica na tela.")]
    [SerializeField] private bool ativarZoomLogo = true;
    [Tooltip("Escala inicial da logo antes de crescer (ex: 0.92 = 92% do tamanho).")]
    [Range(0.5f, 1.2f)] [SerializeField] private float escalaInicialLogo = 0.92f;
    [Tooltip("Escala final atingida pela logo (ex: 1.02 = 102% do tamanho).")]
    [Range(0.5f, 1.5f)] [SerializeField] private float escalaFinalLogo = 1.02f;

    [Header("Áudio (Opcional)")]
    [SerializeField] private AudioClip somLogo1;
    [SerializeField] private AudioClip somLogo2;

    private static bool introJaExibida = false;

    private Tween tweenPrincipal;
    private Tween tweenSecundario;
    private Tween tweenEscala1;
    private Tween tweenEscala2;
    private bool sequenciaAtiva = false;
    private bool saindoParaMenu = false;
    private bool carregandoCena = false;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (painelFundoPreto == null) return;

        if (apenasAoAbrirJogo && introJaExibida)
        {
            painelFundoPreto.alpha = 0f;
            painelFundoPreto.blocksRaycasts = false;
            painelFundoPreto.gameObject.SetActive(false);
            return;
        }

        painelFundoPreto.gameObject.SetActive(true);
        painelFundoPreto.alpha = 1f;
        painelFundoPreto.blocksRaycasts = true;
        painelFundoPreto.interactable = true;

        PrepararLogo(logo1);
        PrepararLogo(logo2);
    }

    private void Start()
    {
        if (painelFundoPreto == null || !painelFundoPreto.gameObject.activeSelf) return;

        introJaExibida = true;
        sequenciaAtiva = true;

        tweenPrincipal = Tween.Delay(Mathf.Max(0f, atrasoInicialPreto), IniciarFluxoLogos);
    }

    private void Update()
    {
        if (!permitirPular || !sequenciaAtiva || saindoParaMenu || carregandoCena) return;

        bool clicouMouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool apertouTecla = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;

        if (clicouMouse || apertouTecla)
        {
            FinalizarParaMenu();
        }
    }

    // ================= TRANSIÇÃO AO CLICAR EM JOGAR =================
    public void Jogar()
    {
        JogarComFade(cenaAoJogar);
    }

    public void JogarComFade(string nomeCena)
    {
        if (carregandoCena || string.IsNullOrWhiteSpace(nomeCena)) return;
        carregandoCena = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSomBotao();
        }

        if (tweenPrincipal.isAlive) tweenPrincipal.Stop();
        if (tweenSecundario.isAlive) tweenSecundario.Stop();
        if (tweenEscala1.isAlive) tweenEscala1.Stop();
        if (tweenEscala2.isAlive) tweenEscala2.Stop();

        if (logo1 != null) logo1.gameObject.SetActive(false);
        if (logo2 != null) logo2.gameObject.SetActive(false);

        if (painelFundoPreto == null)
        {
            SceneManager.LoadScene(nomeCena);
            return;
        }

        painelFundoPreto.gameObject.SetActive(true);
        painelFundoPreto.blocksRaycasts = true;
        painelFundoPreto.interactable = true;

        tweenPrincipal = Tween.Alpha(
            painelFundoPreto,
            1f,
            Mathf.Max(0.05f, duracaoFadeJogar),
            Ease.InQuad,
            useUnscaledTime: true
        ).OnComplete(() =>
        {
            SceneManager.LoadScene(nomeCena);
        });
    }

    // ================= INTRO DE LOGOS =================
    private void PrepararLogo(CanvasGroup cg)
    {
        if (cg == null) return;
        cg.gameObject.SetActive(true);
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.transform.localScale = ativarZoomLogo ? Vector3.one * escalaInicialLogo : Vector3.one;
    }

    private void IniciarFluxoLogos()
    {
        if (exibirLogosJuntas)
        {
            ExibirLogosSimultaneas();
        }
        else
        {
            ExibirLogo1();
        }
    }

    private void ExibirLogosSimultaneas()
    {
        if (logo1 == null && logo2 == null)
        {
            FinalizarParaMenu();
            return;
        }

        TocarSom(somLogo1);

        if (logo1 != null)
        {
            IniciarZoomLogo(logo1, ref tweenEscala1);
            tweenPrincipal = Tween.Alpha(logo1, 1f, duracaoFadeLogo, Ease.OutQuad);
        }

        if (logo2 != null)
        {
            IniciarZoomLogo(logo2, ref tweenEscala2);
            tweenSecundario = Tween.Alpha(logo2, 1f, duracaoFadeLogo, Ease.OutQuad);
        }

        tweenPrincipal = Tween.Delay(duracaoFadeLogo + tempoExibicaoLogo, () =>
        {
            if (logo1 != null)
            {
                tweenPrincipal = Tween.Alpha(logo1, 0f, duracaoFadeLogo, Ease.InQuad);
            }

            if (logo2 != null)
            {
                tweenSecundario = Tween.Alpha(logo2, 0f, duracaoFadeLogo, Ease.InQuad);
            }

            tweenPrincipal = Tween.Delay(duracaoFadeLogo, FinalizarParaMenu);
        });
    }

    private void ExibirLogo1()
    {
        if (logo1 == null)
        {
            ExibirLogo2();
            return;
        }

        TocarSom(somLogo1);
        IniciarZoomLogo(logo1, ref tweenEscala1);

        tweenPrincipal = Tween.Alpha(logo1, 1f, duracaoFadeLogo, Ease.OutQuad).OnComplete(() =>
        {
            tweenPrincipal = Tween.Delay(tempoExibicaoLogo, () =>
            {
                tweenPrincipal = Tween.Alpha(logo1, 0f, duracaoFadeLogo, Ease.InQuad).OnComplete(() =>
                {
                    tweenPrincipal = Tween.Delay(intervaloEntreLogos, ExibirLogo2);
                });
            });
        });
    }

    private void ExibirLogo2()
    {
        if (logo2 == null)
        {
            FinalizarParaMenu();
            return;
        }

        TocarSom(somLogo2);
        IniciarZoomLogo(logo2, ref tweenEscala2);

        tweenPrincipal = Tween.Alpha(logo2, 1f, duracaoFadeLogo, Ease.OutQuad).OnComplete(() =>
        {
            tweenPrincipal = Tween.Delay(tempoExibicaoLogo, () =>
            {
                tweenPrincipal = Tween.Alpha(logo2, 0f, duracaoFadeLogo, Ease.InQuad).OnComplete(FinalizarParaMenu);
            });
        });
    }

    private void IniciarZoomLogo(CanvasGroup cg, ref Tween tweenEscala)
    {
        if (!ativarZoomLogo || cg == null) return;

        if (tweenEscala.isAlive) tweenEscala.Stop();

        cg.transform.localScale = Vector3.one * escalaInicialLogo;
        float duracaoTotal = Mathf.Max(0.1f, duracaoFadeLogo + tempoExibicaoLogo);

        tweenEscala = Tween.Scale(
            cg.transform,
            Vector3.one * escalaFinalLogo,
            duracaoTotal,
            Ease.OutSine
        );
    }

    private void FinalizarParaMenu()
    {
        if (saindoParaMenu || carregandoCena) return;
        saindoParaMenu = true;

        if (tweenPrincipal.isAlive) tweenPrincipal.Stop();
        if (tweenSecundario.isAlive) tweenSecundario.Stop();
        if (tweenEscala1.isAlive) tweenEscala1.Stop();
        if (tweenEscala2.isAlive) tweenEscala2.Stop();

        if (logo1 != null) logo1.alpha = 0f;
        if (logo2 != null) logo2.alpha = 0f;

        if (painelFundoPreto == null)
        {
            sequenciaAtiva = false;
            return;
        }

        painelFundoPreto.blocksRaycasts = false;

        tweenPrincipal = Tween.Alpha(painelFundoPreto, 0f, duracaoFadeSaidaPreto, Ease.OutQuad).OnComplete(() =>
        {
            if (painelFundoPreto != null && !carregandoCena)
            {
                painelFundoPreto.gameObject.SetActive(false);
            }
            sequenciaAtiva = false;
        });
    }

    private void TocarSom(AudioClip clip)
    {
        if (clip == null) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSFX(clip, 0f, 1f);
        }
        else if (Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
        }
    }

    private void OnDestroy()
    {
        if (tweenPrincipal.isAlive) tweenPrincipal.Stop();
        if (tweenSecundario.isAlive) tweenSecundario.Stop();
        if (tweenEscala1.isAlive) tweenEscala1.Stop();
        if (tweenEscala2.isAlive) tweenEscala2.Stop();
    }
}