using UnityEngine;

public class MachineSabotage : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Transição / Interlúdio Final")]
    [Tooltip("Busca automaticamente na cena se deixado vazio.")]
    [SerializeField] private InterludioFinalNoite interludioFinal;
    [Tooltip("Usado apenas como fallback se não houver InterludioFinalNoite na cena.")]
    public GameObject telaDeVitoria;

    [Header("Debug State")]
    public string currentState;

    [Header("Visuals (Optional)")]
    public Renderer machineRenderer;
    public Material intactMaterial;
    public Material sabotagedMaterial;

    [Header("Áudio (Opcional - se vazio, usa o AudioManager)")]
    [SerializeField] private AudioClip somDanoMaquina;
    [SerializeField] private AudioClip somMaquinaQuebrando;

    private bool isSabotaged = false;
    private float ultimoSomImpacto = -10f;

    public enum MachineState
    {
        Intact,     
        Sabotaged,  
        Disabled    
    }

    public MachineState state;

    private void Awake()
    {
        if (interludioFinal == null)
        {
            interludioFinal = FindAnyObjectByType<InterludioFinalNoite>();
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
        state = MachineState.Intact;
        currentState = "Intact";

        if (machineRenderer != null && intactMaterial != null)
        {
            machineRenderer.material = intactMaterial;
        }
    }

    private void Update()
    {
        switch (state)
        {
            case MachineState.Intact:
                currentState = "Intact";
                break;

            case MachineState.Sabotaged:
                currentState = "Sabotaged";
                break;

            case MachineState.Disabled:
                currentState = "Disabled";
                break;
        }
    }

    public void TakeDamage(int damage)
    {
        if (isSabotaged) return;

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        Debug.Log("A máquina sofreu dano! Vida restante: " + currentHealth);

        if (currentHealth <= 0f)
        {
            SabotageMachine();
        }
        else
        {
            TocarSomImpacto();
        }
    }

    private void TocarSomImpacto()
    {
        // Evita empilhar 8 sons no mesmo frame por causa dos projéteis da escopeta
        if (Time.unscaledTime - ultimoSomImpacto < 0.08f) return;
        ultimoSomImpacto = Time.unscaledTime;

        if (AudioManager.Instance == null) return;

        if (somDanoMaquina != null)
            AudioManager.Instance.TocarSFXNoLocal(somDanoMaquina, transform.position, 1f, 0.08f);
        else
            AudioManager.Instance.TocarSomTiroAcertandoMaquina(transform.position);
    }

    private void SabotageMachine()
    {
        isSabotaged = true;
        state = MachineState.Sabotaged;

        if (AudioManager.Instance != null)
        {
            if (somMaquinaQuebrando != null)
                AudioManager.Instance.TocarSFXNoLocal(somMaquinaQuebrando, transform.position, 1f, 0.03f);
            else
                AudioManager.Instance.TocarSomMaquinaQuebrando(transform.position);
        }

        if (machineRenderer != null && sabotagedMaterial != null)
        {
            machineRenderer.material = sabotagedMaterial;
        }

        Debug.Log("A máquina foi completamente sabotada!");

        if (interludioFinal == null)
        {
            interludioFinal = FindAnyObjectByType<InterludioFinalNoite>();
        }

        if (interludioFinal != null)
        {
            Time.timeScale = 1f;
            interludioFinal.IniciarInterludioFinal();
            return;
        }

        if (telaDeVitoria != null)
        {
            telaDeVitoria.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }
    }
}