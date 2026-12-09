using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueInput : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [Tooltip("Se vazio, usa o Som Pular Dialogo do AudioManager.")]
    [SerializeField] private AudioClip somPularDialogoCustomizado;

    private void Update()
    {
        bool mouseClicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool spacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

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

    private void TocarSomPular()
    {
        if (AudioManager.Instance == null) return;

        if (somPularDialogoCustomizado != null)
            AudioManager.Instance.TocarSFX(somPularDialogoCustomizado, 0.04f);
        else
            AudioManager.Instance.TocarSomPularDialogo();
    }
}