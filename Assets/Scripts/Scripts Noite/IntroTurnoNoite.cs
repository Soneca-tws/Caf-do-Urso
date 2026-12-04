using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PrimeTween;

public class IntroTurnoNoite : MonoBehaviour
{
    [Header("Referências de UI")]
    [Tooltip("Usa automaticamente o FadeManager.Instancia se deixado vazio.")]
    [SerializeField] private FadeManager fadeManager;
    [Tooltip("Texto TMP centralizado que aparece em vermelho sobre a tela preta.")]
    [SerializeField] private TextMeshProUGUI textoVermelho;
    [Tooltip("Imagem de vinheta escura nas bordas que fica ativa após vestir a máscara (opcional).")]
    [SerializeField] private Image overlayVinhetaMascara;

    [Header("Referências do Jogador (Bloqueadas na Intro)")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCam playerCam;
    [SerializeField] private ShotgunShoot shotgunShoot;
    [SerializeField] private PlayerMelee playerMelee;
    [SerializeField] private Camera cameraJogador;
    [Tooltip("Impede que inimigos patrulhem ou atirem no jogador enquanto a tela estiver preta.")]
    [SerializeField] private bool pausarInimigosDuranteIntro = true;

    [Header("Áudio")]
    [Tooltip("AudioSource com a música do turno da noite (deixe Play On Awake desmarcado).")]
    [SerializeField] private AudioSource musicaNoite;
    [Tooltip("Som opcional ao colocar a máscara no rosto.")]
    [SerializeField] private AudioClip somVestirMascara;

    [Header("Animação da Máscara (PrimeTween)")]
    [SerializeField] private float duracaoFadeInInicial = 1.0f;
    [Tooltip("Posição Y fora da tela embaixo onde a máscara começa.")]
    [SerializeField] private float posYInicialForaTela = -750f;
    [Tooltip("Posição Y onde o jogador segura a máscara para olhar antes de vestir.")]
    [SerializeField] private float posYOlhandoMascara = -30f;
    [Tooltip("Posição Y final subindo em direção ao rosto.")]
    [SerializeField] private float posYVestindoMascara = 260f;
    [SerializeField] private float escalaFinalVestindo = 1.45f;
    [SerializeField] private float duracaoErguerMascara = 0.65f;
    [SerializeField] private float pausaOlhandoMascara = 0.45f;
    [SerializeField] private float duracaoVestirMascara = 0.35f;

    [Header("Textos em Vermelho (Tela Preta)")]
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

    private Rigidbody playerRb;
    private EnemyAI[] inimigosNaCena;
    private Tween tweenTremorPos;
    private Tween tweenTremorRot;

    private void Awake()
    {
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

    private void Start()
    {
        StartCoroutine(ExecutarSequenciaIntro());
    }

    private void Update()
    {
        if (ativarOndaLetras && textoVermelho != null && textoVermelho.gameObject.activeInHierarchy)
        {
            AplicarOndaNasLetras();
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
        // 1. Trava movimentação, câmera, armas e inimigos
        DefinirEstadoGameplay(ativo: false);

        MaosUIManager gerenciadorMaos = ObterMaosUIManager();
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.PrepararMascaraIntro(posYInicialForaTela);
        }

        CanvasGroup painelPreto = fadeManager != null ? fadeManager.fadePanel : null;
        if (painelPreto != null)
        {
            fadeManager.PararImagemInterludio();
            painelPreto.gameObject.SetActive(true);
            painelPreto.alpha = 1f;
            painelPreto.blocksRaycasts = true;
        }

        if (textoVermelho != null)
            textoVermelho.gameObject.SetActive(false);

        if (overlayVinhetaMascara != null)
            overlayVinhetaMascara.gameObject.SetActive(false);

        // 2. Sai do Fade In revelando o mapa da noite (com o jogador ainda imóvel)
        if (painelPreto != null)
        {
            yield return Tween.Alpha(painelPreto, 0f, duracaoFadeInInicial, Ease.OutQuad).ToYieldInstruction();
            painelPreto.blocksRaycasts = false;
        }

        // 3. Ergue a máscara até a altura dos olhos e faz uma breve pausa
        if (gerenciadorMaos != null)
        {
            Tween tweenSubida = gerenciadorMaos.ErguerMascaraIntro(posYOlhandoMascara, duracaoErguerMascara);
            if (tweenSubida.isAlive) yield return tweenSubida.ToYieldInstruction();

            yield return new WaitForSeconds(pausaOlhandoMascara);

            // 4. Animação leve para cima vestindo a máscara
            Tween tweenVestir = gerenciadorMaos.VestirMascaraIntro(posYVestindoMascara, escalaFinalVestindo, duracaoVestirMascara);
            if (tweenVestir.isAlive) yield return tweenVestir.ToYieldInstruction();
        }

        // 5. Corta para a tela preta quando a máscara cobre o rosto
        if (somVestirMascara != null && cameraJogador != null)
        {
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

        // 6. Exibe os textos em vermelho com onda rápida nas letras na tela preta
        if (textoVermelho != null && frasesVermelhas.Count > 0)
        {
            textoVermelho.gameObject.SetActive(true);

            foreach (string frase in frasesVermelhas)
            {
                textoVermelho.text = frase;
                textoVermelho.ForceMeshUpdate();
                textoVermelho.rectTransform.localScale = Vector3.one;
                textoVermelho.rectTransform.localEulerAngles = Vector3.zero;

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

        // 7. Ativa o efeito de vinheta na tela, dispara a música e libera o jogador e as armas
        if (overlayVinhetaMascara != null)
        {
            overlayVinhetaMascara.gameObject.SetActive(true);
            Color cVinheta = overlayVinhetaMascara.color;
            cVinheta.a = opacidadeVinheta;
            overlayVinhetaMascara.color = cVinheta;
        }

        if (musicaNoite != null && !musicaNoite.isPlaying)
        {
            musicaNoite.Play();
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

    private MaosUIManager ObterMaosUIManager()
    {
        return MaosUIManager.Instancia != null
            ? MaosUIManager.Instancia
            : FindAnyObjectByType<MaosUIManager>();
    }

    private void DefinirEstadoGameplay(bool ativo)
    {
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
    }
}