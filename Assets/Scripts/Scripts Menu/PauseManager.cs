using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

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

    private float timeScaleAnterior = 1f;
    private CursorLockMode cursorLockAnterior = CursorLockMode.None;
    private bool cursorVisivelAnterior = true;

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
        if (containerPausa != null)
        {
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

        CanvasGroup cg = fimDeTurno.GetComponentInChildren<CanvasGroup>();
        return cg != null && cg.gameObject.activeInHierarchy && cg.alpha > 0.01f;
    }

    // ================= CONTROLE DE PAUSA =================
    public void PausarJogo()
    {
        if (EstaPausado) return;
        if (SceneManager.GetActiveScene().name == nomeCenaMenu) return;
        if (bloquearDuranteFimDeTurno && FimDeTurnoEstaAtivo()) return;

        EstaPausado = true;

        timeScaleAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        cursorLockAnterior = Cursor.lockState;
        cursorVisivelAnterior = Cursor.visible;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SincronizarSlidersComAudioManager();

        if (botaoPausaHUD != null) botaoPausaHUD.SetActive(false);
        if (containerPausa != null) containerPausa.SetActive(true);
        if (painelPrincipal != null) painelPrincipal.SetActive(true);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
    }

    public void ContinuarJogo()
    {
        if (!EstaPausado) return;

        TocarSomBotao();
        EstaPausado = false;

        Time.timeScale = timeScaleAnterior;

        Cursor.lockState = cursorLockAnterior;
        Cursor.visible = cursorVisivelAnterior;

        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (painelPrincipal != null) painelPrincipal.SetActive(true);
        if (containerPausa != null) containerPausa.SetActive(false);

        AtualizarVisibilidadeBotaoHUD(SceneManager.GetActiveScene().name);
    }

    // ================= NAVEGAÇÃO DE OPÇÕES =================
    public void AbrirOpcoes()
    {
        TocarSomBotao();
        SincronizarSlidersComAudioManager();

        if (painelPrincipal != null) painelPrincipal.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(true);
    }

    public void FecharOpcoes()
    {
        TocarSomBotao();

        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (painelPrincipal != null) painelPrincipal.SetActive(true);
    }

    // ================= VOLTAR PARA O MENU =================
    public void VoltarParaMenu()
    {
        TocarSomBotao();

        EstaPausado = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (botaoPausaHUD != null) botaoPausaHUD.SetActive(false);
        if (containerPausa != null) containerPausa.SetActive(false);

        if (!string.IsNullOrWhiteSpace(nomeCenaMenu))
        {
            SceneManager.LoadScene(nomeCenaMenu);
        }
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
        EstaPausado = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        if (containerPausa != null)
        {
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

        botaoPausaHUD.SetActive(!ehMenu && !esconderNoShooter && !EstaPausado);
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
}