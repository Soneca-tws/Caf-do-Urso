using System;
using UnityEngine;

public class ClienteMovimento : MonoBehaviour
{
    public event Action<ClienteMovimento> OnClienteSaiu;

    [Header("Caminho do Cliente (Opcional - busca automático por nome)")]
    public Transform pontoPorta;
    public Transform pontoBalcao;
    public float velocidade = 3f;

    [Header("Interação e Visual (Opcional - busca automático)")]
    public DialogueTrigger gatilhoDialogo;
    public DialogueRunner runner;
    public NPCVisualController visualController;

    private bool chegouNoBalcao = false;
    private bool indoEmbora = false;
    private bool jaPegouCafe = false;

    private void Awake()
    {
        if (visualController == null)
            visualController = GetComponentInChildren<NPCVisualController>(true);

        if (gatilhoDialogo == null)
            gatilhoDialogo = GetComponent<DialogueTrigger>();

        if (runner == null)
            runner = FindAnyObjectByType<DialogueRunner>();

        if (pontoPorta == null)
        {
            GameObject objPorta = GameObject.Find("Ponto_Porta");
            if (objPorta != null) pontoPorta = objPorta.transform;
        }

        if (pontoBalcao == null)
        {
            GameObject objBalcao = GameObject.Find("Ponto_Balcao");
            if (objBalcao != null) pontoBalcao = objBalcao.transform;
        }
    }

    private void OnEnable()
    {
        chegouNoBalcao = false;
        indoEmbora = false;
        jaPegouCafe = false;

        if (visualController == null)
            visualController = GetComponentInChildren<NPCVisualController>(true);

        if (pontoPorta != null)
            transform.position = pontoPorta.position;

        if (visualController != null)
            visualController.MudarEstado(EstadoNPC.Andando);

        if (runner != null)
            runner.OnDialogueEnded += IniciarSaida;
    }

    private void OnDisable()
    {
        if (runner != null)
            runner.OnDialogueEnded -= IniciarSaida;
    }

    private void Update()
    {
        if (!chegouNoBalcao && !indoEmbora && pontoBalcao != null)
        {
            transform.position = Vector3.MoveTowards(transform.position, pontoBalcao.position, velocidade * Time.deltaTime);

            if (Vector3.Distance(transform.position, pontoBalcao.position) < 0.5f)
            {
                chegouNoBalcao = true;

                // Para o balanço de caminhada ao encostar no balcão (a 1ª fala do diálogo sobrescreve se tiver outra emoção)
                if (visualController != null)
                    visualController.MudarEstado(EstadoNPC.Falando);

                // Libera a câmera para ir até a prateleira assim que o pedido terminar
                CameraTransition camera = FindAnyObjectByType<CameraTransition>();
                if (camera != null)
                {
                    camera.DefinirTravaPrateleira(false);
                }

                if (gatilhoDialogo != null)
                    gatilhoDialogo.IniciarConversa();
            }
        }
        else if (indoEmbora && pontoPorta != null)
        {
            transform.position = Vector3.MoveTowards(transform.position, pontoPorta.position, velocidade * Time.deltaTime);

            if (Vector3.Distance(transform.position, pontoPorta.position) < 0.5f)
            {
                if (OnClienteSaiu != null)
                {
                    OnClienteSaiu.Invoke(this);
                }
                else if (FadeManager.Instancia != null)
                {
                    FadeManager.Instancia.TransicaoParaNoite();
                }

                gameObject.SetActive(false);
            }
        }
    }

    public void ReceberCafe()
    {
        jaPegouCafe = true;

        if (visualController != null)
        {
            visualController.MudarEstado(EstadoNPC.Experimentando);
        }

        // Mantém a câmera no balcão durante a reação e despedida do cliente
        CameraTransition camera = FindAnyObjectByType<CameraTransition>();
        if (camera != null)
        {
            camera.FinalizarExpediente();
        }
    }

    public void IniciarSaida()
    {
        if (jaPegouCafe)
        {
            indoEmbora = true;

            if (visualController != null)
            {
                visualController.MudarEstado(EstadoNPC.Saindo);
            }
        }
    }
}