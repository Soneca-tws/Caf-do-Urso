using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using PrimeTween;

public class AnimacaoBotaoUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Escalas")]
    [Tooltip("Tamanho ao passar o mouse por cima (ex: 1.08 = 108%).")]
    [SerializeField] private float escalaHover = 1.08f;
    [Tooltip("Tamanho ao pressionar o clique (ex: 0.92 = 92%).")]
    [SerializeField] private float escalaClique = 0.92f;

    [Header("Velocidade (em segundos)")]
    [SerializeField] private float duracaoHover = 0.14f;
    [SerializeField] private float duracaoClique = 0.08f;

    private Vector3 escalaOriginal;
    private Tween tweenEscala;
    private Button botao;
    private bool ponteiroEmCima = false;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        botao = GetComponent<Button>();
    }

    private void OnDisable()
    {
        if (tweenEscala.isAlive) tweenEscala.Stop();
        ponteiroEmCima = false;
        transform.localScale = escalaOriginal;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        ponteiroEmCima = true;
        AnimarEscala(escalaOriginal * escalaHover, duracaoHover, Ease.OutBack);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ponteiroEmCima = false;
        AnimarEscala(escalaOriginal, duracaoHover, Ease.OutQuad);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        AnimarEscala(escalaOriginal * escalaClique, duracaoClique, Ease.OutQuad);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        Vector3 destino = ponteiroEmCima ? escalaOriginal * escalaHover : escalaOriginal;
        Ease curva = ponteiroEmCima ? Ease.OutBack : Ease.OutQuad;
        AnimarEscala(destino, duracaoHover, curva);
    }

    private void AnimarEscala(Vector3 escalaAlvo, float duracao, Ease ease)
    {
        if (tweenEscala.isAlive) tweenEscala.Stop();

        tweenEscala = Tween.Scale(
            transform,
            escalaAlvo,
            Mathf.Max(0.01f, duracao),
            ease,
            useUnscaledTime: true
        );
    }
}