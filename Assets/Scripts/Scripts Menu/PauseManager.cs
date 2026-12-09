using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using PrimeTween;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }
    public static bool EstaPausado { get; private set; }

    [Header("Configuração de Cenas")]
    [Tooltip("Nome exato da cena de Menu (onde a pausa e o botão HUD não devem abrir).")]
    [SerializeField] private string nomeCenaMenu = "Menu";
    [Tooltip("Nome exato da cena de tiro (onde o cursor fica travado durante o jogo).")]
    [SerializeField] private string nomeCenaShooter = "CenaShooter";

    [Header("Painéis e Botão HUD")]
    [Tooltip("Botão 'Esc' visível no canto da tela durante a gameplay.")]
    [SerializeField] private GameObject botaoPausaHUD;
    [Tooltip("Objeto pai que contém o fundo escuro e todos os painéis da pausa.")]
    [SerializeField] private GameObject containerPausa;
    [Tooltip("Painel principal com os botões Continuar, Opções e Voltar ao Menu.")]
    [SerializeField] private GameObject painelPrincipal;
    [Tooltip("Painel secundário com os sliders de áudio.")]
    [SerializeField] private GameObject painelOpcoes;

    [Header("Sliders de Áudio (Mesmos do Menu)")]
    [SerializeField] private Slider sliderVolumeGeral;
    [SerializeField] private Slider sliderVolumeMusica;
    [SerializeField] private Slider sliderVolumeSFX;

    [Header("Opcional")]
    [Tooltip("Bloqueia abrir a pausa enquanto o FimDeTurno estiver rodando.")]
    [SerializeField] private bool bloquearDuranteFimDeTurno = true;
    [Tooltip("Se marcado, esconde o botão visual de Esc na fase de tiro (onde o cursor fica travado).")]
    [SerializeField] private bool ocultarBotaoHUDNoShooter = false;

    [Header("Animação dos Painéis")]
    [Tooltip("Duração da animação ao abrir a pausa (em segundos).")]
    [SerializeField] private float duracaoAbrir = 0.22f;
    [Tooltip("Duração da animação ao fechar a pausa (em segundos).")]
    [SerializeField] private float duracaoFechar = 0.16f;
    [Tooltip("Escala inicial do painel antes de expandir (ex: 0.9 = 90%).")]
    [Range(0.7f, 1f)] [SerializeField] private float escalaInicialPainel = 0.9f;

    [Header("Atenuação de Música na Pausa")]
    [Tooltip("Diminui suavemente o volume da música enquanto o jogo estiver pausado.")]
    [SerializeField] private bool atenuarMusicaNaPausa = true;
    [Tooltip("Proporção do volume original mantida na pausa (ex: 0.25 = 25% do volume atual).")]
    [Range(0f, 1f)] [SerializeField] private float multiplicadorMusicaPausa = 0.25f;
    [Tooltip("Tempo de transição do volume da música (em segundos).")]
    [SerializeField] private float duracaoFadeMusica = 0.25f;
    [Tooltip("Opcional: se vazio, encontra automaticamente a fonte de música no AudioManager.")]
    [SerializeField] private AudioSource fonteMusicaOpcional;

    private float timeScaleAnterior = 1f;
    private CursorLockMode cursorLockAnterior = CursorLockMode.None;
    private bool cursorVisivelAnterior = true;
    private bool fechandoPausa = false;

    private AudioSource fonteMusicaCache;
    private float volumeMusicaBase = 1f;
    private float fatorDuckingMusica = 1f;

    private CanvasGroup canvasGroupContainer;
    private Tween tweenAlphaContainer;
    private Tween tweenEscalaPainel;
    private Tween tweenVolumeMusica;

    private const string PREF_VOLUME_GERAL = "VolumeGeral";
    private const string PREF_VOLUME_MUSICA = "VolumeMusica";
    private const string PREF_VOLUME_SFX = "VolumeSFX";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        EstaPausado = false;
        fechandoPausa = false;

        if (containerPausa != null)
        {
            canvasGroupContainer = ObterOuCriarCanvasGroup(containerPausa);
            canvasGroupContainer.alpha = 0f;
            containerPausa.SetActive(false);
        }

        AtualizarVisibilidadeBotaoHUD(SceneManager.GetActiveScene().name);
        ConfigurarListenersSliders();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    private void Update()
    {
        if (fechandoPausa) return;
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (SceneManager.GetActiveScene().name == nomeCenaMenu) return;

        if (!EstaPausado)
        {
            PausarJogo();
        }
        else
        {
            if (painelOpcoes != null && painelOpcoes.activeSelf)
            {
                FecharOpcoes();
            }
            else
            {
                ContinuarJogo();
            }
        }
    }

    private bool FimDeTurnoEstaAtivo()
    {
        FimDeTurno fimDeTurno = FindAnyObjectByType<FimDeTurno>();
        if (fimDeTurno == null) return false;

        if (fimDeTurno.SequenciaEmAndamento) return true;

        CanvasGroup cg = fimDeTurno.GetComponentInChildren<CanvasGroup>();
        return cg != null && cg.gameObject.activeInHierarchy && cg.alpha > 0.01f;
    }

    public void NotificarInicioFimDeTurno()
    {
        if (bloquearDuranteFimDeTurno && botaoPausaHUD != null)
        {
            botaoPausaHUD.SetActive(false);
        }
    }

    // ================= CONTROLE DE PAUSA =================
    public void PausarJogo()
    {
        if (EstaPausado || fechandoPausa) return;
        if (SceneManager.GetActiveScene().name == nomeCenaMenu) return;
        if (bloquearDuranteFimDeTurno && FimDeTurnoEstaAtivo()) return;

        PararTweensPausa();

        EstaPausado = true;

        timeScaleAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        cursorLockAnterior = Cursor.lockState;
        cursorVisivelAnterior = Cursor.visible;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SincronizarSlidersComAudioManager();
        IniciarAtenuacaoMusica(true);

        if (botaoPausaHUD != null) botaoPausaHUD.SetActive(false);

        if (containerPausa != null)
        {
            containerPausa.SetActive(true);
            canvasGroupContainer = ObterOuCriarCanvasGroup(containerPausa);
            canvasGroupContainer.alpha = 0f;
            canvasGroupContainer.interactable = true;
            canvasGroupContainer.blocksRaycasts = true;

            tweenAlphaContainer = Tween.Alpha(
                canvasGroupContainer,
                1f,
                Mathf.Max(0.01f, duracaoAbrir),
                Ease.OutQuad,
                useUnscaledTime: true
            );
        }

        if (painelOpcoes != null)
        {
            painelOpcoes.transform.localScale = Vector3.one;
            painelOpcoes.SetActive(false);
        }

        if (painelPrincipal != null)
        {
            painelPrincipal.SetActive(true);
            AnimarEntradaPainel(painelPrincipal.transform, duracaoAbrir);
        }
    }

    public void ContinuarJogo()
    {
        if (!EstaPausado || fechandoPausa) return;

        TocarSomBotao();
        PararTweensPausa();
        IniciarAtenuacaoMusica(false);

        if (containerPausa == null)
        {
            FinalizarFechamentoPausa();
            return;
        }

        fechandoPausa = true;

        canvasGroupContainer = ObterOuCriarCanvasGroup(containerPausa);
        canvasGroupContainer.interactable = false;
        canvasGroupContainer.blocksRaycasts = false;

        float tempoFechar = Mathf.Max(0.01f, duracaoFechar);

        Transform painelAtivo = (painelOpcoes != null && painelOpcoes.activeSelf)
            ? painelOpcoes.transform
            : (painelPrincipal != null ? painelPrincipal.transform : null);

        if (painelAtivo != null)
        {
            tweenEscalaPainel = Tween.Scale(
                painelAtivo,
                Vector3.one * escalaInicialPainel,
                tempoFechar,
                Ease.InQuad,
                useUnscaledTime: true
            );
        }

        tweenAlphaContainer = Tween.Alpha(
            canvasGroupContainer,
            0f,
            tempoFechar,
            Ease.InQuad,
            useUnscaledTime: true
        ).OnComplete(FinalizarFechamentoPausa);
    }

    private void FinalizarFechamentoPausa()
    {
        fechandoPausa = false;
        EstaPausado = false;

        Time.timeScale = timeScaleAnterior;

        Cursor.lockState = cursorLockAnterior;
        Cursor.visible = cursorVisivelAnterior;

        if (painelOpcoes != null)
        {
            painelOpcoes.transform.localScale = Vector3.one;
            painelOpcoes.SetActive(false);
        }

        if (painelPrincipal != null)
        {
            painelPrincipal.transform.localScale = Vector3.one;
            painelPrincipal.SetActive(true);
        }

        if (containerPausa != null)
        {
            containerPausa.SetActive(false);
        }

        AtualizarVisibilidadeBotaoHUD(SceneManager.GetActiveScene().name);
    }

    // ================= NAVEGAÇÃO DE OPÇÕES =================
    public void AbrirOpcoes()
    {
        if (fechandoPausa) return;

        TocarSomBotao();
        SincronizarSlidersComAudioManager();

        if (painelPrincipal != null)
        {
            painelPrincipal.transform.localScale = Vector3.one;
            painelPrincipal.SetActive(false);
        }

        if (painelOpcoes != null)
        {
            painelOpcoes.SetActive(true);
            AnimarEntradaPainel(painelOpcoes.transform, duracaoAbrir * 0.85f);
        }
    }

    public void FecharOpcoes()
    {
        if (fechandoPausa) return;

        TocarSomBotao();

        if (painelOpcoes != null)
        {
            painelOpcoes.transform.localScale = Vector3.one;
            painelOpcoes.SetActive(false);
        }

        if (painelPrincipal != null)
        {
            painelPrincipal.SetActive(true);
            AnimarEntradaPainel(painelPrincipal.transform, duracaoAbrir * 0.85f);
        }
    }

    // ================= VOLTAR PARA O MENU =================
    public void VoltarParaMenu()
    {
        TocarSomBotao();
        PararTweensPausa();
        RestaurarMusicaImediatamente();

        fechandoPausa = false;
        EstaPausado = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (botaoPausaHUD != null) botaoPausaHUD.SetActive(false);

        if (containerPausa != null)
        {
            if (canvasGroupContainer != null) canvasGroupContainer.alpha = 0f;
            containerPausa.SetActive(false);
        }

        if (!string.IsNullOrWhiteSpace(nomeCenaMenu))
        {
            SceneManager.LoadScene(nomeCenaMenu);
        }
    }

    // ================= ATENUAÇÃO DE MÚSICA =================
    private void IniciarAtenuacaoMusica(bool atenuar)
    {
        if (!atenuarMusicaNaPausa) return;

        AudioSource fonte = ObterFonteMusica();
        if (fonte == null) return;

        if (atenuar && Mathf.Approximately(fatorDuckingMusica, 1f))
        {
            volumeMusicaBase = fonte.volume;
        }

        if (tweenVolumeMusica.isAlive) tweenVolumeMusica.Stop();

        float fatorAlvo = atenuar ? multiplicadorMusicaPausa : 1f;
        float duracao = Mathf.Max(0.01f, duracaoFadeMusica);

        tweenVolumeMusica = Tween.Custom(
            fatorDuckingMusica,
            fatorAlvo,
            duracao,
            valor => AplicarFatorMusica(valor),
            Ease.OutQuad,
            useUnscaledTime: true
        );
    }

    private void AplicarFatorMusica(float fator)
    {
        fatorDuckingMusica = fator;
        AudioSource fonte = ObterFonteMusica();
        if (fonte != null)
        {
            fonte.volume = volumeMusicaBase * fatorDuckingMusica;
        }
    }

    private void RestaurarMusicaImediatamente()
    {
        if (tweenVolumeMusica.isAlive) tweenVolumeMusica.Stop();

        AudioSource fonte = ObterFonteMusica();
        if (fonte != null && !Mathf.Approximately(fatorDuckingMusica, 1f))
        {
            fonte.volume = volumeMusicaBase;
        }

        fatorDuckingMusica = 1f;
    }

    private AudioSource ObterFonteMusica()
    {
        if (fonteMusicaOpcional != null) return fonteMusicaOpcional;
        if (fonteMusicaCache != null) return fonteMusicaCache;
        if (AudioManager.Instance == null) return null;

        AudioSource[] fontes = AudioManager.Instance.GetComponentsInChildren<AudioSource>(true);
        foreach (AudioSource fonte in fontes)
        {
            if (fonte.loop)
            {
                fonteMusicaCache = fonte;
                return fonteMusicaCache;
            }
        }

        if (fontes.Length > 0)
        {
            fonteMusicaCache = fontes[0];
        }

        return fonteMusicaCache;
    }

    // ================= AUXILIARES DE ANIMAÇÃO =================
    private void AnimarEntradaPainel(Transform painel, float duracao)
    {
        if (painel == null) return;

        if (tweenEscalaPainel.isAlive) tweenEscalaPainel.Stop();

        painel.localScale = Vector3.one * escalaInicialPainel;
        tweenEscalaPainel = Tween.Scale(
            painel,
            Vector3.one,
            Mathf.Max(0.01f, duracao),
            Ease.OutBack,
            useUnscaledTime: true
        );
    }

    private CanvasGroup ObterOuCriarCanvasGroup(GameObject alvo)
    {
        if (!alvo.TryGetComponent(out CanvasGroup cg))
        {
            cg = alvo.AddComponent<CanvasGroup>();
        }
        return cg;
    }

    private void PararTweensPausa()
    {
        if (tweenAlphaContainer.isAlive) tweenAlphaContainer.Stop();
        if (tweenEscalaPainel.isAlive) tweenEscalaPainel.Stop();
    }

    // ================= INTEGRAÇÃO COM AUDIOMANAGER =================
    private void ConfigurarListenersSliders()
    {
        if (sliderVolumeGeral != null)
        {
            sliderVolumeGeral.minValue = 0f;
            sliderVolumeGeral.maxValue = 1f;
            sliderVolumeGeral.onValueChanged.AddListener(AoMudarVolumeGeral);
        }

        if (sliderVolumeMusica != null)
        {
            sliderVolumeMusica.minValue = 0f;
            sliderVolumeMusica.maxValue = 1f;
            sliderVolumeMusica.onValueChanged.AddListener(AoMudarVolumeMusica);
        }

        if (sliderVolumeSFX != null)
        {
            sliderVolumeSFX.minValue = 0f;
            sliderVolumeSFX.maxValue = 1f;
            sliderVolumeSFX.onValueChanged.AddListener(AoMudarVolumeSFX);
        }
    }

    private void SincronizarSlidersComAudioManager()
    {
        float geral = AudioManager.Instance != null
            ? AudioManager.Instance.VolumeGeral
            : PlayerPrefs.GetFloat(PREF_VOLUME_GERAL, 1f);

        float musica = AudioManager.Instance != null
            ? AudioManager.Instance.VolumeMusica
            : PlayerPrefs.GetFloat(PREF_VOLUME_MUSICA, 0.7f);

        float sfx = AudioManager.Instance != null
            ? AudioManager.Instance.VolumeSFX
            : PlayerPrefs.GetFloat(PREF_VOLUME_SFX, 1f);

        if (sliderVolumeGeral != null) sliderVolumeGeral.SetValueWithoutNotify(geral);
        if (sliderVolumeMusica != null) sliderVolumeMusica.SetValueWithoutNotify(musica);
        if (sliderVolumeSFX != null) sliderVolumeSFX.SetValueWithoutNotify(sfx);
    }

    private void AoMudarVolumeGeral(float valor)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirVolumeGeral(valor);
        }
        else
        {
            AudioListener.volume = valor;
            PlayerPrefs.SetFloat(PREF_VOLUME_GERAL, valor);
        }

        ReaplicarAtenuacaoAposAjusteSlider();
    }

    private void AoMudarVolumeMusica(float valor)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirVolumeMusica(valor);
        }
        else
        {
            PlayerPrefs.SetFloat(PREF_VOLUME_MUSICA, valor);
        }

        ReaplicarAtenuacaoAposAjusteSlider();
    }

    private void ReaplicarAtenuacaoAposAjusteSlider()
    {
        if (!EstaPausado || !atenuarMusicaNaPausa) return;

        AudioSource fonte = ObterFonteMusica();
        if (fonte != null)
        {
            volumeMusicaBase = fonte.volume;
            fonte.volume = volumeMusicaBase * fatorDuckingMusica;
        }
    }

    private void AoMudarVolumeSFX(float valor)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirVolumeSFX(valor);
        }
        else
        {
            PlayerPrefs.SetFloat(PREF_VOLUME_SFX, valor);
        }
    }

    private void TocarSomBotao()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSomBotao();
        }
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        PararTweensPausa();
        if (tweenVolumeMusica.isAlive) tweenVolumeMusica.Stop();
        fatorDuckingMusica = 1f;

        fechandoPausa = false;
        EstaPausado = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        if (containerPausa != null)
        {
            if (canvasGroupContainer != null) canvasGroupContainer.alpha = 0f;
            containerPausa.SetActive(false);
        }

        AtualizarVisibilidadeBotaoHUD(cena.name);

        if (cena.name != nomeCenaShooter)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void AtualizarVisibilidadeBotaoHUD(string nomeCena)
    {
        if (botaoPausaHUD == null) return;

        bool ehMenu = nomeCena == nomeCenaMenu;
        bool esconderNoShooter = ocultarBotaoHUDNoShooter && nomeCena == nomeCenaShooter;
        bool bloqueadoFimDeTurno = bloquearDuranteFimDeTurno && FimDeTurnoEstaAtivo();

        botaoPausaHUD.SetActive(!ehMenu && !esconderNoShooter && !EstaPausado && !bloqueadoFimDeTurno);
    }

    private void OnApplicationFocus(bool temFoco)
    {
        if (!temFoco) return;

        string cenaAtual = SceneManager.GetActiveScene().name;
        if (EstaPausado || cenaAtual != nomeCenaShooter)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void OnDestroy()
    {
        PararTweensPausa();
        if (tweenVolumeMusica.isAlive) tweenVolumeMusica.Stop();
    }
}