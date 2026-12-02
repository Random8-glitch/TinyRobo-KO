using UnityEngine;

public class TrampaGolpeMazo : MonoBehaviour
{
    [Header("Deteccion de impacto")]
    public LayerMask capasAfectadas;

    [Header("Fuerza del empuje")]
    public float fuerzaEmpuje = 15f;
    public float fuerzaVertical = 3f;

    [Header("Daño")]
    public float danioContacto = 25f;

    [Header("Configuracion")]
    public ForceMode modoFuerza = ForceMode.Impulse;

    private float multiplicadorImpacto;

    public void EstablecerMultiplicadorImpacto(float multiplicador)
    {
        multiplicadorImpacto = Mathf.Clamp01(multiplicador);
    }

    private void OnTriggerEnter(Collider otro)
    {
        // Comprobar si el objeto pertenece a una capa afectada.
        if ((capasAfectadas.value & (1 << otro.gameObject.layer)) == 0)
            return;

        float danioAplicado = danioContacto * multiplicadorImpacto;

        // Buscar las estadisticas en el objeto golpeado o en sus padres.
        PlayerStats estadisticasJugador =
            otro.GetComponentInParent<PlayerStats>();

        EnemyStats estadisticasEnemigo =
            otro.GetComponentInParent<EnemyStats>();

        // Aplicar daño al jugador o al enemigo.
        if (danioAplicado > 0f)
        {
            if (estadisticasJugador != null)
            {
                estadisticasJugador.RecibirDanio(danioAplicado);
            }
            else if (estadisticasEnemigo != null)
            {
                estadisticasEnemigo.RecibirDanio(danioAplicado);
            }
        }

        // Buscar el Rigidbody en el objeto golpeado o en sus padres.
        Rigidbody rb = otro.attachedRigidbody;

        if (rb == null)
            rb = otro.GetComponentInParent<Rigidbody>();

        if (rb == null || multiplicadorImpacto <= 0f)
            return;

        // Calcular la direccion del empuje.
        Vector3 direccionEmpuje =
            (rb.worldCenterOfMass - transform.position).normalized;

        // Agregar fuerza vertical.
        direccionEmpuje.y = 0f;
        direccionEmpuje.Normalize();

        Vector3 fuerzaFinal =
            (
                direccionEmpuje * fuerzaEmpuje +
                Vector3.up * fuerzaVertical
            ) * multiplicadorImpacto;

        // Aplicar el empuje fisico.
        rb.AddForce(fuerzaFinal, modoFuerza);
    }
}