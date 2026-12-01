using UnityEngine;

public class EnemyProjectile : MonoBehaviour, IDeflectable
{
    [Header("Settings")]
    public float damage = 10f;
    public float lifeTime = 5f; // Tempo máximo voando antes de sumir
    [Tooltip("Velocidade mínima garantida caso o projétil seja defletido parado ou muito lento.")]
    public float velocidadeMinimaDeflexao = 18f;

    private float danoOriginal;
    private bool foiDefletido = false;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        danoOriginal = damage;
    }

    // O OnEnable roda toda vez que a bala é retirada do Pool e ligada (SetActive(true))
    private void OnEnable()
    {
        // Reseta o estado da bala para que ela não saia do Pool já defletida
        foiDefletido = false;
        damage = danoOriginal;

        CancelInvoke(nameof(Deactivate));
        Invoke(nameof(Deactivate), lifeTime);
    }

    public void Defletir(Vector3 novaDirecao, float multiplicadorVelocidade, float multiplicadorDano)
    {
        if (foiDefletido) return;

        foiDefletido = true;
        damage *= multiplicadorDano;

        // Renova o tempo de vida para a bala não sumir no meio do caminho de volta
        CancelInvoke(nameof(Deactivate));
        Invoke(nameof(Deactivate), lifeTime);

        transform.forward = novaDirecao;

        if (rb != null)
        {
            float velocidadeAtual = Mathf.Max(rb.linearVelocity.magnitude, velocidadeMinimaDeflexao);
            rb.angularVelocity = Vector3.zero;
            rb.linearVelocity = novaDirecao * (velocidadeAtual * multiplicadorVelocidade);
        }
    }

    // Usamos OnTriggerEnter pois a bala deve ter a caixa "Is Trigger" marcada no Collider
    private void OnTriggerEnter(Collider other)
    {
        // Ignora outros projéteis no ar
        if (other.GetComponentInParent<EnemyProjectile>() != null) return;

        if (foiDefletido)
        {
            // Após defletida, ignora o jogador
            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null) return;

            EnemyAI enemy = other.GetComponentInParent<EnemyAI>();
            if (enemy != null)
            {
                enemy.TakeDamage(Mathf.RoundToInt(damage));
                Deactivate();
                return;
            }

            MachineSabotage machine = other.GetComponentInParent<MachineSabotage>();
            if (machine != null)
            {
                machine.TakeDamage(Mathf.RoundToInt(damage));
                Deactivate();
                return;
            }

            // Só desativa em obstáculos sólidos (ignora triggers invisíveis)
            if (!other.isTrigger)
            {
                Deactivate();
            }
            return;
        }

        // Comportamento padrão antes de ser defletida
        if (other.CompareTag("Enemy")) return;

        if (other.CompareTag("Player"))
        {
            Debug.Log("1. A bala reconheceu a tag Player!");

            PlayerSaude playerHealth = other.GetComponentInParent<PlayerSaude>();

            if (playerHealth != null)
            {
                Debug.Log("2. A bala achou o script PlayerSaude!");
                playerHealth.Morrer();
            }
            else
            {
                Debug.LogError("ERRO: A bala bateu no Player, mas NÃO achou o script PlayerSaude nele!");
            }
        }

        Deactivate();
    }

    // Função que "devolve" a bala para a piscina (Pool)
    private void Deactivate()
    {
        CancelInvoke(nameof(Deactivate));
        gameObject.SetActive(false);
    }
}