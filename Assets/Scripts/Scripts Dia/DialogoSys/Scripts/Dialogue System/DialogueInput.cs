using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueInput : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [Tooltip("Se vazio, usa o Som Pular Dialogo do AudioManager.")]
    [SerializeField] private AudioClip somPularDialogoCustomizado;

    private readonly List<RaycastResult> resultadosRaycastUI = new List<RaycastResult>();

    private void Update()
    {
        // Bloqueia qualquer input de diálogo enquanto o jogo estiver pausado
        if (PauseManager.EstaPausado || Time.timeScale <= 0f) return;

        bool mouseClicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool spacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        // Evita pular diálogo ao clicar em botões/sliders da HUD (ex: botão de Pausa)
        if (mouseClicked && ClicouEmControleInterativoUI())
        {
            mouseClicked = false;
        }

        if (mouseClicked || spacePressed)
        {
            // Se o texto ainda está aparecendo letra por letra, completa primeiro
            if (DialogueView.Instancia != null && DialogueView.Instancia.TentarCompletarDigitacao())
            {
                TocarSomPular();
                return;
            }

            if (runner != null && runner.IsPlaying)
            {
                TocarSomPular();
                runner.AdvanceDialogue();
            }
        }
    }

    private bool ClicouEmControleInterativoUI()
    {
        if (EventSystem.current == null || Mouse.current == null) return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };

        resultadosRaycastUI.Clear();
        EventSystem.current.RaycastAll(pointerData, resultadosRaycastUI);

        for (int i = 0; i < resultadosRaycastUI.Count; i++)
        {
            Selectable controle = resultadosRaycastUI[i].gameObject.GetComponentInParent<Selectable>();
            if (controle != null && controle.IsInteractable())
            {
                return true;
            }
        }

        return false;
    }

    private void TocarSomPular()
    {
        if (AudioManager.Instance == null) return;

        if (somPularDialogoCustomizado != null)
            AudioManager.Instance.TocarSFX(somPularDialogoCustomizado, 0.04f);
        else
            AudioManager.Instance.TocarSomPularDialogo();
    }
}