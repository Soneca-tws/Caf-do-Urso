using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using PrimeTween;

public class IntroTurnoNoite : MonoBehaviour
{
    [Header("Referências de UI")]
    [Tooltip("Usa automaticamente o FadeManager.Instancia se deixado vazio.")]
    [SerializeField] private FadeManager fadeManager;
    [Tooltip("Objeto da crosshair de mira (pode estar em outro Canvas) que fica oculto durante a intro.")]
    [SerializeField] private GameObject crosshairMira;
    [Tooltip("Imagem que fica aparecendo e desaparecendo na tela preta no início da cena.")]
    [SerializeField] private Image imagemInterludio;
    [Tooltip("Texto TMP das 3 falas iniciais na tela preta (se vazio, usa o Texto Vermelho).")]
    [SerializeField] private TextMeshProUGUI textoAbertura;
    [Tooltip("Texto TMP centralizado que aparece em vermelho com ondas após vestir a máscara.")]
    [SerializeField] private TextMeshProUGUI textoVermelho;
    [Tooltip("Imagem de vinheta escura nas bordas que fica ativa após vestir a máscara (opcional).")]
    [SerializeField] private Image overlayVinhetaMascara;

    [Header("Respawn")]
    [Tooltip("Pula o interlúdio e a máscara quando a cena recarregar após a morte do jogador.")]
    [SerializeField] private bool pularIntroAoDarRespawn = true;
    [Tooltip("Tempo rápido de clareamento da tela preta ao dar respawn.")]
    [SerializeField] private float duracaoFadeOutRespawn = 0.25f;

    [Header("Abertura na Tela Preta (Interlúdio)")]
    [SerializeField] private List<string> frasesAbertura = new List<string>
    {
        "Deixe que eu te ajudo com isso",
        "O tempo passou mas você não consegue esquecer do seu tempo na envideo né ?",
        "vamos resolver isso juntos"
    };
    [Tooltip("Tempo base que cada frase inicial fica visível na tela.")]
    [SerializeField] private float tempoPorFraseAbertura = 2.4f;
    [Tooltip("Tempo adicional por letra para dar leitura confortável nas frases maiores.")]
    [SerializeField] private float tempoExtraPorLetra = 0.025f;
    [SerializeField] private float duracaoFadeTextoAbertura = 0.35f;

    [Header("Piscada da Imagem Interlúdio")]
    [SerializeField] [Range(0f, 1f)] private float alphaMaximoPiscada = 1f;
    [SerializeField] private float demoraPrimeiraPiscada = 0.5f;
    [SerializeField] private float tempoFadePiscada = 0.45f;
    [SerializeField] private float tempoVisivelPiscada = 0.5f;
    [SerializeField] private float tempoApagadaPiscada = 0.4f;

    [Header("Referências do Jogador (Bloqueadas na Intro)")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCam playerCam;
    [SerializeField] private ShotgunShoot shotgunShoot;
    [SerializeField] private PlayerMelee playerMelee;
    [SerializeField] private Camera cameraJogador;
    [Tooltip("Impede que inimigos patrulhem ou atirem no jogador enquanto a tela estiver preta.")]
    [SerializeField] private bool pausarInimigosDuranteIntro = true;

    [Header("Áudio")]
    [Tooltip("Opcional: deixe vazio se já configurou a música da noite no AudioManager.")]
    [SerializeField] private AudioSource musicaNoite;
    [Tooltip("Som opcional ao colocar a máscara no rosto.")]
    [SerializeField] private AudioClip somVestirMascara;
    [Tooltip("Som de impacto ao surgir cada texto vermelho (se vazio, usa o Som Impacto Texto Intro do AudioManager).")]
    [SerializeField] private AudioClip somImpactoTextoVermelho;

    [Header("Animação da Máscara (PrimeTween)")]
    [SerializeField] private float duracaoFadeInInicial = 1.0f;
    [Tooltip("Posição Y totalmente fora da tela embaixo onde a máscara começa.")]
    [SerializeField] private float posYInicialForaTela = -1100f;
    [Tooltip("Posição Y onde o jogador segura a máscara para olhar antes de vestir.")]
    [SerializeField] private float posYOlhandoMascara = -30f;
    [Tooltip("Posição Y final subindo em direção ao rosto.")]
    [SerializeField] private float posYVestindoMascara = 260f;
    [SerializeField] private float escalaFinalVestindo = 1.45f;
    [SerializeField] private float duracaoErguerMascara = 0.65f;
    [SerializeField] private float pausaOlhandoMascara = 0.45f;
    [SerializeField] private float duracaoVestirMascara = 0.35f;

    [Header("Textos em Vermelho (Após Vestir a Máscara)")]
    [SerializeField] private List<string> frasesVermelhas = new List<string>
    {
        "Faça eles pagarem",
        "Destrua o gerador",
        "Roube as caixas de café",
        "Faça eles pagarem"
    };
    [SerializeField] private float tempoPorFrase = 1.3f;
    [SerializeField] private Vector3 forcaTremorTexto = new Vector3(3f, 3f, 0f);
    [SerializeField] private float rotacaoTremorTexto = 0.8f;

    [Header("Efeito de Onda nas Letras")]
    [SerializeField] private bool ativarOndaLetras = true;
    [Tooltip("Altura máxima que cada letra sobe e desce em pixels.")]
    [SerializeField] private float amplitudeOnda = 10f;
    [Tooltip("Velocidade da ondulação.")]
    [SerializeField] private float velocidadeOnda = 18f;
    [Tooltip("Diferença de fase entre uma letra e a próxima.")]
    [SerializeField] private float frequenciaOnda = 0.85f;

    [Header("Efeito de Tela ao Iniciar o Turno")]
    [SerializeField] [Range(0f, 1f)] private float opacidadeVinheta = 0.65f;
    [SerializeField] private float duracaoFadeOutFinal = 0.45f;
    [SerializeField] private float pulsoFovAoIniciar = 6f;

    private static string cenaComIntroConcluida = string.Empty;
    private static bool eventoCenaRegistrado = false;

    private Rigidbody playerRb;
    private EnemyAI[] inimigosNaCena;
    private Tween tweenTremorPos;
    private Tween tweenTremorRot;
    private Tween tweenPiscarImagem;
    private Coroutine corrotinaPiscarImagem;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstadoEstatico()
    {
        cenaComIntroConcluida = string.Empty;
        eventoCenaRegistrado = false;
    }

    private void Awake()
    {
        if (!eventoCenaRegistrado)
        {
            SceneManager.sceneLoaded += AoCarregarCena;
            eventoCenaRegistrado = true;
        }

        if (fadeManager == null)
            fadeManager = FadeManager.Instancia != null ? FadeManager.Instancia : FindAnyObjectByType<FadeManager>();

        if (fadeManager != null)
        {
            fadeManager.fadeInAutomatico = false;
        }

        if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null) playerRb = playerMovement.GetComponent<Rigidbody>();

        if (playerCam == null) playerCam = FindAnyObjectByType<PlayerCam>();
        if (shotgunShoot == null) shotgunShoot = FindAnyObjectByType<ShotgunShoot>();
        if (playerMelee == null) playerMelee = FindAnyObjectByType<PlayerMelee>();
        if (cameraJogador == null) cameraJogador = Camera.main;
    }

    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (!string.IsNullOrEmpty(cenaComIntroConcluida) && cena.name != cenaComIntroConcluida)
        {
            cenaComIntroConcluida = string.Empty;
        }
    }

    public static void ResetarRegistroIntro()
    {
        cenaComIntroConcluida = string.Empty;
    }

    private void Start()
    {
        string cenaAtual = SceneManager.GetActiveScene().name;

        if (pularIntroAoDarRespawn && cenaComIntroConcluida == cenaAtual)
        {
            StartCoroutine(IniciarDiretoAposRespawn());
        }
        else
        {
            StartCoroutine(ExecutarSequenciaIntro());
        }
    }

    private void Update()
    {
        if (ativarOndaLetras && textoVermelho != null && textoVermelho.gameObject.activeInHierarchy)
        {
            AplicarOndaNasLetras();
        }
    }

    private void IniciarMusicaDaFase()
    {
        if (musicaNoite != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PararMusica(0.15f);
            }

            if (!musicaNoite.isPlaying)
            {
                musicaNoite.Play();
            }
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.RetomarMusicaDaCenaAtual();
        }
    }

    private IEnumerator IniciarDiretoAposRespawn()
    {
        Time.timeScale = 1f;

        MaosUIManager gerenciadorMaos = ObterMaosUIManager();
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.OcultarMascaraIntro();
        }

        if (imagemInterludio != null)
            imagemInterludio.gameObject.SetActive(false);

        if (textoAbertura != null)
            textoAbertura.gameObject.SetActive(false);

        if (textoVermelho != null)
            textoVermelho.gameObject.SetActive(false);

        if (overlayVinhetaMascara != null)
        {
            overlayVinhetaMascara.gameObject.SetActive(true);
            Color cVinheta = overlayVinhetaMascara.color;
            cVinheta.a = opacidadeVinheta;
            overlayVinhetaMascara.color = cVinheta;
        }

        IniciarMusicaDaFase();
        DefinirEstadoGameplay(ativo: true);

        CanvasGroup painelPreto = fadeManager != null ? fadeManager.fadePanel : null;
        if (painelPreto != null)
        {
            fadeManager.PararImagemInterludio();
            painelPreto.gameObject.SetActive(true);
            painelPreto.alpha = 1f;
            painelPreto.blocksRaycasts = false;

            yield return Tween.Alpha(painelPreto, 0f, duracaoFadeOutRespawn, Ease.OutQuad).ToYieldInstruction();
        }
    }

    private void AplicarOndaNasLetras()
    {
        textoVermelho.ForceMeshUpdate();
        TMP_TextInfo textInfo = textoVermelho.textInfo;

        if (textInfo == null || textInfo.characterCount == 0) return;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;
            Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;

            float deslocamentoY = Mathf.Sin(Time.unscaledTime * velocidadeOnda + i * frequenciaOnda) * amplitudeOnda;
            Vector3 offset = new Vector3(0f, deslocamentoY, 0f);

            vertices[vertexIndex + 0] += offset;
            vertices[vertexIndex + 1] += offset;
            vertices[vertexIndex + 2] += offset;
            vertices[vertexIndex + 3] += offset;
        }

        textoVermelho.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    private IEnumerator ExecutarSequenciaIntro()
    {
        // 1. Trava movimentação, câmera, armas, crosshair e inimigos, e inicia a música da fase direto
        DefinirEstadoGameplay(ativo: false);
        IniciarMusicaDaFase();

        MaosUIManager gerenciadorMaos = ObterMaosUIManager();
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.OcultarMascaraIntro();
        }

        CanvasGroup painelPreto = fadeManager != null ? fadeManager.fadePanel : null;
        if (painelPreto != null)
        {
            fadeManager.PararImagemInterludio();
            painelPreto.gameObject.SetActive(true);
            painelPreto.alpha = 1f;
            painelPreto.blocksRaycasts = true;
        }

        if (textoAbertura != null)
            textoAbertura.gameObject.SetActive(false);

        if (textoVermelho != null)
            textoVermelho.gameObject.SetActive(false);

        if (overlayVinhetaMascara != null)
            overlayVinhetaMascara.gameObject.SetActive(false);

        // 2. Inicia a imagem piscando na tela preta junto com as 3 falas de abertura
        if (imagemInterludio != null)
        {
            corrotinaPiscarImagem = StartCoroutine(PiscarImagemInterludioLoop());
        }

        TextMeshProUGUI alvoTextoAbertura = textoAbertura != null ? textoAbertura : textoVermelho;
        bool usandoTextoVermelhoComoFallback = (textoAbertura == null && textoVermelho != null);
        Color corOriginalFallback = usandoTextoVermelhoComoFallback ? textoVermelho.color : Color.white;

        if (alvoTextoAbertura != null && frasesAbertura != null && frasesAbertura.Count > 0)
        {
            alvoTextoAbertura.gameObject.SetActive(true);

            foreach (string frase in frasesAbertura)
            {
                alvoTextoAbertura.text = frase;
                DefinirAlphaGraphic(alvoTextoAbertura, 0f);

                Tween fadeInTxt = Tween.Alpha(alvoTextoAbertura, 1f, duracaoFadeTextoAbertura, Ease.OutQuad);
                if (fadeInTxt.isAlive) yield return fadeInTxt.ToYieldInstruction();

                float tempoLeitura = tempoPorFraseAbertura + (frase.Length * tempoExtraPorLetra);
                yield return new WaitForSeconds(tempoLeitura);

                Tween fadeOutTxt = Tween.Alpha(alvoTextoAbertura, 0f, duracaoFadeTextoAbertura, Ease.InQuad);
                if (fadeOutTxt.isAlive) yield return fadeOutTxt.ToYieldInstruction();
            }

            alvoTextoAbertura.gameObject.SetActive(false);

            if (usandoTextoVermelhoComoFallback)
            {
                textoVermelho.color = corOriginalFallback;
            }
        }
        else if (imagemInterludio != null)
        {
            yield return new WaitForSeconds(3f);
        }

        // Encerra a imagem piscando antes de abrir a visão da noite
        yield return PararImagemInterludioSuave();

        // 3. Sai do Fade In revelando o mapa da noite (com o jogador ainda imóvel)
        if (painelPreto != null)
        {
            yield return Tween.Alpha(painelPreto, 0f, duracaoFadeInInicial, Ease.OutQuad).ToYieldInstruction();
            painelPreto.blocksRaycasts = false;
        }

        // 4. Prepara e ergue a máscara de baixo da tela até a altura dos olhos
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.PrepararMascaraIntro(posYInicialForaTela);

            Tween tweenSubida = gerenciadorMaos.ErguerMascaraIntro(posYOlhandoMascara, duracaoErguerMascara);
            if (tweenSubida.isAlive) yield return tweenSubida.ToYieldInstruction();

            yield return new WaitForSeconds(pausaOlhandoMascara);

            // 5. Animação leve para cima vestindo a máscara
            Tween tweenVestir = gerenciadorMaos.VestirMascaraIntro(posYVestindoMascara, escalaFinalVestindo, duracaoVestirMascara);
            if (tweenVestir.isAlive) yield return tweenVestir.ToYieldInstruction();
        }

        // 6. Corta para a tela preta quando a máscara cobre o rosto
        if (somVestirMascara != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.TocarSFX(somVestirMascara, 0.03f);
            else if (cameraJogador != null)
                AudioSource.PlayClipAtPoint(somVestirMascara, cameraJogador.transform.position);
        }

        if (painelPreto != null)
        {
            painelPreto.blocksRaycasts = true;
            yield return Tween.Alpha(painelPreto, 1f, 0.08f, Ease.Linear).ToYieldInstruction();
        }

        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.OcultarMascaraIntro();
        }

        // 7. Exibe os textos em vermelho com impacto sonoro e onda rápida nas letras na tela preta
        if (textoVermelho != null && frasesVermelhas.Count > 0)
        {
            textoVermelho.gameObject.SetActive(true);

            foreach (string frase in frasesVermelhas)
            {
                textoVermelho.text = frase;
                textoVermelho.ForceMeshUpdate();
                textoVermelho.rectTransform.localScale = Vector3.one;
                textoVermelho.rectTransform.localEulerAngles = Vector3.zero;

                if (AudioManager.Instance != null)
                {
                    if (somImpactoTextoVermelho != null)
                        AudioManager.Instance.TocarSFX(somImpactoTextoVermelho, 0.03f);
                    else
                        AudioManager.Instance.TocarSomImpactoTextoIntro();
                }

                Tween.PunchScale(textoVermelho.rectTransform, new Vector3(0.22f, 0.22f, 0f), 0.25f, frequency: 10);

                if (forcaTremorTexto.sqrMagnitude > 0f)
                {
                    tweenTremorPos = Tween.ShakeLocalPosition(textoVermelho.rectTransform, forcaTremorTexto, tempoPorFrase, frequency: 30);
                }

                if (rotacaoTremorTexto > 0f)
                {
                    tweenTremorRot = Tween.ShakeLocalRotation(textoVermelho.rectTransform, new Vector3(0f, 0f, rotacaoTremorTexto), tempoPorFrase, frequency: 28);
                }

                yield return new WaitForSeconds(tempoPorFrase);

                if (tweenTremorPos.isAlive) tweenTremorPos.Stop();
                if (tweenTremorRot.isAlive) tweenTremorRot.Stop();
            }

            textoVermelho.gameObject.SetActive(false);
        }
        else
        {
            yield return new WaitForSeconds(0.6f);
        }

        // Marca a intro desta cena como concluída para que o respawn pule direto para o gameplay
        cenaComIntroConcluida = SceneManager.GetActiveScene().name;

        // 8. Ativa o efeito de vinheta na tela e libera o jogador, armas e crosshair
        if (overlayVinhetaMascara != null)
        {
            overlayVinhetaMascara.gameObject.SetActive(true);
            Color cVinheta = overlayVinhetaMascara.color;
            cVinheta.a = opacidadeVinheta;
            overlayVinhetaMascara.color = cVinheta;
        }

        DefinirEstadoGameplay(ativo: true);

        if (cameraJogador != null && pulsoFovAoIniciar > 0f)
        {
            float fovOriginal = cameraJogador.fieldOfView;
            Tween.Custom(fovOriginal, fovOriginal - pulsoFovAoIniciar, 0.14f, val => cameraJogador.fieldOfView = val, Ease.OutQuad)
                .OnComplete(() =>
                {
                    if (cameraJogador != null)
                    {
                        Tween.Custom(cameraJogador.fieldOfView, fovOriginal, 0.35f, val => cameraJogador.fieldOfView = val, Ease.OutCubic);
                    }
                });
        }

        if (painelPreto != null)
        {
            yield return Tween.Alpha(painelPreto, 0f, duracaoFadeOutFinal, Ease.OutCubic).ToYieldInstruction();
            painelPreto.blocksRaycasts = false;
        }
    }

    public void DefinirCrosshairVisivel(bool visivel)
    {
        if (crosshairMira != null)
        {
            crosshairMira.SetActive(visivel);
        }
    }

    private IEnumerator PiscarImagemInterludioLoop()
    {
        imagemInterludio.gameObject.SetActive(true);
        DefinirAlphaGraphic(imagemInterludio, 0f);

        if (demoraPrimeiraPiscada > 0f)
        {
            yield return new WaitForSeconds(demoraPrimeiraPiscada);
        }

        while (true)
        {
            tweenPiscarImagem = Tween.Alpha(imagemInterludio, alphaMaximoPiscada, tempoFadePiscada, Ease.InOutSine);
            if (tweenPiscarImagem.isAlive) yield return tweenPiscarImagem.ToYieldInstruction();

            if (tempoVisivelPiscada > 0f)
            {
                yield return new WaitForSeconds(tempoVisivelPiscada);
            }

            tweenPiscarImagem = Tween.Alpha(imagemInterludio, 0f, tempoFadePiscada, Ease.InOutSine);
            if (tweenPiscarImagem.isAlive) yield return tweenPiscarImagem.ToYieldInstruction();

            if (tempoApagadaPiscada > 0f)
            {
                yield return new WaitForSeconds(tempoApagadaPiscada);
            }
        }
    }

    private IEnumerator PararImagemInterludioSuave()
    {
        if (corrotinaPiscarImagem != null)
        {
            StopCoroutine(corrotinaPiscarImagem);
            corrotinaPiscarImagem = null;
        }

        if (tweenPiscarImagem.isAlive)
        {
            tweenPiscarImagem.Stop();
        }

        if (imagemInterludio != null && imagemInterludio.gameObject.activeSelf)
        {
            if (imagemInterludio.color.a > 0.01f)
            {
                Tween fadeOutImg = Tween.Alpha(imagemInterludio, 0f, 0.3f, Ease.OutQuad);
                if (fadeOutImg.isAlive) yield return fadeOutImg.ToYieldInstruction();
            }

            imagemInterludio.gameObject.SetActive(false);
        }
    }

    private void DefinirAlphaGraphic(Graphic alvo, float alpha)
    {
        if (alvo == null) return;
        Color c = alvo.color;
        c.a = alpha;
        alvo.color = c;
    }

    private MaosUIManager ObterMaosUIManager()
    {
        return MaosUIManager.Instancia != null
            ? MaosUIManager.Instancia
            : FindAnyObjectByType<MaosUIManager>();
    }

    private void DefinirEstadoGameplay(bool ativo)
    {
        DefinirCrosshairVisivel(ativo);

        if (playerMovement != null)
        {
            playerMovement.enabled = ativo;
        }

        if (!ativo && playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        if (playerCam != null)
        {
            playerCam.enabled = ativo;
        }

        if (shotgunShoot != null)
        {
            shotgunShoot.enabled = ativo;
        }

        if (playerMelee != null)
        {
            playerMelee.enabled = ativo;
        }

        MaosUIManager gerenciadorMaos = ObterMaosUIManager();
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.DefinirAndando(false);
            gerenciadorMaos.DefinirArmasVisiveis(ativo);
        }

        if (pausarInimigosDuranteIntro)
        {
            if (!ativo)
            {
                inimigosNaCena = FindObjectsByType<EnemyAI>();
            }

            if (inimigosNaCena != null)
            {
                foreach (EnemyAI inimigo in inimigosNaCena)
                {
                    if (inimigo == null) continue;
                    inimigo.enabled = ativo;
                    if (inimigo.agent != null && inimigo.agent.isOnNavMesh)
                    {
                        inimigo.agent.isStopped = !ativo;
                    }
                }
            }
        }
    }

    private void OnDisable()
    {
        if (tweenTremorPos.isAlive) tweenTremorPos.Stop();
        if (tweenTremorRot.isAlive) tweenTremorRot.Stop();
        if (tweenPiscarImagem.isAlive) tweenPiscarImagem.Stop();
    }
}