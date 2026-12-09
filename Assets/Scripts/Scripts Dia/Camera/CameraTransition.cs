using UnityEngine;
using System.Collections;

public class CameraTransition : MonoBehaviour
{
    [Header("Configurações da Câmera")]
    public Transform cameraPrincipal; 
    public Transform visaoBalcao;
    public Transform visaoPrateleira;
    public float velocidadeTransicao = 3f;

    [Header("Integração de Diálogo")]
    public DialogueRunner runner; 

    [Header("Áudio (Opcional)")]
    [Tooltip("Se vazio, usa o Som Swoosh Balcao do AudioManager.")]
    [SerializeField] private AudioClip somSwooshBalcaoCustomizado;
    [Tooltip("Se vazio, usa o Som Swoosh Mesa do AudioManager.")]
    [SerializeField] private AudioClip somSwooshMesaCustomizado;

    private Coroutine transicaoAtual;
    private bool travarMovimentoPrateleira = false; 

    private void OnEnable()
    {
        if (runner != null)
        {
            runner.OnDialogueEnded += IrParaPrateleira;
        }
    }

    private void OnDisable()
    {
        if (runner != null)
        {
            runner.OnDialogueEnded -= IrParaPrateleira;
        }
    }

    public void IrParaBalcao()
    {
        if (transicaoAtual != null) StopCoroutine(transicaoAtual);
        TocarSomTransicao(indoParaBalcao: true, visaoBalcao);
        transicaoAtual = StartCoroutine(MoverCamera(visaoBalcao));
    }

    public void IrParaPrateleira()
    {
        if (travarMovimentoPrateleira) return; 

        if (transicaoAtual != null) StopCoroutine(transicaoAtual);
        TocarSomTransicao(indoParaBalcao: false, visaoPrateleira);
        transicaoAtual = StartCoroutine(MoverCamera(visaoPrateleira));
    }

    private void TocarSomTransicao(bool indoParaBalcao, Transform alvo)
    {
        if (cameraPrincipal == null || alvo == null || AudioManager.Instance == null) return;

        // Só toca o swoosh se a câmera realmente precisar se deslocar
        if (Vector3.Distance(cameraPrincipal.position, alvo.position) <= 0.05f &&
            Quaternion.Angle(cameraPrincipal.rotation, alvo.rotation) <= 1f)
        {
            return;
        }

        AudioClip clipCustom = indoParaBalcao ? somSwooshBalcaoCustomizado : somSwooshMesaCustomizado;
        if (clipCustom != null)
            AudioManager.Instance.TocarSFX(clipCustom, 0.04f);
        else
            AudioManager.Instance.TocarSomSwooshCamera(indoParaBalcao);
    }

    public void DefinirTravaPrateleira(bool travar)
    {
        travarMovimentoPrateleira = travar;
    }
    
    public void FinalizarExpediente()
    {
        travarMovimentoPrateleira = true;
    }

    private IEnumerator MoverCamera(Transform alvo)
    {
        while (Vector3.Distance(cameraPrincipal.position, alvo.position) > 0.01f || 
               Quaternion.Angle(cameraPrincipal.rotation, alvo.rotation) > 0.1f)
        {
            cameraPrincipal.position = Vector3.Lerp(cameraPrincipal.position, alvo.position, Time.deltaTime * velocidadeTransicao);
            cameraPrincipal.rotation = Quaternion.Lerp(cameraPrincipal.rotation, alvo.rotation, Time.deltaTime * velocidadeTransicao);
            
            yield return null; 
        }

        cameraPrincipal.position = alvo.position;
        cameraPrincipal.rotation = alvo.rotation;
    }
}