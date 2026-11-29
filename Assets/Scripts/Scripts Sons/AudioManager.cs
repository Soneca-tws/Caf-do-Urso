using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PrimeTween;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [System.Serializable]
    public struct MusicaPorCena
    {
        [Tooltip("Nome exato da cena no Build Settings (ex: Menu, CafeDoUrso_Dia, CenaShooter).")]
        public string nomeCena;
        [Tooltip("Pode deixar vazio (None) enquanto não tiver a música pronta.")]
        public AudioClip musica;
        [Range(0f, 1f)]
        public float volumeRelativo;
    }

    [Header("Músicas por Cena")]
    [SerializeField] private List<MusicaPorCena> musicasPorCena = new List<MusicaPorCena>();
    [SerializeField] private float duracaoFadeMusica = 0.8f;

    [Header("Biblioteca Rápida de Efeitos (Opcional)")]
    [Tooltip("Arraste aqui quando estiverem prontos; se estiver vazio, nada quebra.")]
    public AudioClip somCliqueBotao;
    public AudioClip somColetarItem;
    public AudioClip somAbrirPorta;
    public AudioClip somDano;

    [Header("Volumes (0 a 1)")]
    [Range(0f, 1f)] [SerializeField] private float volumeGeral = 1f;
    [Range(0f, 1f)] [SerializeField] private float volumeMusica = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float volumeSFX = 1f;

    private AudioSource fonteMusica;
    private AudioSource fonteSFX;

    private Tween tweenFadeMusica;
    private AudioClip musicaAtual;
    private float multiplicadorMusicaAtual = 1f;

    // Mesma chave já usada no MenuController para manter compatibilidade
    private const string PREF_VOLUME_GERAL = "VolumeGeral";
    private const string PREF_VOLUME_MUSICA = "VolumeMusica";
    private const string PREF_VOLUME_SFX = "VolumeSFX";

    public AudioSource FonteMusica => fonteMusica;
    public float VolumeGeral => volumeGeral;
    public float VolumeMusica => volumeMusica;
    public float VolumeSFX => volumeSFX;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ConfigurarFontesDeAudio();
        CarregarVolumesSalvos();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    private void Start()
    {
        // Toca a música da cena inicial assim que o jogo abre
        AplicarMusicaDaCena(SceneManager.GetActiveScene().name);
    }

    private void ConfigurarFontesDeAudio()
    {
        fonteMusica = gameObject.AddComponent<AudioSource>();
        fonteMusica.loop = true;
        fonteMusica.playOnAwake = false;

        fonteSFX = gameObject.AddComponent<AudioSource>();
        fonteSFX.loop = false;
        fonteSFX.playOnAwake = false;
    }

    private void CarregarVolumesSalvos()
    {
        volumeGeral = PlayerPrefs.GetFloat(PREF_VOLUME_GERAL, 1f);
        volumeMusica = PlayerPrefs.GetFloat(PREF_VOLUME_MUSICA, 0.7f);
        volumeSFX = PlayerPrefs.GetFloat(PREF_VOLUME_SFX, 1f);

        AudioListener.volume = volumeGeral;
        AtualizarVolumeFonteMusica();
    }

    // ================= TROCA AUTOMÁTICA DE MÚSICA POR CENA =================
    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        AplicarMusicaDaCena(cena.name);
    }

    public void AplicarMusicaDaCena(string nomeCena)
    {
        for (int i = 0; i < musicasPorCena.Count; i++)
        {
            if (musicasPorCena[i].nomeCena == nomeCena)
            {
                float volRel = musicasPorCena[i].volumeRelativo > 0f ? musicasPorCena[i].volumeRelativo : 1f;
                TocarMusica(musicasPorCena[i].musica, volRel);
                return;
            }
        }
    }

    public void TocarMusica(AudioClip novaMusica, float volumeRelativo = 1f)
    {
        // Se ainda não existe clipe atribuído, apenas encerra suavemente o que estava tocando
        if (novaMusica == null)
        {
            PararMusica();
            return;
        }

        // Se a próxima cena usa a mesma música, continua tocando sem reiniciar do zero
        if (musicaAtual == novaMusica && fonteMusica.isPlaying)
        {
            multiplicadorMusicaAtual = volumeRelativo;
            AnimarVolumeMusica(volumeMusica * multiplicadorMusicaAtual, duracaoFadeMusica * 0.5f);
            return;
        }

        musicaAtual = novaMusica;
        multiplicadorMusicaAtual = volumeRelativo;

        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();

        if (fonteMusica.isPlaying && fonteMusica.volume > 0.01f)
        {
            // Faz fade-out da música anterior, troca a faixa e faz fade-in da nova
            tweenFadeMusica = Tween.Custom(
                startValue: fonteMusica.volume,
                endValue: 0f,
                duration: duracaoFadeMusica * 0.5f,
                onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; }
            ).OnComplete(() =>
            {
                IniciarFaixaComFadeIn(novaMusica);
            });
        }
        else
        {
            IniciarFaixaComFadeIn(novaMusica);
        }
    }

    private void IniciarFaixaComFadeIn(AudioClip clip)
    {
        if (fonteMusica == null || clip == null) return;

        fonteMusica.clip = clip;
        fonteMusica.volume = 0f;
        fonteMusica.Play();

        AnimarVolumeMusica(volumeMusica * multiplicadorMusicaAtual, duracaoFadeMusica * 0.5f);
    }

    public void PararMusica()
    {
        musicaAtual = null;
        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();

        if (fonteMusica == null || !fonteMusica.isPlaying) return;

        tweenFadeMusica = Tween.Custom(
            startValue: fonteMusica.volume,
            endValue: 0f,
            duration: duracaoFadeMusica * 0.5f,
            onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; }
        ).OnComplete(() =>
        {
            if (fonteMusica != null)
            {
                fonteMusica.Stop();
                fonteMusica.clip = null;
            }
        });
    }

    private void AnimarVolumeMusica(float alvo, float duracao)
    {
        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();

        tweenFadeMusica = Tween.Custom(
            startValue: fonteMusica.volume,
            endValue: alvo,
            duration: Mathf.Max(0.05f, duracao),
            onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; }
        );
    }

    // ================= EFEITOS SONOROS (SFX) =================
    public void TocarSFX(AudioClip clip, float variacaoPitch = 0.05f, float volumeEscala = 1f)
    {
        if (clip == null || fonteSFX == null) return;

        fonteSFX.pitch = 1f + Random.Range(-variacaoPitch, variacaoPitch);
        fonteSFX.PlayOneShot(clip, volumeSFX * volumeEscala);
    }

    public void TocarSFXNoLocal(AudioClip clip, Vector3 posicao, float volumeEscala = 1f)
    {
        if (clip == null) return;

        AudioSource.PlayClipAtPoint(clip, posicao, volumeGeral * volumeSFX * volumeEscala);
    }

    // Atalhos prontos para ligar em botões e eventos desde já
    public void TocarSomBotao() => TocarSFX(somCliqueBotao, 0.03f);
    public void TocarSomColeta() => TocarSFX(somColetarItem, 0.08f);
    public void TocarSomPorta() => TocarSFX(somAbrirPorta, 0.05f);
    public void TocarSomDano() => TocarSFX(somDano, 0.08f);

    // ================= CONTROLE DE VOLUMES =================
    public void DefinirVolumeGeral(float valor)
    {
        volumeGeral = Mathf.Clamp01(valor);
        AudioListener.volume = volumeGeral;
        PlayerPrefs.SetFloat(PREF_VOLUME_GERAL, volumeGeral);
        PlayerPrefs.Save();
    }

    public void DefinirVolumeMusica(float valor)
    {
        volumeMusica = Mathf.Clamp01(valor);
        AtualizarVolumeFonteMusica();
        PlayerPrefs.SetFloat(PREF_VOLUME_MUSICA, volumeMusica);
        PlayerPrefs.Save();
    }

    public void DefinirVolumeSFX(float valor)
    {
        volumeSFX = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(PREF_VOLUME_SFX, volumeSFX);
        PlayerPrefs.Save();
    }

    private void AtualizarVolumeFonteMusica()
    {
        if (fonteMusica != null && !tweenFadeMusica.isAlive)
        {
            fonteMusica.volume = volumeMusica * multiplicadorMusicaAtual;
        }
    }

    private void OnDestroy()
    {
        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();
    }
}