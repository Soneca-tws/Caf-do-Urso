using UnityEngine;
using UnityEngine.InputSystem;

public class ShotgunShoot : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public MaosUIManager maosUI;

    [Header("Settings")]
    public int totalShots = 30;
    public float shootCooldown = 0.8f;

    [Header("Shotgun Spread")]
    public int pelletsPerShot = 8;
    public float spreadAmount = 0.05f;
    public float range = 50f;
    public float damagePerPellet = 10f;

    private bool readyToShoot;
    private PlayerMovement playerMovement;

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
        readyToShoot = true;
    }

    private void Update()
    {
        if (playerMovement != null && playerMovement.isGrabbing) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && readyToShoot && totalShots > 0)
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        readyToShoot = false;
        totalShots--;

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

        Invoke(nameof(ResetShoot), shootCooldown);
    }

    private void ResetShoot()
    {
        readyToShoot = true;
    }
}