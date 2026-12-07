using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using PrimeTween;

public class SlowMotionManager : MonoBehaviour
{
    [Header("Configurações de Tempo")]
    [Tooltip("O quão lento o jogo vai ficar. 0.2 = 20% da velocidade normal.")]
    public float slowTimeScale = 0.2f; 
    
    [Tooltip("Duração do poder em segundos (tempo real).")]
    public float duration = 3f; 

    [Header("Pós-Processamento (URP)")]
    [Tooltip("Global Volume exclusivo dos efeitos de câmera lenta (deve iniciar com Weight 0).")]
    public Volume volumeSlowMo;

    [Tooltip("Tempo em segundos (tempo real) para o efeito visual e o áudio entrarem e saírem.")]
    public float duracaoTransicaoVisual = 0.15f;

    [Header("Áudio em Câmera Lenta")]
    [Tooltip("Velocidade/tom da música durante a câmera lenta (0.6 = 60% da velocidade).")]
    [Range(0.2f, 1f)] public float pitchMusicaSlowMo = 0.6f;

    [Tooltip("Velocidade/tom dos efeitos sonoros durante a câmera lenta (0.5 = 50% da velocidade).")]
    [Range(0.2f, 1f)] public float pitchSFXSlowMo = 0.5f;
    
    private bool isSlowMo = false;
    private float timer;
    private float defaultFixedDeltaTime;
    private Tween tweenVolume;

    private void Awake()
    {
        // Salva o valor original da física da Unity (geralmente 0.02)
        defaultFixedDeltaTime = Time.fixedDeltaTime;

        if (volumeSlowMo != null)
        {
            volumeSlowMo.weight = 0f;
        }
    }

    private void Update()
    {
        // Verifica se apertou F e se já não está em câmera lenta
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && !isSlowMo)
        {
            StartSlowMotion();
        }

        // Controla o tempo para voltar ao normal
        if (isSlowMo)
        {
            // IMPORTANTE: Usamos unscaledDeltaTime porque o deltaTime normal está em câmera lenta!
            timer -= Time.unscaledDeltaTime;
            
            if (timer <= 0)
            {
                StopSlowMotion();
            }
        }
    }

    private void StartSlowMotion()
    {
        isSlowMo = true;
        timer = duration;
        
        // Deixa o jogo em câmera lenta
        Time.timeScale = slowTimeScale;
        
        // Ajusta a atualização da física para o jogo não ficar "gaguejando" (travando) no slow motion
        Time.fixedDeltaTime = defaultFixedDeltaTime * Time.timeScale;

        AnimarVolume(1f);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirSlowMotion(true, pitchMusicaSlowMo, pitchSFXSlowMo, duracaoTransicaoVisual);
        }
        
        Debug.Log("Câmera Lenta ATIVADA!");
    }

    private void StopSlowMotion()
    {
        isSlowMo = false;
        
        // Volta o tempo ao normal
        Time.timeScale = 1f;
        if (defaultFixedDeltaTime > 0f)
        {
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }

        AnimarVolume(0f);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirSlowMotion(false, 1f, 1f, duracaoTransicaoVisual);
        }
        
        Debug.Log("Tempo NORMAL!");
    }

    private void AnimarVolume(float pesoAlvo)
    {
        if (volumeSlowMo == null) return;

        if (tweenVolume.isAlive) tweenVolume.Stop();

        tweenVolume = Tween.Custom(
            volumeSlowMo.weight,
            pesoAlvo,
            duracaoTransicaoVisual,
            valor =>
            {
                if (volumeSlowMo != null)
                {
                    volumeSlowMo.weight = valor;
                }
            },
            Ease.OutQuad,
            useUnscaledTime: true
        );
    }

    private void OnDisable()
    {
        if (tweenVolume.isAlive) tweenVolume.Stop();

        if (volumeSlowMo != null)
        {
            volumeSlowMo.weight = 0f;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.DefinirSlowMotion(false, 1f, 1f, 0f);
        }

        if (isSlowMo)
        {
            isSlowMo = false;
            Time.timeScale = 1f;
            if (defaultFixedDeltaTime > 0f)
            {
                Time.fixedDeltaTime = defaultFixedDeltaTime;
            }
        }
    }
}