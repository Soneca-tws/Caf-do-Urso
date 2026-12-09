using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using PrimeTween;

public class ShotgunShoot : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public MaosUIManager maosUI;

    [Header("Munição e Recarga")]
    [Tooltip("Quantidade máxima de balas antes de precisar recarregar.")]
    public int capacidadePente = 4;
    [Tooltip("Intervalo mínimo entre um disparo e outro.")]
    public float shootCooldown = 0.8f;
    [Tooltip("Pausa rápida após a 4ª bala para mostrar o coice antes das mãos descerem.")]
    public float atrasoAntesDeDescer = 0.25f;
    [Tooltip("Tempo que as mãos levam para descer para fora da tela.")]
    public float duracaoDescerMaos = 0.24f;
    [Tooltip("Tempo que as mãos ficam fora de cena recarregando.")]
    public float tempoRecargaForaDeCena = 0.65f;
    [Tooltip("Tempo que as mãos levam para voltar à tela.")]
    public float duracaoSubirMaos = 0.28f;
    [Tooltip("Permite apertar R para recarregar antes de gastar todas as 4 balas.")]
    public bool permitirRecargaManualR = true;

    [Header("UI de Munição na Tela")]
    [Tooltip("Opcional: objeto pai na HUD que agrupa o texto e os ícones de munição.")]
    public GameObject containerHUDMunicao;
    [Tooltip("Arraste aqui o TextMeshProUGUI da HUD (ex: exibe '4 / 4').")]
    public TMP_Text textoMunicao;
    [Tooltip("Formato do texto: {0} = balas atuais, {1} = capacidade máxima.")]
    public string formatoTextoMunicao = "{0} / {1}";
    public Color corMunicaoNormal = Color.white;
    public Color corSemMunicao = new Color(1f, 0.35f, 0.35f, 1f);
    [Tooltip("Opcional: arraste 4 imagens de cartuchos para apagar cada uma conforme atira.")]
    public List<Image> iconesBalas = new List<Image>();

    [Header("UI de Recarregando (Piscando)")]
    [Tooltip("Texto pequeno na HUD que pisca enquanto as mãos estiverem abaixadas.")]
    public TMP_Text textoRecarregando;
    public string mensagemRecarregando = "Recarregando...";
    [Tooltip("Velocidade de cada ciclo de piscada (em segundos).")]
    public float velocidadePiscarRecarga = 0.32f;

    [Header("Áudio (Opcional - se vazio, usa o AudioManager)")]
    public AudioClip somTiro;
    public AudioClip somRecarga;

    [Header("Shotgun Spread")]
    public int pelletsPerShot = 8;
    public float spreadAmount = 0.05f;
    public float range = 50f;
    public float damagePerPellet = 10f;

    private int balasAtuais;
    private bool readyToShoot;
    private bool recarregando;
    private bool hudMunicaoVisivel = true;
    private PlayerMovement playerMovement;
    private MaosUIManager gerenciadorMaosInscrito;

    private Tween tweenHUD;
    private Tween tweenDelayTextoRecarga;
    private Tween tweenPiscarRecarga;

    public int BalasAtuais => balasAtuais;
    public bool EstaRecarregando => recarregando;

    private void Awake()
    {
        playerMovement = GetComponentInParent<PlayerMovement>();

        if (maosUI == null)
        {
            maosUI = FindAnyObjectByType<MaosUIManager>();
        }
    }

    private void Start()
    {
        balasAtuais = Mathf.Max(1, capacidadePente);
        readyToShoot = true;
        recarregando = false;

        OcultarTextoRecarregando();
        AtualizarHUDMunicao(animarPulso: false);

        MaosUIManager gerenciadorMaos = maosUI != null ? maosUI : MaosUIManager.Instancia;
        if (gerenciadorMaos != null)
        {
            gerenciadorMaosInscrito = gerenciadorMaos;
            gerenciadorMaosInscrito.AoAlterarVisibilidadeArmas += DefinirHUDMunicaoVisivel;
            DefinirHUDMunicaoVisivel(gerenciadorMaos.ArmasVisiveis);
        }
        else
        {
            DefinirHUDMunicaoVisivel(true);
        }
    }

    private void Update()
    {
        if (PauseManager.EstaPausado) return;

        MaosUIManager gerenciadorMaos = maosUI != null ? maosUI : MaosUIManager.Instancia;
        if (gerenciadorMaos != null && !gerenciadorMaos.ArmasVisiveis) return;
        if (!hudMunicaoVisivel) return;

        if (playerMovement != null && playerMovement.isGrabbing) return;
        if (recarregando) return;

        if (permitirRecargaManualR && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (balasAtuais < capacidadePente && readyToShoot)
            {
                IniciarRecarga(comAtrasoDeTiro: false);
                return;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && readyToShoot)
        {
            if (balasAtuais > 0)
            {
                Shoot();
            }
            else
            {
                IniciarRecarga(comAtrasoDeTiro: false);
            }
        }
    }

    public void DefinirHUDMunicaoVisivel(bool visivel)
    {
        hudMunicaoVisivel = visivel;

        if (containerHUDMunicao != null)
        {
            containerHUDMunicao.SetActive(visivel);
        }

        if (textoMunicao != null)
        {
            textoMunicao.gameObject.SetActive(visivel);
        }

        if (iconesBalas != null)
        {
            for (int i = 0; i < iconesBalas.Count; i++)
            {
                if (iconesBalas[i] != null)
                {
                    iconesBalas[i].gameObject.SetActive(visivel);
                }
            }
        }

        if (!visivel)
        {
            OcultarTextoRecarregando();
        }
        else
        {
            AtualizarHUDMunicao(animarPulso: false);
        }
    }

    private void Shoot()
    {
        readyToShoot = false;
        balasAtuais = Mathf.Max(0, balasAtuais - 1);
        AtualizarHUDMunicao(animarPulso: true);

        if (AudioManager.Instance != null)
        {
            if (somTiro != null)
                AudioManager.Instance.TocarSFX(somTiro, 0.05f);
            else
                AudioManager.Instance.TocarSomTiroProtagonista();
        }

        MaosUIManager gerenciadorMaos = maosUI != null ? maosUI : MaosUIManager.Instancia;
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.TocarTiro();
        }

        if (cam != null)
        {
            for (int i = 0; i < pelletsPerShot; i++)
            {
                Vector3 spread = cam.forward + new Vector3(
                    Random.Range(-spreadAmount, spreadAmount),
                    Random.Range(-spreadAmount, spreadAmount),
                    Random.Range(-spreadAmount, spreadAmount)
                );

                Vector3 shootDirection = spread.normalized;
                Debug.DrawRay(cam.position, shootDirection * range, Color.red, 2f);

                if (Physics.Raycast(cam.position, shootDirection, out RaycastHit hit, range))
                {
                    Debug.Log("Acertou: " + hit.collider.name);

                    EnemyAI enemy = hit.collider.GetComponentInParent<EnemyAI>();
                    MachineSabotage machine = hit.collider.GetComponentInParent<MachineSabotage>();

                    if (enemy != null)
                    {
                        enemy.TakeDamage((int)damagePerPellet);
                    }
                    else if (machine != null)
                    {
                        machine.TakeDamage((int)damagePerPellet);
                    }
                }
            }
        }

        if (balasAtuais <= 0)
        {
            IniciarRecarga(comAtrasoDeTiro: true);
        }
        else
        {
            Invoke(nameof(ResetShoot), shootCooldown);
        }
    }

    private void IniciarRecarga(bool comAtrasoDeTiro)
    {
        if (recarregando) return;

        recarregando = true;
        readyToShoot = false;
        CancelInvoke(nameof(ResetShoot));

        float atraso = comAtrasoDeTiro ? Mathf.Max(0f, atrasoAntesDeDescer) : 0f;

        if (tweenDelayTextoRecarga.isAlive) tweenDelayTextoRecarga.Stop();
        tweenDelayTextoRecarga = Tween.Delay(atraso, MostrarTextoRecarregando);

        Tween.Delay(atraso + duracaoDescerMaos * 0.5f, () =>
        {
            if (!recarregando || AudioManager.Instance == null) return;

            if (somRecarga != null)
                AudioManager.Instance.TocarSFX(somRecarga, 0.03f);
            else
                AudioManager.Instance.TocarSomRecarregarArma();
        });

        MaosUIManager gerenciadorMaos = maosUI != null ? maosUI : MaosUIManager.Instancia;
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.IniciarRecarga(
                atraso,
                duracaoDescerMaos,
                tempoRecargaForaDeCena,
                duracaoSubirMaos,
                ConcluirRecarga
            );
        }
        else
        {
            float tempoTotal = atraso + duracaoDescerMaos + tempoRecargaForaDeCena + duracaoSubirMaos;
            Tween.Delay(Mathf.Max(0.1f, tempoTotal), ConcluirRecarga);
        }
    }

    private void ConcluirRecarga()
    {
        OcultarTextoRecarregando();

        balasAtuais = Mathf.Max(1, capacidadePente);
        recarregando = false;
        readyToShoot = true;
        AtualizarHUDMunicao(animarPulso: true);
    }

    private void MostrarTextoRecarregando()
    {
        if (textoRecarregando == null || !hudMunicaoVisivel) return;

        if (tweenPiscarRecarga.isAlive) tweenPiscarRecarga.Stop();

        textoRecarregando.text = mensagemRecarregando;

        Color cor = textoRecarregando.color;
        cor.a = 1f;
        textoRecarregando.color = cor;

        textoRecarregando.gameObject.SetActive(true);

        tweenPiscarRecarga = Tween.Alpha(
            textoRecarregando,
            0.2f,
            Mathf.Max(0.05f, velocidadePiscarRecarga),
            Ease.InOutSine,
            cycles: -1,
            cycleMode: CycleMode.Yoyo
        );
    }

    private void OcultarTextoRecarregando()
    {
        if (tweenDelayTextoRecarga.isAlive) tweenDelayTextoRecarga.Stop();
        if (tweenPiscarRecarga.isAlive) tweenPiscarRecarga.Stop();

        if (textoRecarregando != null)
        {
            textoRecarregando.gameObject.SetActive(false);
        }
    }

    private void AtualizarHUDMunicao(bool animarPulso)
    {
        if (textoMunicao != null)
        {
            textoMunicao.text = string.Format(formatoTextoMunicao, balasAtuais, capacidadePente);
            textoMunicao.color = balasAtuais > 0 ? corMunicaoNormal : corSemMunicao;

            if (animarPulso && hudMunicaoVisivel)
            {
                if (tweenHUD.isAlive) tweenHUD.Stop();
                textoMunicao.transform.localScale = Vector3.one;
                tweenHUD = Tween.PunchScale(textoMunicao.transform, new Vector3(0.18f, 0.18f, 0f), 0.18f);
            }
        }

        if (iconesBalas != null && iconesBalas.Count > 0)
        {
            for (int i = 0; i < iconesBalas.Count; i++)
            {
                if (iconesBalas[i] == null) continue;

                bool disponivel = i < balasAtuais;
                Color cor = iconesBalas[i].color;
                cor.a = disponivel ? 1f : 0.25f;
                iconesBalas[i].color = cor;
            }
        }
    }

    private void ResetShoot()
    {
        if (!recarregando)
        {
            readyToShoot = true;
        }
    }

    private void OnDisable()
    {
        CancelInvoke(nameof(ResetShoot));
        if (tweenHUD.isAlive) tweenHUD.Stop();
        OcultarTextoRecarregando();
    }

    private void OnDestroy()
    {
        if (gerenciadorMaosInscrito != null)
        {
            gerenciadorMaosInscrito.AoAlterarVisibilidadeArmas -= DefinirHUDMunicaoVisivel;
        }
    }
}