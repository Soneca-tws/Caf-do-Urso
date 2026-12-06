using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using PrimeTween;

public class FimDeTurno : MonoBehaviour
{
    [Header("Referências do Sistema")]
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private CameraTransition cameraTransition;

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

    [Header("4. Tela Final (Obrigado por Jogar)")]
    [Tooltip("Painel de UI com a mensagem 'Obrigado por jogar' (fica na frente da TelaPreta e começa desativado).")]
    [SerializeField] private GameObject telaObrigadoPorJogar;
    [SerializeField] private float atrasoExibirObrigado = 0.5f;
    [SerializeField] private float duracaoFadeObrigado = 0.8f;
    [SerializeField] private string nomeCenaMenu = "Menu";

    [Header("Áudio (Opcional)")]
    [SerializeField] private AudioSource musicaCafeteria;
    [SerializeField] private AudioClip somAparicaoClienteFinal;

    private bool sequenciaIniciada = false;
    private Tween tweenAtual;
    private Action callbackDialogoAtual;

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

        if (clienteFinalObjeto != null)
        {
            clienteFinalObjeto.SetActive(false);
        }

        if (telaObrigadoPorJogar != null)
        {
            telaObrigadoPorJogar.SetActive(false);
        }
    }

    public void IniciarFimDeTurno()
    {
        if (sequenciaIniciada) return;
        sequenciaIniciada = true;

        if (cameraTransition != null)
        {
            cameraTransition.DefinirTravaPrateleira(true);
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

        if (somAparicaoClienteFinal != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(somAparicaoClienteFinal, Camera.main.transform.position);
        }

        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.RevelarCena();
        }

        tweenAtual.Stop();
        tweenAtual = Tween.Delay(Mathf.Max(0f, atrasoDialogoClienteFinal), Etapa5_DialogoClienteFinal);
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
        LimparCallbackDialogo();
    }
}