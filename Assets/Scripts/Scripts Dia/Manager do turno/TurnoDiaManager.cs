using System.Collections.Generic;
using UnityEngine;
using PrimeTween;

public class TurnoDiaManager : MonoBehaviour
{
    [Header("Interlúdio Inicial (Tela Preta)")]
    [Tooltip("Se preenchido, toca este diálogo na tela preta antes de abrir a cafeteria.")]
    [SerializeField] private DialogueSequence dialogoInterludio;
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private CameraTransition cameraTransition;
    [SerializeField] private float atrasoInicioInterludio = 0.35f;
    [Tooltip("Segundos na tela preta antes da imagem começar a piscar no início do dia.")]
    [SerializeField] private float atrasoImagemInterludioInicial = 4.0f;
    [Tooltip("Tempo de espera (em segundos) após o fim do interlúdio e abertura da cena antes do 1º cliente entrar.")]
    [SerializeField] private float atrasoPrimeiroCliente = 2.0f;

    [Header("Interlúdio Final (Fim do Dia)")]
    [Tooltip("Se preenchido, escurece a tela e toca este diálogo após o último cliente sair, antes de ir para a noite.")]
    [SerializeField] private DialogueSequence dialogoInterludioFinal;
    [Tooltip("Tempo de espera (em segundos) após a saída do último cliente antes de iniciar o encerramento.")]
    [SerializeField] private float atrasoInicioInterludioFinal = 1.0f;

    [Header("Fila de Clientes da Cena")]
    [Tooltip("Arraste os clientes da Hierarchy (Malandro Chamado Jorge, Rita Cadillac) na ordem de entrada.")]
    [SerializeField] private List<ClienteMovimento> filaDeClientes = new List<ClienteMovimento>();

    [Header("Configuração de Encontro")]
    [Tooltip("Índice do diálogo na lista de cada cliente (0 = 1º encontro, 1 = 2º encontro).")]
    [SerializeField] private int indiceEncontroAtual = 0;
    [Tooltip("Tempo de espera (em segundos) entre a saída de um cliente e a entrada do próximo.")]
    [SerializeField] private float intervaloEntreClientes = 2.5f;

    private int indiceClienteAtual = 0;
    private Tween tweenEspera;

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

        if (dialogoInterludio != null)
        {
            if (FadeManager.Instancia != null)
            {
                FadeManager.Instancia.fadeInAutomatico = false;
            }

            if (cameraTransition != null)
            {
                cameraTransition.DefinirTravaPrateleira(true);
            }
        }
    }

    private void Start()
    {
        for (int i = 0; i < filaDeClientes.Count; i++)
        {
            if (filaDeClientes[i] != null)
            {
                filaDeClientes[i].gameObject.SetActive(false);
            }
        }

        if (dialogoInterludio != null && dialogueRunner != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TocarMusicaInterludioInicio();
            }

            if (FadeManager.Instancia != null)
            {
                FadeManager.Instancia.IniciarImagemInterludio(atrasoImagemInterludioInicial);
            }

            tweenEspera = Tween.Delay(Mathf.Max(0f, atrasoInicioInterludio), IniciarInterludio);
        }
        else
        {
            tweenEspera = Tween.Delay(Mathf.Max(0f, atrasoPrimeiroCliente), ChamarProximoCliente);
        }
    }

    private void IniciarInterludio()
    {
        dialogueRunner.OnDialogueEnded += AoTerminarInterludio;
        dialogueRunner.StartDialogue(dialogoInterludio);
    }

    private void AoTerminarInterludio()
    {
        dialogueRunner.OnDialogueEnded -= AoTerminarInterludio;

        if (cameraTransition != null)
        {
            cameraTransition.DefinirTravaPrateleira(false);
        }

        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.ForcarFechamento();
        }

        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.RevelarCena();
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.RetomarMusicaDaCenaAtual();
        }

        tweenEspera.Stop();
        tweenEspera = Tween.Delay(Mathf.Max(0f, atrasoPrimeiroCliente), ChamarProximoCliente);
    }

    private void ChamarProximoCliente()
    {
        if (indiceClienteAtual >= filaDeClientes.Count)
        {
            EncerrarAtendimentoDoDia();
            return;
        }

        ClienteMovimento clienteAtual = filaDeClientes[indiceClienteAtual];
        if (clienteAtual == null)
        {
            indiceClienteAtual++;
            ChamarProximoCliente();
            return;
        }

        DialogueTrigger trigger = clienteAtual.GetComponent<DialogueTrigger>();
        if (trigger != null)
        {
            trigger.DefinirDialogoAtual(indiceEncontroAtual);
        }

        clienteAtual.OnClienteSaiu += AoClienteSair;
        clienteAtual.gameObject.SetActive(true);
    }

    private void AoClienteSair(ClienteMovimento cliente)
    {
        cliente.OnClienteSaiu -= AoClienteSair;
        cliente.gameObject.SetActive(false);

        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.ForcarFechamento();
        }

        indiceClienteAtual++;

        if (indiceClienteAtual >= filaDeClientes.Count)
        {
            EncerrarAtendimentoDoDia();
            return;
        }

        tweenEspera.Stop();
        tweenEspera = Tween.Delay(Mathf.Max(0f, intervaloEntreClientes), ChamarProximoCliente);
    }

    private void EncerrarAtendimentoDoDia()
    {
        // Se existir FimDeTurno na cena (Dia 2), o próprio FimDeTurno controla a música final
        FimDeTurno fimDeTurno = FindAnyObjectByType<FimDeTurno>();
        if (fimDeTurno != null)
        {
            fimDeTurno.IniciarFimDeTurno();
            return;
        }

        if (dialogoInterludioFinal != null && dialogueRunner != null)
        {
            if (cameraTransition != null)
            {
                cameraTransition.DefinirTravaPrateleira(true);
            }

            tweenEspera.Stop();
            tweenEspera = Tween.Delay(Mathf.Max(0f, atrasoInicioInterludioFinal), () =>
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.TocarMusicaInterludioFim();
                }

                if (FadeManager.Instancia != null)
                {
                    FadeManager.Instancia.EscurecerCena(IniciarInterludioFinal);
                }
                else
                {
                    IniciarInterludioFinal();
                }
            });
        }
        else
        {
            FinalizarTurnoParaNoite();
        }
    }

    private void IniciarInterludioFinal()
    {
        if (FadeManager.Instancia != null)
        {
            // Inicia a imagem imediatamente (0 segundos de atraso) no final do turno
            FadeManager.Instancia.IniciarImagemInterludio(0f);
        }

        dialogueRunner.OnDialogueEnded += AoTerminarInterludioFinal;
        dialogueRunner.StartDialogue(dialogoInterludioFinal);
    }

    private void AoTerminarInterludioFinal()
    {
        dialogueRunner.OnDialogueEnded -= AoTerminarInterludioFinal;

        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.ForcarFechamento();
        }

        FinalizarTurnoParaNoite();
    }

    private void FinalizarTurnoParaNoite()
    {
        if (FadeManager.Instancia != null)
        {
            FadeManager.Instancia.TransicaoParaNoite();
        }
    }

    private void OnDestroy()
    {
        tweenEspera.Stop();

        if (dialogueRunner != null)
        {
            dialogueRunner.OnDialogueEnded -= AoTerminarInterludio;
            dialogueRunner.OnDialogueEnded -= AoTerminarInterludioFinal;
        }
    }
}