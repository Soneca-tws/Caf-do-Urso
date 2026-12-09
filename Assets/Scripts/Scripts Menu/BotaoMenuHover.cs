using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using PrimeTween;

public class BotaoMenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Referências do Botão")]
    [SerializeField] private Image imagemBotao;

    [Header("Sprites de Estado")]
    [Tooltip("Sprite padrão sem setas (ex: jogo_jogar 1).")]
    [SerializeField] private Sprite spriteNormal;
    [Tooltip("Sprite com cor clara e setas laterais (ex: jogo_jogar 2).")]
    [SerializeField] private Sprite spriteHover;

    [Header("Ajuste de Proporção e Escala")]
    [Tooltip("Mantém a altura do botão fixa e ajusta a largura automaticamente para que as setas laterais não achatem a pílula central.")]
    [SerializeField] private bool manterAlturaAjustarLargura = true;
    [SerializeField] private float escalaHover = 1.03f;
    [SerializeField] private float duracaoEscala = 0.1f;

    private RectTransform rectTransform;
    private Vector3 escalaBase;
    private Tween tweenEscala;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        escalaBase = transform.localScale;

        if (imagemBotao == null)
        {
            imagemBotao = GetComponent<Image>();
        }

        if (spriteNormal == null && imagemBotao != null)
        {
            spriteNormal = imagemBotao.sprite;
        }
    }

    private void OnEnable()
    {
        AplicarEstadoNormal(imediato: true);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (imagemBotao != null && spriteHover != null)
        {
            imagemBotao.sprite = spriteHover;
            AjustarLarguraProporcional(spriteHover);
        }

        if (tweenEscala.isAlive) tweenEscala.Stop();
        tweenEscala = Tween.Scale(transform, escalaBase * escalaHover, duracaoEscala, Ease.OutQuad, useUnscaledTime: true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        AplicarEstadoNormal(imediato: false);
    }

    private void AplicarEstadoNormal(bool imediato)
    {
        if (imagemBotao != null && spriteNormal != null)
        {
            imagemBotao.sprite = spriteNormal;
            AjustarLarguraProporcional(spriteNormal);
        }

        if (tweenEscala.isAlive) tweenEscala.Stop();

        if (imediato)
        {
            transform.localScale = escalaBase;
        }
        else
        {
            tweenEscala = Tween.Scale(transform, escalaBase, duracaoEscala, Ease.OutQuad, useUnscaledTime: true);
        }
    }

    private void AjustarLarguraProporcional(Sprite sprite)
    {
        if (!manterAlturaAjustarLargura || rectTransform == null || sprite == null) return;

        float alturaAtual = rectTransform.rect.height;
        if (alturaAtual <= 0f || sprite.rect.height <= 0f) return;

        float proporcao = sprite.rect.width / sprite.rect.height;
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, alturaAtual * proporcao);
    }

    private void OnDisable()
    {
        AplicarEstadoNormal(imediato: true);
    }
}