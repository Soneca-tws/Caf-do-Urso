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

    [Header("Áudio (Opcional)")]
    [Tooltip("Se vazio, usa o som do estado 'Andando' no NPCVisualController ou o Som Entrada Cliente do AudioManager.")]
    [SerializeField] private AudioClip somEntradaCustomizado;

    private bool chegouNoBalcao = false;
    private bool indoEmbora = false;
    private bool jaPegouCafe = false;
    private bool somEntradaTocado = false;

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
        somEntradaTocado = false;

        if (visualController == null)
            visualController = GetComponentInChildren<NPCVisualController>(true);

        if (pontoPorta != null)
            transform.position = pontoPorta.position;

        // Prepara a animação de andar sem tocar o som ainda (o som toca quando o movimento começar no Update)
        if (visualController != null)
            visualController.MudarEstado(EstadoNPC.Andando, tocarSom: false);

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
            if (!somEntradaTocado && Time.deltaTime > 0f)
            {
                somEntradaTocado = true;
                DispararSomEntrada();
            }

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

    private void DispararSomEntrada()
    {
        if (somEntradaCustomizado != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSFX(somEntradaCustomizado, 0.04f);
        }
        else if (visualController != null)
        {
            visualController.TocarSomDeEntrada();
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.TocarSomEntradaCliente();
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