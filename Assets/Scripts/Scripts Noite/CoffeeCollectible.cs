using UnityEngine;
using PrimeTween;

public class CoffeeCollectible : MonoBehaviour
{
    [Header("Animação Retrô (PrimeTween)")]
    [Tooltip("Graus por segundo no eixo vertical.")]
    public float rotationSpeed = 90f;
    [Tooltip("Velocidade da flutuação vertical.")]
    public float floatSpeed = 2f;
    [Tooltip("Altura máxima que o item sobe a partir da posição inicial.")]
    public float floatHeight = 0.2f;

    [Header("Configurações do Item")]
    public int coffeeAmount = 1;
    public GameObject collectEffect;
    [Tooltip("Opcional: se vazio, usa Som Pegar Caixa do AudioManager.")]
    public AudioClip somColetarCustomizado;

    private Vector3 startLocalPos;
    private Quaternion startLocalRotation;

    private Tween tweenRotacao;
    private Tween tweenFlutuacao;

    private void Awake()
    {
        startLocalPos = transform.localPosition;
        startLocalRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        transform.localPosition = startLocalPos;
        transform.localRotation = startLocalRotation;

        IniciarAnimacoes();
    }

    private void IniciarAnimacoes()
    {
        PararAnimacoes();

        if (Mathf.Abs(rotationSpeed) > 0.01f)
        {
            float duracaoGiro = 360f / Mathf.Abs(rotationSpeed);
            float anguloFinal = rotationSpeed >= 0f ? 360f : -360f;

            tweenRotacao = Tween.Custom(
                startValue: 0f,
                endValue: anguloFinal,
                duration: duracaoGiro,
                onValueChange: angulo =>
                {
                    transform.localRotation = Quaternion.AngleAxis(angle: angulo, axis: Vector3.up) * startLocalRotation;
                },
                ease: Ease.Linear,
                cycles: -1,
                cycleMode: CycleMode.Restart
            );
        }

        if (floatHeight > 0f && floatSpeed > 0.01f)
        {
            float duracaoSubida = Mathf.PI / floatSpeed;

            tweenFlutuacao = Tween.LocalPositionY(
                target: transform,
                endValue: startLocalPos.y + floatHeight,
                duration: duracaoSubida,
                ease: Ease.InOutSine,
                cycles: -1,
                cycleMode: CycleMode.Yoyo
            );
        }
    }

    private void PararAnimacoes()
    {
        if (tweenRotacao.isAlive) tweenRotacao.Stop();
        if (tweenFlutuacao.isAlive) tweenFlutuacao.Stop();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ColetarCafe();
        }
    }

    private void ColetarCafe()
    {
        if (AudioManager.Instance != null)
        {
            if (somColetarCustomizado != null)
                AudioManager.Instance.TocarSFX(somColetarCustomizado, 0.08f);
            else
                AudioManager.Instance.TocarSomPegarCaixa();
        }

        CoffeeHUDManager hudCafe = CoffeeHUDManager.Instance != null
            ? CoffeeHUDManager.Instance
            : FindAnyObjectByType<CoffeeHUDManager>();

        if (hudCafe != null)
        {
            hudCafe.AdicionarCafe(coffeeAmount);
        }

        if (collectEffect != null)
        {
            Instantiate(collectEffect, transform.position, Quaternion.identity);
        }

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        PararAnimacoes();
    }
}