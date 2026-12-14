using UnityEngine;
using UnityEngine.InputSystem; // Añadimos la librería del nuevo sistema

[RequireComponent(typeof(HealthSystem))]
public class HealthTester : MonoBehaviour
{
    [Tooltip("Desactivado por defecto para que Espacio gire la Ruleta sin dañar a Kael.")]
    [SerializeField] private bool enableDebugShortcuts = false;
    private HealthSystem healthSystem;

    private void Start()
    {
        healthSystem = GetComponent<HealthSystem>();
    }

    private void Update()
    {
        if (!enableDebugShortcuts || Keyboard.current == null) return;

        // Presiona F9 en modo debug para recibir daño de prueba
        if (Keyboard.current.f9Key.wasPressedThisFrame)
        {
            healthSystem.TakeDamage(15);
            Debug.Log("Daño recibido. Vida actual: " + healthSystem.CurrentHealth);
        }

        // Presiona F10 en modo debug para curar
        if (Keyboard.current.f10Key.wasPressedThisFrame)
        {
            healthSystem.Heal(10);
            Debug.Log("Curación recibida. Vida actual: " + healthSystem.CurrentHealth);
        }
    }
}