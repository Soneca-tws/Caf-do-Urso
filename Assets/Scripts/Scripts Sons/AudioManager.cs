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

    [Header("Músicas de Interlúdios e Momento Final")]
    [Tooltip("Música tocada nos interlúdios de início de dia.")]
    public AudioClip musicaInterludioInicioDia;
    [Tooltip("Música tocada nos interlúdios de fim de dia.")]
    public AudioClip musicaInterludioFimDia;
    [Tooltip("Música tocada no momento final / encerramento do jogo.")]
    public AudioClip musicaMomentoFinal;

    [Header("Sons de Interface (UI)")]
    public AudioClip somCliqueBotao;
    public AudioClip somHoverBotao;
    public AudioClip somVoltarBotao;

    [Header("Sons da Cafeteria")]
    [Tooltip("Som padrão quando um cliente entra na cafeteria (ex: sininho da porta ou passos).")]
    public AudioClip somEntradaCliente;
    [Tooltip("Som ao passar o mouse em cima de um ingrediente/item.")]
    public AudioClip somHoverItem;
    [Tooltip("Som ao selecionar um ingrediente.")]
    public AudioClip somSelecionarItem;
    [Tooltip("Som ao desmarcar/cancelar um ingrediente selecionado.")]
    public AudioClip somCancelarItem;
    [Tooltip("Som de swoosh quando a câmera vai para o balcão.")]
    public AudioClip somSwooshBalcao;
    [Tooltip("Som de swoosh quando a câmera vai do balcão para a mesa/prateleira.")]
    public AudioClip somSwooshMesa;
    [Tooltip("Som ao avançar ou pular a digitação do diálogo.")]
    public AudioClip somPularDialogo;

    [Header("Sons da Noite / Shooter")]
    [Tooltip("Som de sirene tocado em loop ao fundo durante a cena do shooter.")]
    public AudioClip somSireneAmbiente;
    [Tooltip("Nome exato da cena onde a sirene toca automaticamente em loop.")]
    public string nomeCenaSirene = "CenaShooter";
    [Tooltip("Som de disparo da arma do protagonista.")]
    public AudioClip somTiroProtagonista;
    [Tooltip("Som ao recarregar a arma do protagonista.")]
    public AudioClip somRecarregarArma;
    [Tooltip("Som de disparo dos inimigos (toca em 3D na posição do inimigo).")]
    public AudioClip somTiroInimigo;
    [Tooltip("Som quando um inimigo morre (toca em 3D na posição do inimigo).")]
    public AudioClip somMorteInimigo;
    [Tooltip("Som quando um tiro ou golpe acerta a máquina/gerador.")]
    public AudioClip somTiroAcertandoMaquina;
    [Tooltip("Som quando a máquina/gerador quebra por completo.")]
    public AudioClip somMaquinaQuebrando;
    [Tooltip("Variação 1 do som do bastão cortando o ar ao atacar.")]
    public AudioClip somBastaoNoAr;
    [Tooltip("Variação 2 do som do bastão cortando o ar ao atacar.")]
    public AudioClip somBastaoNoAr2;
    [Tooltip("Som quando o bastão acerta um inimigo.")]
    public AudioClip somBastaoNoInimigo;
    [Tooltip("Som metálico/parry quando o bastão reflete o tiro do inimigo.")]
    public AudioClip somBastaoRefletindoTiro;
    [Tooltip("Som ao deslizar (slide com Ctrl).")]
    public AudioClip somDeslizar;
    [Tooltip("Variação 1 do som de passo ao correr/andar no chão.")]
    public AudioClip somPassoCorrer;
    [Tooltip("Variação 2 do som de passo ao correr/andar no chão.")]
    public AudioClip somPassoCorrer2;
    [Tooltip("Som ao pegar/coletar uma caixa de café.")]
    public AudioClip somPegarCaixa;
    [Tooltip("Som de impacto cada vez que um texto vermelho aparece na intro da noite.")]
    public AudioClip somImpactoTextoIntro;

    [Header("Biblioteca Rápida de Efeitos (Opcional)")]
    [Tooltip("Arraste aqui quando estiverem prontos; se estiver vazio, nada quebra.")]
    public AudioClip somColetarItem;
    public AudioClip somAbrirPorta;
    public AudioClip somDano;

    [Header("Volumes (0 a 1)")]
    [Range(0f, 1f)] [SerializeField] private float volumeGeral = 1f;
    [Range(0f, 1f)] [SerializeField] private float volumeMusica = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float volumeSFX = 1f;

    private AudioSource fonteMusica;
    private AudioSource fonteSFX;
    private AudioSource fonteSirene;

    private Tween tweenFadeMusica;
    private Tween tweenFadeSirene;
    private Tween tweenPitchSlowMo;
    private AudioClip musicaAtual;
    private float multiplicadorMusicaAtual = 1f;
    private float multiplicadorPitchSFX = 1f;
    private float ultimoPitchBaseSFX = 1f;
    private bool musicaDefinidaManualmente = false;

    private readonly Dictionary<AudioSource, float> pitchesOriginaisCena = new Dictionary<AudioSource, float>();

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
        string cenaInicial = SceneManager.GetActiveScene().name;

        if (!musicaDefinidaManualmente)
        {
            AplicarMusicaDaCena(cenaInicial);
        }

        AtualizarSireneDaCena(cenaInicial);
    }

    private void ConfigurarFontesDeAudio()
    {
        fonteMusica = gameObject.AddComponent<AudioSource>();
        fonteMusica.loop = true;
        fonteMusica.playOnAwake = false;

        fonteSFX = gameObject.AddComponent<AudioSource>();
        fonteSFX.loop = false;
        fonteSFX.playOnAwake = false;

        fonteSirene = gameObject.AddComponent<AudioSource>();
        fonteSirene.loop = true;
        fonteSirene.playOnAwake = false;
    }

    private void CarregarVolumesSalvos()
    {
        volumeGeral = PlayerPrefs.GetFloat(PREF_VOLUME_GERAL, 1f);
        volumeMusica = PlayerPrefs.GetFloat(PREF_VOLUME_MUSICA, 0.7f);
        volumeSFX = PlayerPrefs.GetFloat(PREF_VOLUME_SFX, 1f);

        AudioListener.volume = volumeGeral;
        AtualizarVolumeFonteMusica();
    }

    // ================= TROCA AUTOMÁTICA DE MÚSICA E AMBIENTE POR CENA =================
    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        pitchesOriginaisCena.Clear();
        musicaDefinidaManualmente = false;
        AplicarMusicaDaCena(cena.name);
        AtualizarSireneDaCena(cena.name);
    }

    public void AplicarMusicaDaCena(string nomeCena)
    {
        if (string.IsNullOrEmpty(nomeCena)) return;
        string cenaLimpa = nomeCena.Trim();

        for (int i = 0; i < musicasPorCena.Count; i++)
        {
            if (!string.IsNullOrEmpty(musicasPorCena[i].nomeCena) &&
                musicasPorCena[i].nomeCena.Trim() == cenaLimpa)
            {
                float volRel = musicasPorCena[i].volumeRelativo > 0f ? musicasPorCena[i].volumeRelativo : 1f;
                TocarMusica(musicasPorCena[i].musica, volRel, true);
                return;
            }
        }
    }

    private void AtualizarSireneDaCena(string nomeCena)
    {
        if (!string.IsNullOrEmpty(nomeCena) &&
            !string.IsNullOrEmpty(nomeCenaSirene) &&
            nomeCena.Trim() == nomeCenaSirene.Trim() &&
            somSireneAmbiente != null)
        {
            IniciarSirene();
        }
        else
        {
            PararSirene();
        }
    }

    public void IniciarSirene(AudioClip clipEspecifico = null)
    {
        AudioClip clip = clipEspecifico != null ? clipEspecifico : somSireneAmbiente;
        if (fonteSirene == null || clip == null) return;

        if (tweenFadeSirene.isAlive) tweenFadeSirene.Stop();

        if (fonteSirene.clip != clip || !fonteSirene.isPlaying)
        {
            fonteSirene.clip = clip;
            fonteSirene.loop = true;
            fonteSirene.volume = 0f;
            fonteSirene.Play();
        }

        tweenFadeSirene = Tween.Custom(
            startValue: fonteSirene.volume,
            endValue: volumeSFX,
            duration: 1.2f,
            onValueChange: v => { if (fonteSirene != null) fonteSirene.volume = v; },
            Ease.OutQuad,
            useUnscaledTime: true
        );
    }

    public void PararSirene(float duracaoCustomizada = 0.6f)
    {
        if (tweenFadeSirene.isAlive) tweenFadeSirene.Stop();

        if (fonteSirene == null || !fonteSirene.isPlaying) return;

        tweenFadeSirene = Tween.Custom(
            startValue: fonteSirene.volume,
            endValue: 0f,
            duration: Mathf.Max(0.05f, duracaoCustomizada),
            onValueChange: v => { if (fonteSirene != null) fonteSirene.volume = v; },
            Ease.InQuad,
            useUnscaledTime: true
        ).OnComplete(() =>
        {
            if (fonteSirene != null)
            {
                fonteSirene.Stop();
                fonteSirene.clip = null;
            }
        });
    }

    public void TocarMusica(AudioClip novaMusica, float volumeRelativo = 1f, bool loop = true)
    {
        musicaDefinidaManualmente = true;

        if (novaMusica == null)
        {
            PararMusica();
            return;
        }

        if (fonteMusica.clip == novaMusica && musicaAtual == novaMusica && fonteMusica.isPlaying)
        {
            fonteMusica.loop = loop;
            multiplicadorMusicaAtual = volumeRelativo;
            AnimarVolumeMusica(volumeMusica * multiplicadorMusicaAtual, duracaoFadeMusica * 0.5f);
            return;
        }

        if (musicaAtual == novaMusica && tweenFadeMusica.isAlive)
        {
            multiplicadorMusicaAtual = volumeRelativo;
            return;
        }

        musicaAtual = novaMusica;
        multiplicadorMusicaAtual = volumeRelativo;

        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();

        if (fonteMusica.isPlaying && fonteMusica.volume > 0.01f)
        {
            tweenFadeMusica = Tween.Custom(
                startValue: fonteMusica.volume,
                endValue: 0f,
                duration: duracaoFadeMusica * 0.5f,
                onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; },
                useUnscaledTime: true
            ).OnComplete(() =>
            {
                IniciarFaixaComFadeIn(novaMusica, loop);
            });
        }
        else
        {
            IniciarFaixaComFadeIn(novaMusica, loop);
        }
    }

    private void IniciarFaixaComFadeIn(AudioClip clip, bool loop)
    {
        if (fonteMusica == null || clip == null) return;

        fonteMusica.clip = clip;
        fonteMusica.loop = loop;
        fonteMusica.volume = 0f;
        fonteMusica.Play();

        AnimarVolumeMusica(volumeMusica * multiplicadorMusicaAtual, duracaoFadeMusica * 0.5f);
    }

    public void PararMusica(float? duracaoCustomizada = null)
    {
        musicaAtual = null;
        if (tweenFadeMusica.isAlive) tweenFadeMusica.Stop();

        if (fonteMusica == null || !fonteMusica.isPlaying) return;

        float duracao = duracaoCustomizada ?? (duracaoFadeMusica * 0.5f);

        tweenFadeMusica = Tween.Custom(
            startValue: fonteMusica.volume,
            endValue: 0f,
            duration: Mathf.Max(0.05f, duracao),
            onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; },
            useUnscaledTime: true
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
            onValueChange: v => { if (fonteMusica != null) fonteMusica.volume = v; },
            useUnscaledTime: true
        );
    }

    // ================= INTERLÚDIOS E MOMENTO FINAL =================
    public void TocarMusicaInterludioInicio(AudioClip clipEspecifico = null, float volumeRelativo = 1f)
    {
        AudioClip clip = clipEspecifico != null ? clipEspecifico : musicaInterludioInicioDia;
        TocarMusica(clip, volumeRelativo, true);
    }

    public void TocarMusicaInterludioFim(AudioClip clipEspecifico = null, float volumeRelativo = 1f)
    {
        AudioClip clip = clipEspecifico != null ? clipEspecifico : musicaInterludioFimDia;
        TocarMusica(clip, volumeRelativo, true);
    }

    public void TocarMusicaMomentoFinal(AudioClip clipEspecifico = null, float volumeRelativo = 1f, bool repetir = true)
    {
        AudioClip clip = clipEspecifico != null ? clipEspecifico : musicaMomentoFinal;
        TocarMusica(clip, volumeRelativo, repetir);
    }

    public void RetomarMusicaDaCenaAtual()
    {
        AplicarMusicaDaCena(SceneManager.GetActiveScene().name);
    }

    // ================= SLOW MOTION NO ÁUDIO =================
    public void DefinirSlowMotion(bool ativo, float pitchMusicaAlvo = 0.6f, float multiplicadorSFXAlvo = 0.5f, float duracaoTransicao = 0.15f)
    {
        if (tweenPitchSlowMo.isAlive) tweenPitchSlowMo.Stop();

        float destinoMusica = ativo ? Mathf.Clamp(pitchMusicaAlvo, 0.1f, 1f) : 1f;
        float destinoSFX = ativo ? Mathf.Clamp(multiplicadorSFXAlvo, 0.1f, 1f) : 1f;

        if (ativo)
        {
            RegistrarFontesDaCena();
        }

        float inicioMusica = fonteMusica != null ? fonteMusica.pitch : 1f;
        float inicioSFX = multiplicadorPitchSFX;

        if (duracaoTransicao <= 0.001f)
        {
            AplicarPitchSlowMo(destinoMusica, destinoSFX, !ativo);
            return;
        }

        tweenPitchSlowMo = Tween.Custom(
            0f,
            1f,
            duracaoTransicao,
            t =>
            {
                float pMusica = Mathf.Lerp(inicioMusica, destinoMusica, t);
                float pSFX = Mathf.Lerp(inicioSFX, destinoSFX, t);
                AplicarPitchSlowMo(pMusica, pSFX, false);
            },
            Ease.OutQuad,
            useUnscaledTime: true
        ).OnComplete(() =>
        {
            AplicarPitchSlowMo(destinoMusica, destinoSFX, !ativo);
        });
    }

    private void RegistrarFontesDaCena()
    {
        AudioSource[] todasAsFontes = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        for (int i = 0; i < todasAsFontes.Length; i++)
        {
            AudioSource fonte = todasAsFontes[i];
            if (fonte == null || fonte == fonteMusica || fonte == fonteSFX) continue;

            if (!pitchesOriginaisCena.ContainsKey(fonte))
            {
                pitchesOriginaisCena[fonte] = fonte.pitch;
            }
        }
    }

    private void AplicarPitchSlowMo(float pitchMusica, float multSFX, bool limparRegistroCena)
    {
        if (fonteMusica != null)
        {
            fonteMusica.pitch = pitchMusica;
        }

        multiplicadorPitchSFX = multSFX;

        if (fonteSFX != null)
        {
            fonteSFX.pitch = ultimoPitchBaseSFX * multiplicadorPitchSFX;
        }

        foreach (var par in pitchesOriginaisCena)
        {
            if (par.Key != null)
            {
                par.Key.pitch = par.Value * multiplicadorPitchSFX;
            }
        }

        if (limparRegistroCena)
        {
            pitchesOriginaisCena.Clear();
        }
    }

    // ================= EFEITOS SONOROS (SFX) =================
    public void TocarSFX(AudioClip clip, float variacaoPitch = 0.05f, float volumeEscala = 1f)
    {
        if (clip == null || fonteSFX == null) return;

        ultimoPitchBaseSFX = 1f + Random.Range(-variacaoPitch, variacaoPitch);
        fonteSFX.pitch = ultimoPitchBaseSFX * multiplicadorPitchSFX;
        fonteSFX.PlayOneShot(clip, volumeSFX * volumeEscala);
    }

    public void TocarSFXNoLocal(AudioClip clip, Vector3 posicao, float volumeEscala = 1f, float variacaoPitch = 0.05f)
    {
        if (clip == null) return;

        GameObject tempAudio = new GameObject("SFX_Local_Temp");
        tempAudio.transform.position = posicao;

        AudioSource fonteTemp = tempAudio.AddComponent<AudioSource>();
        fonteTemp.clip = clip;
        fonteTemp.spatialBlend = 1f;
        fonteTemp.minDistance = 5f;
        fonteTemp.maxDistance = 65f;
        fonteTemp.volume = volumeSFX * volumeEscala;

        float pitchBase = 1f + Random.Range(-variacaoPitch, variacaoPitch);
        fonteTemp.pitch = pitchBase * multiplicadorPitchSFX;
        fonteTemp.Play();

        float duracaoReal = clip.length / Mathf.Max(0.1f, fonteTemp.pitch);
        Destroy(tempAudio, duracaoReal + 0.1f);
    }

    private AudioClip EscolherVariacao(AudioClip clip1, AudioClip clip2)
    {
        if (clip1 != null && clip2 != null)
        {
            return Random.value < 0.5f ? clip1 : clip2;
        }

        return clip1 != null ? clip1 : clip2;
    }

    // Atalhos de UI e Gameplay
    public void TocarSomBotao() => TocarSFX(somCliqueBotao, 0.03f);
    public void TocarSomHover() => TocarSFX(somHoverBotao, 0.04f, 0.8f);
    public void TocarSomVoltar() => TocarSFX(somVoltarBotao, 0.03f);
    public void TocarSomColeta() => TocarSFX(somColetarItem, 0.08f);
    public void TocarSomPorta() => TocarSFX(somAbrirPorta, 0.05f);
    public void TocarSomDano() => TocarSFX(somDano, 0.08f);

    // Atalhos da Cafeteria
    public void TocarSomEntradaCliente() => TocarSFX(somEntradaCliente, 0.04f);
    public void TocarSomHoverItem() => TocarSFX(somHoverItem, 0.05f, 0.85f);
    public void TocarSomSelecionarItem() => TocarSFX(somSelecionarItem, 0.04f);
    public void TocarSomCancelarItem() => TocarSFX(somCancelarItem, 0.04f);
    public void TocarSomPularDialogo() => TocarSFX(somPularDialogo, 0.04f);

    public void TocarSomSwooshCamera(bool indoParaBalcao)
    {
        AudioClip clip = indoParaBalcao
            ? (somSwooshBalcao != null ? somSwooshBalcao : somSwooshMesa)
            : (somSwooshMesa != null ? somSwooshMesa : somSwooshBalcao);

        TocarSFX(clip, 0.04f);
    }

    // Atalhos da Noite / Shooter
    public void TocarSomTiroProtagonista() => TocarSFX(somTiroProtagonista, 0.05f);
    public void TocarSomRecarregarArma() => TocarSFX(somRecarregarArma, 0.03f);
    public void TocarSomTiroInimigo(Vector3 posicao) => TocarSFXNoLocal(somTiroInimigo, posicao, 1f, 0.06f);
    public void TocarSomMorteInimigo(Vector3 posicao) => TocarSFXNoLocal(somMorteInimigo, posicao, 1f, 0.06f);
    public void TocarSomTiroAcertandoMaquina(Vector3 posicao) => TocarSFXNoLocal(somTiroAcertandoMaquina, posicao, 1f, 0.08f);
    public void TocarSomMaquinaQuebrando(Vector3 posicao) => TocarSFXNoLocal(somMaquinaQuebrando, posicao, 1f, 0.03f);
    public void TocarSomBastaoNoAr() => TocarSFX(EscolherVariacao(somBastaoNoAr, somBastaoNoAr2), 0.06f);
    public void TocarSomBastaoNoInimigo() => TocarSFX(somBastaoNoInimigo, 0.06f);
    public void TocarSomBastaoRefletindoTiro() => TocarSFX(somBastaoRefletindoTiro, 0.04f);
    public void TocarSomDeslizar() => TocarSFX(somDeslizar, 0.05f);
    public void TocarSomPassoCorrer(bool estaDashing = false) => TocarSFX(EscolherVariacao(somPassoCorrer, somPassoCorrer2), 0.08f, estaDashing ? 1f : 0.78f);
    public void TocarSomPegarCaixa() => TocarSFX(somPegarCaixa != null ? somPegarCaixa : somColetarItem, 0.08f);
    public void TocarSomImpactoTextoIntro() => TocarSFX(somImpactoTextoIntro, 0.03f);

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
        if (fonteSirene != null && fonteSirene.isPlaying && !tweenFadeSirene.isAlive)
        {
            fonteSirene.volume = volumeSFX;
        }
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
        if (tweenFadeSirene.isAlive) tweenFadeSirene.Stop();
        if (tweenPitchSlowMo.isAlive) tweenPitchSlowMo.Stop();
    }
}