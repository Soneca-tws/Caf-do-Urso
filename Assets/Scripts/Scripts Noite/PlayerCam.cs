using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCam : MonoBehaviour
{
    public float sensX = 20f;
    public float sensy = 20f;

    public Transform orientation;

    float xRotation;
    float yRotation;

    private void Awake()
    {
        Vector3 rotacaoInicial = transform.eulerAngles;
        yRotation = rotacaoInicial.y;
        xRotation = rotacaoInicial.x > 180f ? rotacaoInicial.x - 360f : rotacaoInicial.x;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        if (orientation != null)
        {
            orientation.rotation = Quaternion.Euler(0f, yRotation, 0f);
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (PauseManager.EstaPausado || Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float mouseX = mouseDelta.x * sensX * 0.01f;
        float mouseY = mouseDelta.y * sensy * 0.01f;

        yRotation += mouseX;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.rotation = Quaternion.Euler(xRotation, yRotation, 0);
        if (orientation != null)
        {
            orientation.rotation = Quaternion.Euler(0, yRotation, 0);
        }
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}