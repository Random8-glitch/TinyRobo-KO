using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class RoboMovEnemy : MonoBehaviour
{
    [Header("Velocidad")]
    [SerializeField] public float velocidad = 5f;

    [SerializeField] private float velocidadMinima = 3f;
    [SerializeField] private float velocidadMaxima = 9f;
    [SerializeField] private float aceleracion = 0.5f;

    private float velocidadActual;

    [Header("Impactos y pérdida de velocidad")]
    [SerializeField] private float velocidadImpactoMinima = 1f;
    [SerializeField] private float velocidadImpactoMaxima = 10f;

    [SerializeField] private float perdidaMaximaPared = 5f;
    [SerializeField] private float perdidaMaximaPlayer = 4f;

    [SerializeField] private float velocidadMinimaTrasImpacto = 1f;

    [SerializeField] private float multiplicadorImpactoFrontal = 1.25f;
    [SerializeField] private float multiplicadorImpactoLateral = 0.65f;

    [Header("Giro")]
    [SerializeField] public float tiempoDeGiro = 1f;
    [SerializeField] public float velocidadGiroMinima = 10f;
    [SerializeField] public float velocidadGiroMaxima = 30f;

    [SerializeField] public float distanciaRebote = 0.5f;
    [SerializeField] public float distanciaRebotePlayer = 1f;

    [SerializeField] private float tiempoAturdido = 1f;

    // Control de rumbo por IA
    private bool controlIA = false;
    private Vector3 direccionIA;

    [SerializeField, Min(1f)] private float giroPersecucion = 120f;
    private bool conducir;
    private bool seguirMalla;
    private float distanciaTramo = float.PositiveInfinity;
    private float alturaBase;
    private float radioBase;
    private bool ordenAvance;

    public bool IntentandoAvanzar => ordenAvance && !girando && !empujado && !aturdido && !retrocesoActivo;
    public void AsignarObjetivoIA(Transform objetivo) => player = objetivo != null ? objetivo.gameObject : null;

    public void DetenerIA()
    {
        controlIA = true;
        conducir = true;
        seguirMalla = false;
        distanciaTramo = float.PositiveInfinity;
        direccionIA = transform.forward;
        ordenAvance = true;
    }

    public void ConducirIA(
        Vector3 rumbo,
        float distancia,
        bool sobreMalla,
        float altura,
        float radio
    )
    {
        SetDireccionIA(rumbo);

        distanciaTramo = distancia > 0.05f
            ? distancia
            : float.PositiveInfinity;

        seguirMalla = sobreMalla;
        alturaBase = altura;
        radioBase = Mathf.Max(radio, 0.05f);
    }

    private Rigidbody rb;
    private bool girando = false;

    private int wallLayer;
    private int playerLayer;

    private GameObject player;

    private float velocidadGiroActual;

    private bool empujado = false;
    private bool golpeoParedDuranteEmpuje = false;
    private bool aturdido = false;
    private bool cancelarEmpuje = false;

    [Header("Retroceso tras impacto")]
    [SerializeField] private float fuerzaRetrocesoMinima = 1.5f;
    [SerializeField] private float fuerzaRetrocesoMaxima = 8f;
    [SerializeField] private float duracionRetroceso = 0.18f;

    [SerializeField] private float velocidadReferenciaRebote = 5f;

    private bool retrocesoActivo;

    [SerializeField] private float duracionRebotePared = 0.25f;

    private bool empujeParedActivo;

    [Header("Control de velocidad por IA")]
    [SerializeField] private bool permitirControlVelocidadIA = true;

    [SerializeField, Min(0.01f)]
    private float desaceleracion = 4f;

    private float velocidadObjetivo;

    [Header("Evitación de trampas")]
    [SerializeField] private EnemyPerception enemyPerception;
    [SerializeField, Min(0.1f)] private float distanciaEvitacionTrampa = 3f;

    private bool evitandoTrampa;

    [Header("Ruedas")]
    [SerializeField] private Transform ruedaDelanteraIzquierda;
    [SerializeField] private Transform ruedaDelanteraDerecha;
    [SerializeField] private Transform ruedaTraseraIzquierda;
    [SerializeField] private Transform ruedaTraseraDerecha;

    [SerializeField, Min(0.01f)]
    private float radioRueda = 0.35f;

    [SerializeField]
    private float multiplicadorGiroRueda = 1f;

    [SerializeField]
    private float sentidoGiroRueda = -1f;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (enemyPerception == null)
            enemyPerception = GetComponent<EnemyPerception>();

        wallLayer = LayerMask.NameToLayer("Wall");
        playerLayer = LayerMask.NameToLayer("Player");

        if (!controlIA)
            player = BuscarPlayer();

        velocidadGiroActual = Random.Range(
            velocidadGiroMinima,
            velocidadGiroMaxima
        );

        // Inicializar velocidad dentro de los límites.
        velocidadMinima = Mathf.Max(0.01f, velocidadMinima);
        velocidadMinimaTrasImpacto = Mathf.Max(
            velocidadMinima,
            velocidadMinimaTrasImpacto
        );

        velocidadMaxima = Mathf.Max(
            velocidadMinima,
            velocidadMaxima
        );

        velocidadActual = Mathf.Clamp(
            velocidad,
            velocidadMinima,
            velocidadMaxima
        );

        velocidadObjetivo = velocidadActual;
    }

    private void Update()
    {
        if (girando || empujado || aturdido || retrocesoActivo)
            return;

        Vector3 rumboDeseado;

        if (controlIA)
        {
            rumboDeseado = direccionIA;
        }
        else
        {
            if (player == null)
                return;

            rumboDeseado =
                player.transform.position - transform.position;
        }

        rumboDeseado.y = 0f;

        if (rumboDeseado.sqrMagnitude < 0.01f)
            rumboDeseado = transform.forward;

        rumboDeseado.Normalize();

        Vector3 direccion = rumboDeseado;

        bool hayTrampa = enemyPerception != null &&
            enemyPerception.HayTrampaCerca(
                rumboDeseado,
                distanciaEvitacionTrampa
            );

        if (hayTrampa)
        {
            evitandoTrampa = true;

            // Deja de perseguir directamente al jugador y busca
            // una dirección lateral segura.
            direccion = enemyPerception.AjustarRumbo(
                rumboDeseado,
                distanciaEvitacionTrampa,
                seguirMalla,
                transform.position
            );

            DesacelerarPorIA();
        }
        else
        {
            if (evitandoTrampa)
            {
                evitandoTrampa = false;
                AcelerarPorIA();
            }

            // Al desaparecer la trampa, vuelve a perseguir al jugador.
            direccion = rumboDeseado;
        }

        direccion.y = 0f;

        if (direccion.sqrMagnitude < 0.01f)
            direccion = transform.forward;

        direccion.Normalize();

        if (controlIA)
            direccionIA = direccion;

        Quaternion rotacionObjetivo =
            Quaternion.LookRotation(direccion);

        float velocidadGiro =
            controlIA &&
            !float.IsPositiveInfinity(distanciaTramo)
                ? giroPersecucion
                : velocidadGiroActual;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            rotacionObjetivo,
            velocidadGiro * Time.deltaTime
        );
    }

    // ================================
    // CONTROL DE DIRECCIÓN IA
    // ================================

    public void SetDireccionIA(Vector3 direccion)
    {
        controlIA = true;

        conducir = true;
        seguirMalla = false;
        distanciaTramo = float.PositiveInfinity;
        direccion.y = 0f;

        if (direccion.sqrMagnitude > 0.01f)
        {
            direccionIA = direccion.normalized;
        }
    }

    // ================================
    // MOVIMIENTO
    // ================================

    private void FixedUpdate()
    {
        if (girando || empujado || aturdido || retrocesoActivo)
            return;

        AjustarVelocidad();

        Vector3 direccionMovimiento = direccionIA;

        if (!controlIA ||
            direccionMovimiento.sqrMagnitude < 0.01f)
        {
            direccionMovimiento = transform.forward;
        }

        direccionMovimiento.y = 0f;

        if (direccionMovimiento.sqrMagnitude < 0.01f)
        {
            direccionMovimiento = Vector3.forward;
        }

        direccionMovimiento.Normalize();

        float paso =
            Mathf.Max(
                velocidadActual,
                velocidadMinima
            ) * Time.fixedDeltaTime;

        if (controlIA)
        {
            float alineacion = Vector3.Dot(
                transform.forward,
                direccionMovimiento
            );

            float factorAlineacion = Mathf.InverseLerp(
                0.5f,
                0.97f,
                alineacion
            );

            // Nunca se detiene completamente al girar.
            factorAlineacion = Mathf.Clamp(
                factorAlineacion,
                0.35f,
                1f
            );

            paso *= factorAlineacion;
        }

        Vector3 delta = transform.forward * paso;

        if (controlIA && seguirMalla)
        {
            Vector3 baseActual =
                rb.position - Vector3.up * alturaBase;

            bool posicionValida = NavMesh.SamplePosition(
                baseActual,
                out NavMeshHit inicio,
                radioBase,
                NavMesh.AllAreas
            );

            if (posicionValida)
            {
                Vector3 destino = inicio.position + delta;

                bool destinoValido = NavMesh.SamplePosition(
                    destino,
                    out NavMeshHit fin,
                    radioBase,
                    NavMesh.AllAreas
                );

                if (destinoValido &&
                    !NavMesh.Raycast(
                        inicio.position,
                        fin.position,
                        out _,
                        NavMesh.AllAreas
                    ))
                {
                    Vector3 deltaMalla =
                        fin.position - inicio.position;

                    if (deltaMalla.sqrMagnitude <= paso * paso * 4f)
                    {
                        delta = deltaMalla;
                    }
                }
            }
        }

        // Movimiento de emergencia: aunque la comprobación del
        // NavMesh falle, el enemigo continúa avanzando.
        if (delta.sqrMagnitude < 0.000001f)
        {
            delta = transform.forward *
                Mathf.Max(velocidadMinima, 0.01f) *
                Time.fixedDeltaTime;
        }

        ordenAvance = delta.sqrMagnitude > 0.000001f;

        rb.MovePosition(
            rb.position + delta
        );

        ActualizarGiroRuedas(delta);
    }

    // ================================
    // SISTEMA DE ACELERACIÓN
    // ================================

    private void Acelerar()
    {
        velocidadActual = Mathf.MoveTowards(
            velocidadActual,
            velocidadMaxima,
            aceleracion * Time.fixedDeltaTime
        );
    }

    // ================================
    // PÉRDIDA DE VELOCIDAD POR IMPACTO
    // ================================

    private void PerderVelocidadPorImpacto(
        Collision collision,
        float perdidaMaxima
    )
    {
        if (collision.contactCount == 0)
            return;

        // Obtener fuerza relativa del impacto.
        float fuerzaImpacto = collision.relativeVelocity.magnitude;

        // Respaldo si Unity no proporciona velocidad suficiente.
        if (fuerzaImpacto < 0.1f)
            fuerzaImpacto = velocidadActual;

        // Calcular intensidad del impacto.
        float intensidad = Mathf.InverseLerp(
            velocidadImpactoMinima,
            velocidadImpactoMaxima, // Corregido aquí
            fuerzaImpacto
        );

        // Obtener normal del contacto.
        Vector3 normal = collision.contacts[0].normal;

        // Determinar si fue frontal o lateral.
        float frontalidad = Mathf.Abs(
            Vector3.Dot(transform.forward, normal)
        );

        float multiplicador = Mathf.Lerp(
            multiplicadorImpactoLateral,
            multiplicadorImpactoFrontal,
            frontalidad
        );

        // Calcular pérdida final.
        float perdida = Mathf.Lerp(
            0f,
            perdidaMaxima,
            intensidad
        );

        perdida *= multiplicador;

        // Aplicar pérdida de velocidad.
        velocidadActual -= perdida;

        velocidadActual = Mathf.Max(
            velocidadMinima,
            velocidadMinimaTrasImpacto,
            velocidadActual
        );
    }

    // ================================
    // COLISIONES
    // ================================

    private void OnCollisionEnter(Collision collision)
    {
        // Si está siendo empujado y golpea una pared.
        if (
            empujado &&
            collision.gameObject.layer == wallLayer
        )
        {
            golpeoParedDuranteEmpuje = true;
            cancelarEmpuje = true;

            // También pierde velocidad por el impacto.
            PerderVelocidadPorImpacto(
                collision,
                perdidaMaximaPared
            );
        }

        if (girando || empujado || aturdido)
            return;

        // ================================
        // CHOQUE CON PARED
        // ================================

        if (collision.gameObject.layer == wallLayer)
        {
            PerderVelocidadPorImpacto(
                collision,
                perdidaMaximaPared
            );

            Vector3 normalPared =
                collision.contacts[0].normal;

            rb.MovePosition(
                rb.position +
                normalPared *
                ObtenerDistanciaRebote(
                    collision,
                    distanciaRebote
                )
            );

            velocidadGiroActual = Random.Range(
                velocidadGiroMinima,
                velocidadGiroMaxima
            );

            if ((controlIA && seguirMalla) || player == null)
                return;

            Vector3 direccion =
                player.transform.position -
                transform.position;

            direccion.y = 0f;

            if (direccion.sqrMagnitude > 0.01f)
            {
                if (IsWallBetween(
                    transform.position,
                    player.transform.position
                ))
                {
                    Vector3 altDir =
                        FindAlternateDirectionTowardsPlayer(direccion);

                    if (altDir != Vector3.zero)
                    {
                        Quaternion rotacionObjetivo =
                            Quaternion.LookRotation(altDir.normalized);

                        StartCoroutine(
                            GirarGradualmente(rotacionObjetivo)
                        );

                        return;
                    }
                    else
                    {
                        float anguloAleatorio =
                            Random.Range(90f, 270f);

                        Quaternion rotacionAleatoria =
                            Quaternion.AngleAxis(
                                anguloAleatorio,
                                Vector3.up
                            );

                        Vector3 nuevaDireccion =
                            rotacionAleatoria * transform.forward;

                        nuevaDireccion.y = 0f;

                        if (nuevaDireccion.sqrMagnitude > 0.01f)
                        {
                            Quaternion rotacionObjetivo =
                                Quaternion.LookRotation(
                                    nuevaDireccion.normalized
                                );

                            StartCoroutine(
                                GirarGradualmente(rotacionObjetivo)
                            );

                            return;
                        }
                    }
                }

                Quaternion rotacionObjetivoDirecto =
                    Quaternion.LookRotation(direccion.normalized);

                StartCoroutine(
                    GirarGradualmente(rotacionObjetivoDirecto)
                );
            }
        }

        // ================================
        // CHOQUE CON PLAYER
        // ================================

        else if (collision.gameObject.layer == playerLayer)
        {
            PerderVelocidadPorImpacto(
                collision,
                perdidaMaximaPlayer
            );

            AplicarRetrocesoPorImpacto(collision);

            float anguloAleatorio =
                Random.Range(90f, 270f);

            Quaternion rotacionAleatoria =
                Quaternion.AngleAxis(
                    anguloAleatorio,
                    Vector3.up
                );

            Vector3 nuevaDireccion =
                rotacionAleatoria * transform.forward;

            nuevaDireccion.y = 0f;

            if (nuevaDireccion.sqrMagnitude > 0.01f)
            {
                Quaternion rotacionObjetivo =
                    Quaternion.LookRotation(
                        nuevaDireccion.normalized
                    );

                StartCoroutine(
                    GirarGradualmente(rotacionObjetivo)
                );
            }
        }
    }

    // ================================
    // BUSCAR PLAYER
    // ================================

    private GameObject BuscarPlayer()
    {
        GameObject[] objetos =
            FindObjectsByType<GameObject>(
                FindObjectsSortMode.None
            );

        foreach (GameObject obj in objetos)
        {
            if (obj.layer == playerLayer)
                return obj;
        }

        return null;
    }

    // ================================
    // EMPUJE
    // ================================

    public void Empujar(
        Vector3 direccion,
        float distancia,
        float duracion
    )
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (empujado || aturdido)
            return;

        StartCoroutine(
            EmpujeCoroutine(
                direccion.normalized,
                distancia,
                duracion
            )
        );
    }

    private IEnumerator EmpujeCoroutine(
        Vector3 direccion,
        float distancia,
        float duracion
    )
    {
        empujado = true;
        golpeoParedDuranteEmpuje = false;
        cancelarEmpuje = false;

        Vector3 inicio = transform.position;

        Vector3 destino =
            inicio + direccion * distancia;

        float tiempo = 0f;

        while (tiempo < duracion)
        {
            if (cancelarEmpuje)
                break;

            tiempo += Time.deltaTime;

            float t = tiempo / duracion;

            rb.MovePosition(
                Vector3.Lerp(
                    inicio,
                    destino,
                    t
                )
            );

            yield return null;
        }

        empujado = false;

        if (golpeoParedDuranteEmpuje)
        {
            EnemyStats stats =
                GetComponent<EnemyStats>();

            if (stats != null)
            {
                stats.RecibirDanio(5f);
            }

            StartCoroutine(Aturdir());
        }
    }

    // ================================
    // ATURDIMIENTO
    // ================================

    private IEnumerator Aturdir()
    {
        aturdido = true;
        girando = false;

        yield return new WaitForSeconds(
            tiempoAturdido
        );

        aturdido = false;
    }

    // ================================
    // GIRO GRADUAL
    // ================================

    private IEnumerator GirarGradualmente(
        Quaternion rotacionObjetivo
    )
    {
        girando = true;

        Quaternion rotacionInicial =
            transform.rotation;

        float tiempo = 0f;

        while (tiempo < tiempoDeGiro)
        {
            if (aturdido)
            {
                girando = false;
                yield break;
            }

            tiempo += Time.deltaTime;

            float t = tiempo / tiempoDeGiro;

            transform.rotation =
                Quaternion.Slerp(
                    rotacionInicial,
                    rotacionObjetivo,
                    t
                );

            yield return null;
        }

        transform.rotation = rotacionObjetivo;

        girando = false;
    }

    // ================================
    // DETECCIÓN DE PAREDES
    // ================================

    private bool IsWallBetween(Vector3 from, Vector3 to)
    {
        if (player == null)
            return false;

        Vector3 origin = from + Vector3.up * 0.5f;
        Vector3 dir = to - origin;

        float dist = dir.magnitude;

        if (dist <= 0.01f)
            return false;

        int wallMask = 1 << wallLayer;

        if (Physics.Raycast(
            origin,
            dir.normalized,
            out RaycastHit hit,
            dist,
            wallMask
        ))
        {
            return true;
        }

        return false;
    }

    // ================================
    // BUSCAR DIRECCIÓN ALTERNATIVA
    // ================================

    private Vector3 FindAlternateDirectionTowardsPlayer(
        Vector3 direccionHaciaPlayer
    )
    {
        if (direccionHaciaPlayer.sqrMagnitude < 0.01f)
            return Vector3.zero;

        Vector3 dir = direccionHaciaPlayer.normalized;
        int wallMask = 1 << wallLayer;

        float distToPlayer = Vector3.Distance(
            transform.position,
            player.transform.position
        );

        float checkDist = Mathf.Clamp(
            distToPlayer,
            1.5f,
            4f
        );

        float[] angles = new float[]
        {
            30f, -30f, 60f, -60f,
            90f, -90f, 135f, -135f, 180f
        };

        foreach (float angle in angles)
        {
            Vector3 candidate =
                Quaternion.Euler(0f, angle, 0f) * dir;

            Vector3 origin =
                transform.position + Vector3.up * 0.5f;

            if (!Physics.Raycast(
                origin,
                candidate,
                checkDist,
                wallMask
            ))
            {
                Vector3 probeOrigin =
                    origin + candidate * 0.5f;

                Vector3 toPlayer =
                    player.transform.position - probeOrigin;

                if (!Physics.Raycast(
                    probeOrigin,
                    toPlayer.normalized,
                    toPlayer.magnitude,
                    wallMask
                ))
                {
                    return candidate;
                }
            }
        }

        return Vector3.zero;
    }

    private void AplicarRetrocesoPorImpacto(Collision collision)
    {
        if (collision.contactCount == 0 || rb == null)
            return;

        Vector3 normal = collision.contacts[0].normal;
        normal.y = 0f;

        if (normal.sqrMagnitude < 0.01f)
            return;

        normal.Normalize();

        float velocidadImpacto =
            collision.relativeVelocity.magnitude;

        if (velocidadImpacto < 0.1f)
            velocidadImpacto = velocidadActual;

        float intensidad = Mathf.InverseLerp(
            velocidadImpactoMinima,
            velocidadImpactoMaxima,
            velocidadImpacto
        );

        float fuerza = Mathf.Lerp(
            fuerzaRetrocesoMinima,
            fuerzaRetrocesoMaxima,
            intensidad
        );

        rb.AddForce(
            normal * fuerza,
            ForceMode.Impulse
        );

        StartCoroutine(DesactivarRetroceso());
    }

    private IEnumerator DesactivarRetroceso()
    {
        retrocesoActivo = true;

        yield return new WaitForSeconds(
            duracionRetroceso
        );

        retrocesoActivo = false;
    }

    private float ObtenerDistanciaRebote(
        Collision collision,
        float distanciaBase
    )
    {
        float velocidadImpacto = collision.relativeVelocity.magnitude;

        if (velocidadImpacto < 0.1f)
            velocidadImpacto = velocidadActual;

        float multiplicador =
            velocidadImpacto / velocidadReferenciaRebote;

        return distanciaBase * Mathf.Max(1f, multiplicador);
    }

    private IEnumerator RetrocesoGradualContraPared(
        Vector3 normalPared,
        float distancia
    )
    {
        if (empujeParedActivo)
            yield break;

        empujeParedActivo = true;

        normalPared.y = 0f;

        if (normalPared.sqrMagnitude < 0.01f)
        {
            empujeParedActivo = false;
            yield break;
        }

        normalPared.Normalize();

        Vector3 inicio = rb.position;
        Vector3 destino = inicio + normalPared * distancia;
        float tiempo = 0f;

        while (tiempo < duracionRebotePared)
        {
            tiempo += Time.fixedDeltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracionRebotePared
            );

            float progresoSuavizado =
                progreso * progreso * (3f - 2f * progreso);

            rb.MovePosition(
                Vector3.Lerp(
                    inicio,
                    destino,
                    progresoSuavizado
                )
            );

            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(destino);
        empujeParedActivo = false;
    }

    private void AjustarVelocidad()
    {
        float velocidadCambio;

        if (velocidadObjetivo > velocidadActual)
        {
            velocidadCambio = aceleracion;
        }
        else
        {
            velocidadCambio = desaceleracion;
        }

        velocidadActual = Mathf.MoveTowards(
            velocidadActual,
            velocidadObjetivo,
            velocidadCambio * Time.fixedDeltaTime
        );

        velocidadActual = Mathf.Max(
            velocidadMinima,
            velocidadActual
        );
    }

    public void AcelerarPorIA()
    {
        if (!permitirControlVelocidadIA)
            return;

        velocidadObjetivo = velocidadMaxima;
    }

    public void DesacelerarPorIA()
    {
        if (!permitirControlVelocidadIA)
            return;

        velocidadObjetivo = velocidadMinima;
    }

    public void EstablecerVelocidadObjetivoIA(
        float nuevaVelocidadObjetivo
    )
    {
        if (!permitirControlVelocidadIA)
            return;

        velocidadObjetivo = Mathf.Clamp(
            nuevaVelocidadObjetivo,
            velocidadMinima,
            velocidadMaxima
        );
    }

    private void ActualizarGiroRuedas(Vector3 desplazamiento)
    {
        if (desplazamiento.sqrMagnitude < 0.000001f)
            return;

        float distanciaRecorrida = desplazamiento.magnitude;
        float angulo = distanciaRecorrida /
            Mathf.Max(radioRueda, 0.01f) *
            Mathf.Rad2Deg *
            multiplicadorGiroRueda *
            sentidoGiroRueda;

        Transform[] ruedas =
        {
            ruedaDelanteraIzquierda,
            ruedaDelanteraDerecha,
            ruedaTraseraIzquierda,
            ruedaTraseraDerecha
        };

        foreach (Transform rueda in ruedas)
        {
            if (rueda != null)
                rueda.Rotate(
                    Vector3.right,
                    angulo,
                    Space.Self
                );
        }
    }
}
