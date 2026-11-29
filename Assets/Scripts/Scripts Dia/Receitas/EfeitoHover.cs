using UnityEngine;
using PrimeTween;

public class EfeitoHover : MonoBehaviour
{
    [Header("Configurações do Hover")]
    [Tooltip("Tempo em segundos para completar uma volta de 360 graus.")]
    [SerializeField] private float duracaoGiro = 2.5f;
    [SerializeField] private float aumentoTamanho = 1.1f;
    [SerializeField] private float duracaoTransicao = 0.2f;

    [Header("Animação ao Selecionar")]
    [Tooltip("Intensidade do pulso de escala ao clicar no ingrediente.")]
    [SerializeField] private float forcaPulsoSelecao = 0.22f;
    [Tooltip("Leve inclinação lateral ao clicar em itens fixos (Is Base).")]
    [SerializeField] private float anguloBalancoSelecao = 7f;
    [SerializeField] private float duracaoSelecao = 0.28f;

    private Vector3 escalaOriginal;
    private Quaternion rotacaoOriginal;
    private bool mouseEmCima = false;

    private Tween tweenGiro;
    private Tween tweenEscala;
    private Tween tweenSelecaoEscala;
    private Tween tweenSelecaoRotacao;
    private SelecaoIngrediente selecaoIngrediente;

    private void Start()
    {
        escalaOriginal = transform.localScale;
        rotacaoOriginal = transform.localRotation;
        selecaoIngrediente = GetComponent<SelecaoIngrediente>();
    }

    private void OnMouseEnter()
    {
        mouseEmCima = true;
        PararTweensHover();

        tweenEscala = Tween.Scale(transform, escalaOriginal * aumentoTamanho, duracaoTransicao, Ease.OutBack);

        bool ehBase = selecaoIngrediente != null && selecaoIngrediente.isBase;
        if (!ehBase)
        {
            Vector3 rotacaoAtual = transform.localEulerAngles;
            tweenGiro = Tween.LocalEulerAngles(
                transform,
                rotacaoAtual,
                rotacaoAtual + new Vector3(0f, 360f, 0f),
                duracaoGiro,
                Ease.Linear,
                cycles: -1,
                cycleMode: CycleMode.Restart
            );
        }
    }

    private void OnMouseExit()
    {
        mouseEmCima = false;
        PararTweensHover();

        tweenEscala = Tween.Scale(transform, escalaOriginal, duracaoTransicao, Ease.OutQuad);
        tweenGiro = Tween.LocalRotation(transform, rotacaoOriginal, duracaoTransicao, Ease.OutQuad);
    }

    private void OnMouseDown()
    {
        AnimarSelecao();
    }

    public void AnimarSelecao()
    {
        if (tweenSelecaoEscala.isAlive) tweenSelecaoEscala.Stop();
        if (tweenSelecaoRotacao.isAlive) tweenSelecaoRotacao.Stop();

        // Garante a escala base exata (hover ou normal) antes de aplicar o pulso
        if (tweenEscala.isAlive) tweenEscala.Stop();
        transform.localScale = mouseEmCima ? escalaOriginal * aumentoTamanho : escalaOriginal;

        tweenSelecaoEscala = Tween.PunchScale(
            transform,
            escalaOriginal * forcaPulsoSelecao,
            duracaoSelecao
        );

        // Se o item não estiver girando (ex: máquina de café), dá um leve balanço lateral
        if (!tweenGiro.isAlive)
        {
            tweenSelecaoRotacao = Tween.ShakeLocalRotation(
                transform,
                new Vector3(0f, 0f, anguloBalancoSelecao),
                duracaoSelecao
            );
        }
    }

    private void PararTweensHover()
    {
        if (tweenGiro.isAlive) tweenGiro.Stop();
        if (tweenEscala.isAlive) tweenEscala.Stop();
    }

    private void PararTodosTweens()
    {
        PararTweensHover();
        if (tweenSelecaoEscala.isAlive) tweenSelecaoEscala.Stop();
        if (tweenSelecaoRotacao.isAlive) tweenSelecaoRotacao.Stop();
    }

    private void OnDisable()
    {
        mouseEmCima = false;
        PararTodosTweens();
    }
}