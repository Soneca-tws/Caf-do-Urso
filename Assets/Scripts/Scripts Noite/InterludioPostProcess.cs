using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PrimeTween;

public class InterludioPostProcess : MonoBehaviour
{
    [Header("Referência do Volume (URP)")]
    [SerializeField] private Volume volumeInterludio;

    [Header("Transição do Volume")]
    [SerializeField] private float duracaoEntrada = 0.35f;
    [SerializeField] private float duracaoSaida = 0.25f;

    [Header("Pulso na Aparição da Máscara")]
    [SerializeField] private float intensidadeAberracao = 0.32f;
    [SerializeField] private float duracaoPulsoAberracao = 0.45f;

    private ChromaticAberration chromaticAberration;
    private Tween tweenPesoVolume;
    private Tween tweenAberracao;

    private void Awake()
    {
        if (volumeInterludio != null)
        {
            volumeInterludio.weight = 0f;

            if (volumeInterludio.profile != null)
            {
                volumeInterludio.profile.TryGet(out chromaticAberration);
            }
        }
    }

    private void OnEnable()
    {
        AtivarInterludio(true);
    }

    private void OnDisable()
    {
        PararTweens();

        if (chromaticAberration != null)
            chromaticAberration.intensity.Override(0f);

        if (volumeInterludio != null)
            volumeInterludio.weight = 0f;
    }

    public void AtivarInterludio(bool dispararPulso = true)
    {
        if (volumeInterludio == null) return;

        if (tweenPesoVolume.isAlive) tweenPesoVolume.Stop();

        tweenPesoVolume = Tween.Custom(
            volumeInterludio.weight,
            1f,
            duracaoEntrada,
            valor =>
            {
                if (volumeInterludio != null)
                    volumeInterludio.weight = valor;
            },
            Ease.OutQuad,
            useUnscaledTime: true
        );

        if (dispararPulso)
        {
            PulsarAberracao();
        }
    }

    public void DesativarInterludio()
    {
        if (volumeInterludio == null) return;

        if (tweenPesoVolume.isAlive) tweenPesoVolume.Stop();

        tweenPesoVolume = Tween.Custom(
            volumeInterludio.weight,
            0f,
            duracaoSaida,
            valor =>
            {
                if (volumeInterludio != null)
                    volumeInterludio.weight = valor;
            },
            Ease.InQuad,
            useUnscaledTime: true
        );
    }

    public void PulsarAberracao()
    {
        if (chromaticAberration == null) return;

        if (tweenAberracao.isAlive) tweenAberracao.Stop();

        chromaticAberration.intensity.Override(intensidadeAberracao);

        tweenAberracao = Tween.Custom(
            intensidadeAberracao,
            0f,
            duracaoPulsoAberracao,
            valor =>
            {
                if (chromaticAberration != null)
                    chromaticAberration.intensity.Override(valor);
            },
            Ease.OutCubic,
            useUnscaledTime: true
        );
    }

    private void PararTweens()
    {
        if (tweenPesoVolume.isAlive) tweenPesoVolume.Stop();
        if (tweenAberracao.isAlive) tweenAberracao.Stop();
    }
}