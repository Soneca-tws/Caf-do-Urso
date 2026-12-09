using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using PrimeTween;

public class InterludioFinalNoite : MonoBehaviour
{
    [Header("Referências de UI")]
    [Tooltip("Usa automaticamente o FadeManager.Instancia se deixado vazio.")]
    [SerializeField] private FadeManager fadeManager;
    [Tooltip("Texto TMP na tela preta onde o diálogo final vai aparecer.")]
    [SerializeField] private TextMeshProUGUI textoDialogoFinal;
    [Tooltip("Referência opcional ao IntroTurnoNoite para ocultar a crosshair e a vinheta.")]
    [SerializeField] private IntroTurnoNoite introTurnoNoite;
    [SerializeField] private GameObject overlayVinhetaMascara;

    [Header("Diálogo Final (Tela Preta)")]
    [SerializeField] private List<string> frasesFinais = new List<string>
    {
        "O gerador já era...",
        "Agora não tem mais volta."
    };
    [Tooltip("Tempo base que cada frase fica visível na tela.")]
    [SerializeField] private float tempoPorFrase = 2.2f;
    [Tooltip("Tempo extra proporcional ao tamanho do texto.")]
    [SerializeField] private float tempoExtraPorLetra = 0.025f;
    [SerializeField] private float duracaoFadeTexto = 0.35f;
    [SerializeField] private float pausaAntesDoTexto = 0.5f;

    [Header("Transição e Próxima Cena")]
    [Tooltip("Atraso rápido após destruir a máquina antes de a tela começar a escurecer.")]
    [SerializeField] private float atrasoAntesEscurecer = 0.4f;
    [SerializeField] private float duracaoEscurecerTela = 1.1f;
    [Tooltip("Nome exato da próxima cena (deixe vazio ou crie a cena depois sem gerar erro).")]
    [SerializeField] private string nomeProximaCena = "";
    [SerializeField] private float pausaAntesCarregarCena = 0.6f;

    [Header("Áudio (Opcional)")]
    [Tooltip("Opcional: deixe vazio se já configurou a música da noite no AudioManager.")]
    [SerializeField] private AudioSource musicaNoite;
    [SerializeField] private AudioClip somTransicaoFinal;

    private bool sequenciaIniciada;

    private void Awake()
    {
        if (fadeManager == null)
            fadeManager = FadeManager.Instancia != null ? FadeManager.Instancia : FindAnyObjectByType<FadeManager>();

        if (introTurnoNoite == null)
            introTurnoNoite = FindAnyObjectByType<IntroTurnoNoite>();

        if (textoDialogoFinal != null)
            textoDialogoFinal.gameObject.SetActive(false);
    }

    /// <summary>
    /// Chame este método no MachineSabotage quando a máquina for destruída.
    /// </summary>
    public void IniciarInterludioFinal()
    {
        if (sequenciaIniciada) return;
        sequenciaIniciada = true;

        StartCoroutine(ExecutarInterludioFinal());
    }

    private IEnumerator ExecutarInterludioFinal()
    {
        if (atrasoAntesEscurecer > 0f)
        {
            yield return new WaitForSeconds(atrasoAntesEscurecer);
        }

        // 1. Trava controles do jogador, armas, crosshair e inimigos
        BloquearGameplay();

        if (somTransicaoFinal != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.TocarSFX(somTransicaoFinal, 0.02f);
            else if (Camera.main != null)
                AudioSource.PlayClipAtPoint(somTransicaoFinal, Camera.main.transform.position);
        }

        if (musicaNoite != null && musicaNoite.isPlaying)
        {
            Tween.AudioVolume(musicaNoite, 0f, duracaoEscurecerTela, Ease.OutQuad);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarMusicaInterludioFim();
        }

        // 2. Escurece a tela usando o TelaPreta do FadeManager
        CanvasGroup painelPreto = fadeManager != null ? fadeManager.fadePanel : null;
        if (painelPreto != null)
        {
            fadeManager.PararImagemInterludio();
            painelPreto.gameObject.SetActive(true);
            painelPreto.blocksRaycasts = true;
            yield return Tween.Alpha(painelPreto, 1f, duracaoEscurecerTela, Ease.InOutQuad).ToYieldInstruction();
        }

        if (overlayVinhetaMascara != null)
        {
            overlayVinhetaMascara.SetActive(false);
        }

        if (pausaAntesDoTexto > 0f)
        {
            yield return new WaitForSeconds(pausaAntesDoTexto);
        }

        // 3. Exibe o diálogo no TextMeshPro sobre a tela preta
        if (textoDialogoFinal != null && frasesFinais != null && frasesFinais.Count > 0)
        {
            textoDialogoFinal.gameObject.SetActive(true);

            foreach (string frase in frasesFinais)
            {
                textoDialogoFinal.text = frase;
                DefinirAlphaTexto(textoDialogoFinal, 0f);

                Tween fadeIn = Tween.Alpha(textoDialogoFinal, 1f, duracaoFadeTexto, Ease.OutQuad);
                if (fadeIn.isAlive) yield return fadeIn.ToYieldInstruction();

                float tempoLeitura = tempoPorFrase + (frase.Length * tempoExtraPorLetra);
                yield return new WaitForSeconds(tempoLeitura);

                Tween fadeOut = Tween.Alpha(textoDialogoFinal, 0f, duracaoFadeTexto, Ease.InQuad);
                if (fadeOut.isAlive) yield return fadeOut.ToYieldInstruction();
            }

            textoDialogoFinal.gameObject.SetActive(false);
        }

        if (pausaAntesCarregarCena > 0f)
        {
            yield return new WaitForSeconds(pausaAntesCarregarCena);
        }

        // 4. Carrega a próxima cena se ela já existir no Build Settings
        if (!string.IsNullOrWhiteSpace(nomeProximaCena) && Application.CanStreamedLevelBeLoaded(nomeProximaCena))
        {
            SceneManager.LoadScene(nomeProximaCena);
        }
        else
        {
            Debug.LogWarning($"[InterludioFinalNoite] Diálogo concluído. A cena '{nomeProximaCena}' ainda não foi criada ou adicionada ao Build Settings.");
        }
    }

    private void BloquearGameplay()
    {
        if (introTurnoNoite != null)
        {
            introTurnoNoite.DefinirCrosshairVisivel(false);
        }

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.enabled = false;
            Rigidbody rb = movement.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        PlayerCam cam = FindAnyObjectByType<PlayerCam>();
        if (cam != null) cam.enabled = false;

        ShotgunShoot shoot = FindAnyObjectByType<ShotgunShoot>();
        if (shoot != null) shoot.enabled = false;

        PlayerMelee melee = FindAnyObjectByType<PlayerMelee>();
        if (melee != null) melee.enabled = false;

        MaosUIManager maos = MaosUIManager.Instancia != null ? MaosUIManager.Instancia : FindAnyObjectByType<MaosUIManager>();
        if (maos != null)
        {
            maos.DefinirAndando(false);
            maos.DefinirArmasVisiveis(false);
        }

        EnemyAI[] inimigos = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI inimigo in inimigos)
        {
            if (inimigo == null) continue;
            inimigo.enabled = false;
            if (inimigo.agent != null && inimigo.agent.isOnNavMesh)
            {
                inimigo.agent.isStopped = true;
            }
        }
    }

    private void DefinirAlphaTexto(TextMeshProUGUI tmp, float alpha)
    {
        Color c = tmp.color;
        c.a = alpha;
        tmp.color = c;
    }
}