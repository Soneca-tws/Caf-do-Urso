using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PrimeTween;

public class FimDeTurno : MonoBehaviour
{
    public enum MomentoInicioMusicaFinal
    {
        AoIniciarFimDeTurno,
        NaTelaPreta,
        AoRevelarClienteFinal
    }

    [Header("Referências do Sistema")]
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private CameraTransition cameraTransition;
    [SerializeField] private Camera cameraPrincipal;
    [Tooltip("Opcional: arraste aqui se houver um botão Esc local na cena (o botão do PauseManager já é desativado automaticamente).")]
    [SerializeField] private GameObject botaoEscCena;

    [Header("1. Diálogo na Cafeteria (Fim do Expediente)")]
    [Tooltip("Tempo de espera após o último cliente sair antes de começar o diálogo final.")]
    [SerializeField] private float atrasoInicio = 1.0f;
    [SerializeField] private DialogueSequence dialogoFimCafeteria;

    [Header("2. Diálogo na Tela Preta")]
    [SerializeField] private DialogueSequence dialogoTelaPreta;
    [Tooltip("Marque se quiser que a imagem piscando do FadeManager apareça durante esse diálogo na tela preta.")]
    [SerializeField] private bool piscarImagemNaTelaPreta = false;

    [Header("3. Cliente Final na Cafeteria (Sprite Único)")]
    [Tooltip("GameObject do cliente final já posicionado no balcão (começa desativado na cena).")]
    [SerializeField] private GameObject clienteFinalObjeto;
    [Tooltip("Tempo após a tela clarear para iniciar o diálogo com o cliente final.")]
    [SerializeField] private float atrasoDialogoClienteFinal = 0.65f;
    [SerializeField] private DialogueSequence dialogoClienteFinal;

    [Header("Pós-Processamento e Zoom (Cliente Final)")]
    [Tooltip("Global Volume exclusivo para o cliente final (Priority maior que o Volume do Interlúdio).")]
    [SerializeField] private Volume volumeClienteFinal;
    [Tooltip("Intensidade máxima da aberração cromática ao final da subida (1 = máximo).")]
    [Range(0f, 1f)] [SerializeField] private float intensidadeMaximaAberracao = 1.0f;
    [Tooltip("Tempo em segundos para a aberração cromática ir de 0 até o máximo.")]
    [SerializeField] private float duracaoSubidaAberracao = 12.0f;
    [Tooltip("Multiplicador do FOV/Tamanho da câmera no final do zoom (0.78 = aproxima 22%).")]
    [Range(0.45f, 1f)] [SerializeField] private float fatorZoomFinal = 0.78f;
    [Tooltip("Tempo em segundos para completar a aproximação da câmera.")]
    [SerializeField] private float duracaoZoomCamera = 12.0f;

    [Header("4. Tela Final (Obrigado por Jogar)")]
    [Tooltip("Painel de UI com a mensagem 'Obrigado por jogar' (fica na frente da TelaPreta e começa desativado).")]
    [SerializeField] private GameObject telaObrigadoPorJogar;
    [SerializeField] private float atrasoExibirObrigado = 0.5f;
    [SerializeField] private float duracaoFadeObrigado = 0.8f;
    [SerializeField] private string nomeCenaMenu = "Menu";

    [Header("Áudio")]
    [Tooltip("Define em qual etapa do encerramento a 'Musica Momento Final' do AudioManager começa a tocar.")]
    [SerializeField] private MomentoInicioMusicaFinal iniciarMusicaFinalEm = MomentoInicioMusicaFinal.AoRevelarClienteFinal;
    [Tooltip("Se marcado e a música final só começar no Cliente Final, toca a música de interlúdio durante a tela preta.")]
    [SerializeField] private bool tocarInterludioNaTelaPreta = true;
    [Tooltip("Opcional: deixe vazio se a música da cafeteria já estiver no AudioManager.")]
    [SerializeField] private AudioSource musicaCafeteria;
    [SerializeField] private AudioClip somAparicaoClienteFinal;

    private bool sequenciaIniciada = false;
    private Tween tweenAtual;
    private Tween tweenAberracao;
    private Tween tweenZoomCamera;
    private Action callbackDialogoAtual;
    private ChromaticAberration chromaticAberration;

    private float fovOriginal;
    private float orthoSizeOriginal;
    private bool cameraInicializada = false;

    public bool SequenciaEmAndamento => sequenciaIniciada;

    private void Awake()
    {
        if (dialogueRunner == null)
        {
            dialogueRunner = FindAnyObjectByType<DialogueRunner>();
        }

        if (cameraTransition == null)
        {
            cameraTransition = FindAnyObjectByType<CameraTransition>();
        }

        if (cameraPrincipal == null)
        {
            cameraPrincipal = Camera.main;
        }

        if (cameraPrincipal != null)
        {
            fovOriginal = cameraPrincipal.fieldOfView;
            orthoSizeOriginal = cameraPrincipal.orthographicSize;
            cameraInicializada = true;
        }

        if (clienteFinalObjeto != null)
        {
            clienteFinalObjeto.SetActive(false);
        }

        if (telaObrigadoPorJogar != null)
        {
            telaObrigadoPorJogar.SetActive(false);
        }

        if (volumeClienteFinal != null)
        {
            volumeClienteFinal.weight = 0f;
            if (volumeClienteFinal.profile != null)
            {
                volumeClienteFinal.profile.TryGet(out chromaticAberration);
                if (chromaticAberration != null)
                {
                    chromaticAberration.intensity.Override(0f);
                }
            }
        }
    }

    public void IniciarFimDeTurno()
    {
        if (sequenciaIniciada) return;
        sequenciaIniciada = true;

        if (botaoEscCena != null)
        {
            botaoEscCena.SetActive(false);
        }

        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.NotificarInicioFimDeTurno();
        }

        if (cameraTransition != null)
        {
            cameraTransition.DefinirTravaPrateleira(true);
        }

        if (iniciarMusicaFinalEm == MomentoInicioMusicaFinal.AoIniciarFimDeTurno && AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarMusicaMomentoFinal();
        }

        tweenAtual.Stop();
        tweenAtual = Tween.Delay(Mathf.Max(0f, atrasoInicio), Etapa1_DialogoCafeteria);
    }

    private void Etapa1_DialogoCafeteria()
    {
        if (dialogoFimCafeteria != null && dialogueRunner != null)
        {
            IniciarDialogoComCallback(dialogoFimCafeteria, () =>
            {
                FecharCaixaDialogo();
                Etapa2_EscurecerParaTelaPreta();
            });
        }
        else
        {
            Etapa2_EscurecerParaTelaPreta();
        }
    }

    private void Etapa2_EscurecerParaTelaPreta()
    {
        if (AudioManager.Instance != null)
        {
            if (iniciarMusicaFinalEm == MomentoInicioMusicaFinal.NaTelaPreta)
            {
                AudioManager.Instance.TocarMusicaMomentoFinal();
            }
            else if (iniciarMusicaFinalEm == MomentoInicioMusicaFinal.AoRevelarClienteFinal && tocarInterludioNaTelaPreta)
            {
                AudioManager.Instance.TocarMusicaInterludioFim();
            }
        }

        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.EscurecerCena(Etapa3_DialogoNaTelaPreta);
        }
        else
        {
            Etapa3_DialogoNaTelaPreta();
        }
    }

    private void Etapa3_DialogoNaTelaPreta()
    {
        if (dialogoTelaPreta != null && dialogueRunner != null)
        {
            if (piscarImagemNaTelaPreta && FadeManager.Instancia != null)
            {
                FadeManager.Instancia.IniciarImagemInterludio(0f);
            }

            IniciarDialogoComCallback(dialogoTelaPreta, () =>
            {
                FecharCaixaDialogo();

                if (FadeManager.Instancia != null)
                {
                    FadeManager.Instancia.PararImagemInterludio();
                }

                Etapa4_VoltarParaCafeteriaComCliente();
            });
        }
        else
        {
            Etapa4_VoltarParaCafeteriaComCliente();
        }
    }

    private void Etapa4_VoltarParaCafeteriaComCliente()
    {
        if (clienteFinalObjeto != null)
        {
            clienteFinalObjeto.SetActive(true);
        }

        if (iniciarMusicaFinalEm == MomentoInicioMusicaFinal.AoRevelarClienteFinal && AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarMusicaMomentoFinal();
        }

        if (somAparicaoClienteFinal != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.TocarSFX(somAparicaoClienteFinal, 0.02f);
            else if (cameraPrincipal != null)
                AudioSource.PlayClipAtPoint(somAparicaoClienteFinal, cameraPrincipal.transform.position);
        }

        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.RevelarCena();
        }

        IniciarSubidaChromaticAberration();
        IniciarZoomCamera();

        tweenAtual.Stop();
        tweenAtual = Tween.Delay(Mathf.Max(0f, atrasoDialogoClienteFinal), Etapa5_DialogoClienteFinal);
    }

    private void IniciarSubidaChromaticAberration()
    {
        if (volumeClienteFinal == null) return;

        volumeClienteFinal.enabled = true;
        volumeClienteFinal.weight = 1f;

        if (chromaticAberration == null && volumeClienteFinal.profile != null)
        {
            volumeClienteFinal.profile.TryGet(out chromaticAberration);
        }

        if (chromaticAberration == null) return;

        if (tweenAberracao.isAlive) tweenAberracao.Stop();

        chromaticAberration.active = true;
        chromaticAberration.intensity.overrideState = true;
        chromaticAberration.intensity.Override(0f);

        tweenAberracao = Tween.Custom(
            0f,
            intensidadeMaximaAberracao,
            Mathf.Max(0.1f, duracaoSubidaAberracao),
            valor =>
            {
                if (volumeClienteFinal != null)
                {
                    volumeClienteFinal.weight = 1f;
                }

                if (chromaticAberration != null)
                {
                    chromaticAberration.intensity.Override(valor);
                }
            },
            Ease.InQuad
        );
    }

    private void IniciarZoomCamera()
    {
        if (!cameraInicializada || cameraPrincipal == null) return;

        if (tweenZoomCamera.isAlive) tweenZoomCamera.Stop();

        float duracao = Mathf.Max(0.1f, duracaoZoomCamera);

        if (cameraPrincipal.orthographic)
        {
            float alvoOrtho = orthoSizeOriginal * fatorZoomFinal;
            tweenZoomCamera = Tween.Custom(
                orthoSizeOriginal,
                alvoOrtho,
                duracao,
                valor =>
                {
                    if (cameraPrincipal != null)
                        cameraPrincipal.orthographicSize = valor;
                },
                Ease.InOutSine
            );
        }
        else
        {
            float alvoFov = fovOriginal * fatorZoomFinal;
            tweenZoomCamera = Tween.Custom(
                fovOriginal,
                alvoFov,
                duracao,
                valor =>
                {
                    if (cameraPrincipal != null)
                        cameraPrincipal.fieldOfView = valor;
                },
                Ease.InOutSine
            );
        }
    }

    private void ResetarEfeitosFinais()
    {
        if (tweenAberracao.isAlive) tweenAberracao.Stop();
        if (tweenZoomCamera.isAlive) tweenZoomCamera.Stop();

        if (chromaticAberration != null)
        {
            chromaticAberration.intensity.Override(0f);
        }

        if (volumeClienteFinal != null)
        {
            volumeClienteFinal.weight = 0f;
        }

        if (cameraInicializada && cameraPrincipal != null)
        {
            cameraPrincipal.fieldOfView = fovOriginal;
            cameraPrincipal.orthographicSize = orthoSizeOriginal;
        }
    }

    private void Etapa5_DialogoClienteFinal()
    {
        if (dialogoClienteFinal != null && dialogueRunner != null)
        {
            IniciarDialogoComCallback(dialogoClienteFinal, () =>
            {
                FecharCaixaDialogo();
                Etapa6_EscurecerParaTelaFinal();
            });
        }
        else
        {
            Etapa6_EscurecerParaTelaFinal();
        }
    }

    private void Etapa6_EscurecerParaTelaFinal()
    {
        if (musicaCafeteria != null && musicaCafeteria.isPlaying)
        {
            Tween.AudioVolume(musicaCafeteria, 0f, 1.0f, Ease.OutQuad);
        }

        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.EscurecerCena(Etapa7_MostrarObrigadoPorJogar);
        }
        else
        {
            Etapa7_MostrarObrigadoPorJogar();
        }
    }

    private void Etapa7_MostrarObrigadoPorJogar()
    {
        ResetarEfeitosFinais();

        tweenAtual.Stop();
        tweenAtual = Tween.Delay(Mathf.Max(0f, atrasoExibirObrigado), () =>
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (telaObrigadoPorJogar != null)
            {
                telaObrigadoPorJogar.SetActive(true);

                CanvasGroup cg = telaObrigadoPorJogar.GetComponent<CanvasGroup>();
                if (cg == null)
                {
                    cg = telaObrigadoPorJogar.AddComponent<CanvasGroup>();
                }

                cg.alpha = 0f;
                Tween.Alpha(cg, 1f, duracaoFadeObrigado, Ease.OutQuad);
            }
        });
    }

    private void IniciarDialogoComCallback(DialogueSequence sequencia, Action aoTerminar)
    {
        LimparCallbackDialogo();
        callbackDialogoAtual = aoTerminar;
        dialogueRunner.OnDialogueEnded += AoTerminarDialogoAtual;
        dialogueRunner.StartDialogue(sequencia);
    }

    private void AoTerminarDialogoAtual()
    {
        Action callback = callbackDialogoAtual;
        LimparCallbackDialogo();
        callback?.Invoke();
    }

    private void LimparCallbackDialogo()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.OnDialogueEnded -= AoTerminarDialogoAtual;
        }
        callbackDialogoAtual = null;
    }

    private void FecharCaixaDialogo()
    {
        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.ForcarFechamento();
        }
    }

    public void VoltarParaMenu()
    {
        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PararMusica(0.4f);
        }

        if (!string.IsNullOrWhiteSpace(nomeCenaMenu))
        {
            SceneManager.LoadScene(nomeCenaMenu);
        }
    }

    public void SairDoJogo()
    {
        Application.Quit();
    }

    private void OnDestroy()
    {
        tweenAtual.Stop();
        ResetarEfeitosFinais();
        LimparCallbackDialogo();
    }
}