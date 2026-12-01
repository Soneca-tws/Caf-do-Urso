using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PrimeTween;

public class PlayerMelee : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Transform cam;
    [SerializeField] private MaosUIManager maosUI;

    [Header("Configurações do Ataque Melee")]
    [SerializeField] private float danoMelee = 25f;
    [SerializeField] private float alcanceMelee = 2.5f;
    [SerializeField] private float raioGolpe = 0.75f;
    [SerializeField] private float cooldownMelee = 0.6f;
    [Tooltip("Pequeno atraso (em segundos) para o dano/deflexão conectar sincronizado com o frame do golpe.")]
    [SerializeField] private float atrasoImpacto = 0.06f;
    [SerializeField] private LayerMask camadasAtingiveis = ~0;

    [Header("Deflexão de Projéteis (Parry)")]
    [SerializeField] private bool podeDefletirProjeteis = true;
    [SerializeField] private float multiplicadorVelocidadeDeflexao = 1.6f;
    [SerializeField] private float multiplicadorDanoDeflexao = 2f;
    [Tooltip("Tag usada como reserva caso o projétil ainda não implemente IDeflectable.")]
    [SerializeField] private string tagProjetilInimigo = "EnemyProjectile";
    [Tooltip("Evento opcional para tocar som de parry, faísca ou efeito de tela.")]
    public UnityEvent aoDefletirProjetil;

    [Header("Empurrão (Opcional)")]
    [SerializeField] private float forcaEmpurrao = 8f;

    private bool prontoParaAtacar = true;
    private PlayerMovement playerMovement;
    private Tween tweenImpacto;

    private void Awake()
    {
        playerMovement = GetComponentInParent<PlayerMovement>();

        if (cam == null && Camera.main != null)
        {
            cam = Camera.main.transform;
        }

        if (maosUI == null)
        {
            maosUI = FindAnyObjectByType<MaosUIManager>();
        }
    }

    private void Update()
    {
        if (playerMovement != null && playerMovement.isGrabbing) return;

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame && prontoParaAtacar)
        {
            ExecutarMelee();
        }
    }

    private void ExecutarMelee()
    {
        prontoParaAtacar = false;

        MaosUIManager gerenciadorMaos = maosUI != null ? maosUI : MaosUIManager.Instancia;
        if (gerenciadorMaos != null)
        {
            gerenciadorMaos.TocarMelee();
        }

        tweenImpacto.Stop();
        if (atrasoImpacto > 0f)
        {
            tweenImpacto = Tween.Delay(atrasoImpacto, AplicarGolpeMelee);
        }
        else
        {
            AplicarGolpeMelee();
        }

        Invoke(nameof(ResetarMelee), cooldownMelee);
    }

    private void AplicarGolpeMelee()
    {
        if (cam == null) return;

        // Calcula o ponto exato para onde a mira está apontando para o projétil voltar na direção do alvo
        Vector3 pontoMira = cam.position + cam.forward * 100f;
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit miraHit, 100f, camadasAtingiveis, QueryTriggerInteraction.Ignore))
        {
            if (!miraHit.collider.transform.IsChildOf(transform.root))
            {
                pontoMira = miraHit.point;
            }
        }

        // QueryTriggerInteraction.Collide é obrigatório para detectar projéteis com Collider IsTrigger
        RaycastHit[] hits = Physics.SphereCastAll(
            cam.position,
            raioGolpe,
            cam.forward,
            alcanceMelee,
            camadasAtingiveis,
            QueryTriggerInteraction.Collide
        );

        HashSet<GameObject> alvosJaAtingidos = new HashSet<GameObject>();
        bool defletiuAlgum = false;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];

            if (hit.collider.transform.IsChildOf(transform.root)) continue;

            // 1. Verifica se é um projétil defletível
            if (podeDefletirProjeteis && TentarDefletir(hit.collider, pontoMira, alvosJaAtingidos))
            {
                defletiuAlgum = true;
                continue;
            }

            // Ignora outros triggers que não sejam projéteis
            if (hit.collider.isTrigger) continue;

            // 2. Dano em inimigos
            EnemyAI enemy = hit.collider.GetComponentInParent<EnemyAI>();
            if (enemy != null && !alvosJaAtingidos.Contains(enemy.gameObject))
            {
                alvosJaAtingidos.Add(enemy.gameObject);
                enemy.TakeDamage((int)danoMelee);

                Rigidbody rbInimigo = enemy.GetComponent<Rigidbody>();
                if (rbInimigo != null && !rbInimigo.isKinematic)
                {
                    rbInimigo.AddForce(cam.forward * forcaEmpurrao, ForceMode.Impulse);
                }
                continue;
            }

            // 3. Dano em máquinas saboteáveis
            MachineSabotage machine = hit.collider.GetComponentInParent<MachineSabotage>();
            if (machine != null && !alvosJaAtingidos.Contains(machine.gameObject))
            {
                alvosJaAtingidos.Add(machine.gameObject);
                machine.TakeDamage((int)danoMelee);
            }
        }

        if (defletiuAlgum)
        {
            aoDefletirProjetil?.Invoke();
        }
    }

    private bool TentarDefletir(Collider colisor, Vector3 pontoMira, HashSet<GameObject> alvosProcessados)
    {
        IDeflectable deflectavel = colisor.GetComponentInParent<IDeflectable>();
        if (deflectavel != null)
        {
            MonoBehaviour componente = deflectavel as MonoBehaviour;
            GameObject raizProjetil = componente != null ? componente.gameObject : colisor.gameObject;

            if (alvosProcessados.Contains(raizProjetil)) return true;
            alvosProcessados.Add(raizProjetil);

            Vector3 direcaoDeflexao = (pontoMira - raizProjetil.transform.position).normalized;
            deflectavel.Defletir(direcaoDeflexao, multiplicadorVelocidadeDeflexao, multiplicadorDanoDeflexao);
            return true;
        }

        // Fallback caso o projétil use apenas Tag + Rigidbody
        if (!string.IsNullOrEmpty(tagProjetilInimigo) && colisor.CompareTag(tagProjetilInimigo))
        {
            Rigidbody rbProjetil = colisor.attachedRigidbody;
            GameObject raizProjetil = rbProjetil != null ? rbProjetil.gameObject : colisor.gameObject;

            if (alvosProcessados.Contains(raizProjetil)) return true;
            alvosProcessados.Add(raizProjetil);

            Vector3 direcaoDeflexao = (pontoMira - raizProjetil.transform.position).normalized;
            raizProjetil.transform.forward = direcaoDeflexao;

            if (rbProjetil != null)
            {
                float velocidadeAtual = Mathf.Max(rbProjetil.linearVelocity.magnitude, 10f);
                rbProjetil.linearVelocity = direcaoDeflexao * (velocidadeAtual * multiplicadorVelocidadeDeflexao);
            }

            return true;
        }

        return false;
    }

    private void ResetarMelee()
    {
        prontoParaAtacar = true;
    }

    private void OnDisable()
    {
        tweenImpacto.Stop();
    }

    private void OnDrawGizmosSelected()
    {
        if (cam == null) return;

        Gizmos.color = Color.yellow;
        Vector3 pontoFinal = cam.position + cam.forward * alcanceMelee;
        Gizmos.DrawLine(cam.position, pontoFinal);
        Gizmos.DrawWireSphere(pontoFinal, raioGolpe);
    }
}