using System.Collections.Generic;
using UnityEngine;

public class TurnoDiaManager : MonoBehaviour
{
    [Header("Interlúdio Inicial (Tela Preta)")]
    [Tooltip("Se preenchido, toca este diálogo na tela preta antes de abrir a cafeteria.")]
    [SerializeField] private DialogueSequence dialogoInterludio;
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private CameraTransition cameraTransition;
    [SerializeField] private float atrasoInicioInterludio = 0.35f;

    [Header("Fila de Clientes da Cena")]
    [Tooltip("Arraste os clientes da Hierarchy (Malandro Chamado Jorge, Rita Cadillac) na ordem de entrada.")]
    [SerializeField] private List<ClienteMovimento> filaDeClientes = new List<ClienteMovimento>();

    [Header("Configuração de Encontro")]
    [Tooltip("Índice do diálogo na lista de cada cliente (0 = 1º encontro, 1 = 2º encontro).")]
    [SerializeField] private int indiceEncontroAtual = 0;
    [SerializeField] private float intervaloEntreClientes = 1.0f;

    private int indiceClienteAtual = 0;

    private void Awake()
    {
        if (dialogueRunner == null)
        {
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }

        if (cameraTransition == null)
        {
            cameraTransition = FindFirstObjectByType<CameraTransition>();
        }

        if (dialogoInterludio != null)
        {
            if (FadeManager.Instancia != null)
            {
                FadeManager.Instancia.fadeInAutomatico = false;
            }

            // Impede a câmera de ir para a prateleira quando o interlúdio terminar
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
            Invoke(nameof(IniciarInterludio), atrasoInicioInterludio);
        }
        else
        {
            ChamarProximoCliente();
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

        // Libera novamente a câmera para os pedidos reais dos clientes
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

        Invoke(nameof(ChamarProximoCliente), 0.5f);
    }

    private void ChamarProximoCliente()
    {
        if (indiceClienteAtual >= filaDeClientes.Count)
        {
            if (FadeManager.Instancia != null)
            {
                FadeManager.Instancia.TransicaoParaNoite();
            }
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
        Invoke(nameof(ChamarProximoCliente), intervaloEntreClientes);
    }
}