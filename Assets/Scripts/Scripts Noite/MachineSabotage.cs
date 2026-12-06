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

    private bool isSabotaged = false;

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
    }

    private void SabotageMachine()
    {
        isSabotaged = true;
        state = MachineState.Sabotaged;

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

        // Fallback caso não exista InterludioFinalNoite na cena
        if (telaDeVitoria != null)
        {
            telaDeVitoria.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }
    }
}