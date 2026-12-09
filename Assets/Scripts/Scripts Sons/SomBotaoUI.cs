using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class SomBotaoUI : MonoBehaviour, IPointerEnterHandler
{
    public enum TipoSomClique
    {
        Confirmar,
        Voltar
    }

    [Header("Configuração de Som")]
    [Tooltip("Use 'Voltar' nos botões de fechar (X) ou cancelar.")]
    public TipoSomClique tipoClique = TipoSomClique.Confirmar;

    [Tooltip("Toca um som sutil ao passar o mouse por cima do botão.")]
    public bool tocarSomHover = true;

    [Header("Clipes Personalizados (Opcional)")]
    [Tooltip("Deixe vazio (None) para usar o som padrão configurado no AudioManager.")]
    public AudioClip clipCliqueCustomizado;
    public AudioClip clipHoverCustomizado;

    private Button botao;

    private void Awake()
    {
        botao = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (botao != null)
        {
            botao.onClick.RemoveListener(AoClicar);
            botao.onClick.AddListener(AoClicar);
        }
    }

    private void OnDisable()
    {
        if (botao != null)
        {
            botao.onClick.RemoveListener(AoClicar);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!tocarSomHover) return;
        if (botao != null && !botao.IsInteractable()) return;
        if (AudioManager.Instance == null) return;

        if (clipHoverCustomizado != null)
            AudioManager.Instance.TocarSFX(clipHoverCustomizado, 0.04f, 0.8f);
        else
            AudioManager.Instance.TocarSomHover();
    }

    private void AoClicar()
    {
        if (AudioManager.Instance == null) return;

        if (clipCliqueCustomizado != null)
        {
            AudioManager.Instance.TocarSFX(clipCliqueCustomizado, 0.03f);
            return;
        }

        if (tipoClique == TipoSomClique.Voltar)
            AudioManager.Instance.TocarSomVoltar();
        else
            AudioManager.Instance.TocarSomBotao();
    }
}