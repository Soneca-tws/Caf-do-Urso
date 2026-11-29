using UnityEngine;
using PrimeTween;

public class SelecaoIngrediente : MonoBehaviour
{
    [Header("Configurações")]
    public string nomeIngrediente;
    public bool isBase;

    [Header("Feedback de Seleção")]
    [Tooltip("Altura que o objeto sobe ao ser selecionado (valores entre 0.08 e 0.15 ficam bem próximos da prateleira).")]
    public float alturaSelecionado = 0.12f;
    [SerializeField] private float duracaoMovimento = 0.22f;

    [Header("Flutuação Enquanto Selecionado")]
    [SerializeField] private float amplitudeFlutuacao = 0.02f;
    [SerializeField] private float duracaoFlutuacao = 0.85f;

    [Header("Inspeção")]
    [TextArea(2, 4)]
    public string descricaoIngrediente;

    private bool selecionado = false;
    private Vector3 posicaoOriginal;
    private Tween tweenPosicao;
    private Tween tweenFlutuacao;
    private EfeitoHover efeitoHover;

    private void Start()
    {
        posicaoOriginal = transform.localPosition;
        efeitoHover = GetComponent<EfeitoHover>();
    }

    private void OnMouseDown()
    {
        ToggleSelecao();
    }

    private void ToggleSelecao()
    {
        if (!selecionado)
        {
            if (!ReceitaManager.Instancia.TentarAdicionar(nomeIngrediente, this))
                return;

            selecionado = true;

            if (efeitoHover != null)
            {
                efeitoHover.AnimarSelecao();
            }

            PararTweens();
            float alturaAlvo = posicaoOriginal.y + alturaSelecionado;

            tweenPosicao = Tween.LocalPositionY(
                transform,
                alturaAlvo,
                duracaoMovimento,
                Ease.OutBack
            ).OnComplete(() =>
            {
                if (selecionado)
                {
                    IniciarFlutuacaoSelecionado(alturaAlvo);
                }
            });
        }
        else
        {
            ReceitaManager.Instancia.Remover(nomeIngrediente, this);
            ResetarVisual();
        }
    }

    private void IniciarFlutuacaoSelecionado(float alturaBase)
    {
        if (tweenFlutuacao.isAlive) tweenFlutuacao.Stop();

        tweenFlutuacao = Tween.LocalPositionY(
            transform,
            alturaBase - amplitudeFlutuacao,
            alturaBase + amplitudeFlutuacao,
            duracaoFlutuacao,
            Ease.InOutSine,
            cycles: -1,
            cycleMode: CycleMode.Yoyo
        );
    }

    // Chamado ao clicar novamente para desmarcar ou quando o ReceitaManager finaliza o pedido
    public void ResetarVisual()
    {
        selecionado = false;
        PararTweens();

        tweenPosicao = Tween.LocalPosition(
            transform,
            posicaoOriginal,
            duracaoMovimento,
            Ease.OutQuad
        );
    }

    private void PararTweens()
    {
        if (tweenPosicao.isAlive) tweenPosicao.Stop();
        if (tweenFlutuacao.isAlive) tweenFlutuacao.Stop();
    }

    private void OnDisable()
    {
        PararTweens();
    }

    private void OnMouseEnter()
    {
        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.MostrarInspecao(nomeIngrediente, descricaoIngrediente);
        }
    }

    private void OnMouseExit()
    {
        if (DialogueView.Instancia != null)
        {
            DialogueView.Instancia.OcultarInspecao();
        }
    }
}