using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class TeleporteDePuertas : MonoBehaviour
{
    [Header("Puertas")]
    public Transform puertaIzquierda;
    public Transform puertaDerecha;

    [Header("Apertura")]
    public bool aperturaLateral = false;
    public float distanciaAperturaLateral = 1f;
    public Vector3 ejeLateral = Vector3.right;

    public float anguloApertura = 90f;
    public float velocidadPuertas = 90f;

    [Header("Jugador Target")]
    public Transform jugadorTarget;
    public float duracionCentradoJugador = 2f;
    public float duracionMovimientoJugadorTarget = 2f;

    [Header("Tiempos de espera")]
    public float esperaDespuesCentrado = 1f;
    public float esperaDespuesPuertas = 1f;
    public float esperaDespuesCamara = 1f;

    [Header("Camara")]
    public Camera camara;
    public Transform cameraTarget;

    public float duracionRotacionDestino = 1.5f;
    public float duracionMovimientoCamara = 3f;

    [Header("Movimiento de pasos de camara")]
    public bool activarMovimientoPasos = true;

    [Tooltip("Altura vertical del movimiento en metros.")]
    public float alturaMovimiento = 0.035f;

    [Tooltip("Cantidad de oscilaciones por segundo.")]
    public float frecuenciaPasos = 1.8f;

    [Header("Transicion")]
    public Image pantallaNegra;
    public float velocidadFundido = 1.5f;

    [Header("Escena")]
    public string nombreEscena;

    [Header("Configuracion")]
    public string tagJugador = "Player";

    private bool activado;

    private Quaternion rotacionInicialIzquierda;
    private Quaternion rotacionInicialDerecha;

    private Vector3 posicionInicialIzquierda;
    private Vector3 posicionInicialDerecha;


    private void Start()
    {
        if (puertaIzquierda != null)
        {
            rotacionInicialIzquierda = puertaIzquierda.localRotation;
            posicionInicialIzquierda = puertaIzquierda.localPosition;
        }

        if (puertaDerecha != null)
        {
            rotacionInicialDerecha = puertaDerecha.localRotation;
            posicionInicialDerecha = puertaDerecha.localPosition;
        }

        if (pantallaNegra != null)
        {
            Color color = pantallaNegra.color;
            color.a = 0f;
            pantallaNegra.color = color;
        }
    }


    private void OnTriggerEnter(Collider other)
    {
        if (activado)
            return;

        MovimientoPrimeraPersona movimientoJugador =
            other.GetComponentInParent<MovimientoPrimeraPersona>();

        if (!other.CompareTag(tagJugador) &&
            movimientoJugador == null)
        {
            return;
        }

        if (movimientoJugador == null)
            return;

        activado = true;

        movimientoJugador.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(IniciarSecuencia());
    }


    private IEnumerator IniciarSecuencia()
    {
        // =====================================
        // 1. GIRAR CAMARA HACIA JUGADORTARGET
        // =====================================

        if (camara != null && jugadorTarget != null)
        {
            Vector3 direccion =
                jugadorTarget.position - camara.transform.position;

            if (direccion.sqrMagnitude > 0.001f)
            {
                Quaternion rotacionJugador =
                    Quaternion.LookRotation(direccion.normalized);

                yield return StartCoroutine(
                    RotarCamara(
                        rotacionJugador,
                        duracionCentradoJugador
                    )
                );
            }

            // =====================================
            // 2. DESPLAZAR CAMARA A JUGADORTARGET
            // =====================================

            Vector3 posicionInicial =
                camara.transform.position;

            yield return StartCoroutine(
                MoverCamara(
                    posicionInicial,
                    jugadorTarget.position,
                    duracionMovimientoJugadorTarget
                )
            );
        }


        yield return new WaitForSeconds(
            Mathf.Max(esperaDespuesCentrado, 0f)
        );


        // =====================================
        // 3. GIRAR CAMARA HACIA CAMERATARGET
        // =====================================

        if (camara != null && cameraTarget != null)
        {
            yield return StartCoroutine(
                RotarCamara(
                    cameraTarget.rotation,
                    duracionRotacionDestino
                )
            );
        }


        // =====================================
        // 4. CALCULAR DESTINOS DE LAS PUERTAS
        // =====================================

        Quaternion destinoIzquierda =
            rotacionInicialIzquierda *
            Quaternion.Euler(0f, -anguloApertura, 0f);

        Quaternion destinoDerecha =
            rotacionInicialDerecha *
            Quaternion.Euler(0f, anguloApertura, 0f);

        Vector3 ejeNormalizado = ejeLateral.normalized;

        if (ejeNormalizado == Vector3.zero)
            ejeNormalizado = Vector3.right;

        Vector3 destinoLateralIzquierda =
            posicionInicialIzquierda -
            ejeNormalizado * distanciaAperturaLateral;

        Vector3 destinoLateralDerecha =
            posicionInicialDerecha +
            ejeNormalizado * distanciaAperturaLateral;


        // =====================================
        // 5. CAMARA AVANZA Y PUERTAS SE ABREN
        // =====================================

        float tiempo = 0f;

        float duracion = Mathf.Max(
            duracionMovimientoCamara,
            0.01f
        );

        float tiempoFundido = 0f;

        bool puertasAbiertas = false;
        bool camaraEnDestino = false;

        Vector3 posicionInicialCamara =
            camara != null
            ? camara.transform.position
            : Vector3.zero;

        Vector3 posicionFinalCamara =
            cameraTarget != null
            ? cameraTarget.position
            : Vector3.zero;

        while (!puertasAbiertas || !camaraEnDestino)
        {
            // Movimiento de camara
            if (!camaraEnDestino && camara != null &&
                cameraTarget != null)
            {
                tiempo += Time.deltaTime;

                float progreso = Mathf.Clamp01(
                    tiempo / duracion
                );

                float suavizado =
                    progreso * progreso * (3f - 2f * progreso);

                Vector3 posicionBase = Vector3.Lerp(
                    posicionInicialCamara,
                    posicionFinalCamara,
                    suavizado
                );

                // Movimiento vertical de pasos
                Vector3 movimientoPasos =
                    ObtenerMovimientoPasos(tiempo, progreso);

                camara.transform.position =
                    posicionBase + movimientoPasos;

                if (progreso >= 1f)
                {
                    camara.transform.position = posicionFinalCamara;
                    camaraEnDestino = true;
                }
            }
            else if (camara == null || cameraTarget == null)
            {
                camaraEnDestino = true;
            }

            // Movimiento progresivo de la pantalla negra
            if (pantallaNegra != null)
            {
                tiempoFundido += Time.deltaTime;

                Color color = pantallaNegra.color;

                color.a = Mathf.MoveTowards(
                    color.a,
                    1f,
                    Mathf.Max(velocidadFundido, 0f) *
                    Time.deltaTime
                );

                pantallaNegra.color = color;
            }

            // Apertura simultanea de puertas
            if (!puertasAbiertas)
            {
                puertasAbiertas = ActualizarPuertas(
                    destinoIzquierda,
                    destinoDerecha,
                    destinoLateralIzquierda,
                    destinoLateralDerecha
                );
            }

            yield return null;
        }


        // =====================================
        // 6. ESPERA DESPUES DE ABRIR PUERTAS
        // =====================================

        yield return new WaitForSeconds(
            Mathf.Max(esperaDespuesPuertas, 0f)
        );


        // =====================================
        // 7. FUNDIDO A NEGRO
        // =====================================

        if (pantallaNegra != null)
        {
            while (pantallaNegra.color.a < 1f)
            {
                Color color = pantallaNegra.color;

                color.a = Mathf.MoveTowards(
                    color.a,
                    1f,
                    Mathf.Max(velocidadFundido, 0f) *
                    Time.deltaTime
                );

                pantallaNegra.color = color;

                yield return null;
            }
        }


        yield return new WaitForSeconds(
            Mathf.Max(esperaDespuesCamara, 0f)
        );


        // =====================================
        // 8. CAMBIAR ESCENA
        // =====================================

        SceneManager.LoadScene(nombreEscena);
    }


    // =====================================
    // ROTACION SUAVE DE CAMARA
    // =====================================

    private IEnumerator RotarCamara(
        Quaternion rotacionObjetivo,
        float duracion)
    {
        Quaternion rotacionInicial =
            camara.transform.rotation;

        float tiempo = 0f;

        duracion = Mathf.Max(duracion, 0.01f);

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracion
            );

            float suavizado =
                progreso * progreso * (3f - 2f * progreso);

            camara.transform.rotation = Quaternion.Slerp(
                rotacionInicial,
                rotacionObjetivo,
                suavizado
            );

            yield return null;
        }

        camara.transform.rotation = rotacionObjetivo;
    }


    // =====================================
    // MOVIMIENTO SUAVE DE CAMARA
    // =====================================

    private IEnumerator MoverCamara(
        Vector3 posicionInicial,
        Vector3 posicionObjetivo,
        float duracion)
    {
        float tiempo = 0f;

        duracion = Mathf.Max(duracion, 0.01f);

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracion
            );

            float suavizado =
                progreso * progreso * (3f - 2f * progreso);

            Vector3 posicionBase = Vector3.Lerp(
                posicionInicial,
                posicionObjetivo,
                suavizado
            );

            Vector3 movimientoPasos =
                ObtenerMovimientoPasos(tiempo, progreso);

            camara.transform.position =
                posicionBase + movimientoPasos;

            yield return null;
        }

        camara.transform.position = posicionObjetivo;
    }


    // =====================================
    // EFECTO DE CAMINATA DE CAMARA
    // =====================================

    private Vector3 ObtenerMovimientoPasos(
        float tiempo,
        float progreso)
    {
        if (!activarMovimientoPasos)
            return Vector3.zero;

        // El efecto aparece y desaparece suavemente
        float entrada = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.Clamp01(progreso / 0.15f)
        );

        float salida = 1f - Mathf.SmoothStep(
            0f,
            1f,
            Mathf.Clamp01((progreso - 0.85f) / 0.15f)
        );

        float intensidad = entrada * salida;

        // Oscilacion vertical
        float oscilacion = Mathf.Sin(
            tiempo * frecuenciaPasos * Mathf.PI * 2f
        );

        float movimientoVertical =
            oscilacion * alturaMovimiento * intensidad;

        return Vector3.up * movimientoVertical;
    }


    // =====================================
    // MOVIMIENTO DE PUERTAS
    // =====================================

    private bool ActualizarPuertas(
        Quaternion destinoIzquierda,
        Quaternion destinoDerecha,
        Vector3 destinoLateralIzquierda,
        Vector3 destinoLateralDerecha)
    {
        bool puertasAbiertas = true;

        if (puertaIzquierda != null)
        {
            if (aperturaLateral)
            {
                puertaIzquierda.localPosition =
                    Vector3.MoveTowards(
                        puertaIzquierda.localPosition,
                        destinoLateralIzquierda,
                        Mathf.Max(velocidadPuertas, 0f) *
                        Time.deltaTime
                    );

                if (Vector3.Distance(
                    puertaIzquierda.localPosition,
                    destinoLateralIzquierda) > 0.01f)
                {
                    puertasAbiertas = false;
                }
            }
            else
            {
                puertaIzquierda.localRotation =
                    Quaternion.RotateTowards(
                        puertaIzquierda.localRotation,
                        destinoIzquierda,
                        Mathf.Max(velocidadPuertas, 0f) *
                        Time.deltaTime
                    );

                if (Quaternion.Angle(
                    puertaIzquierda.localRotation,
                    destinoIzquierda) > 0.1f)
                {
                    puertasAbiertas = false;
                }
            }
        }

        if (puertaDerecha != null)
        {
            if (aperturaLateral)
            {
                puertaDerecha.localPosition =
                    Vector3.MoveTowards(
                        puertaDerecha.localPosition,
                        destinoLateralDerecha,
                        Mathf.Max(velocidadPuertas, 0f) *
                        Time.deltaTime
                    );

                if (Vector3.Distance(
                    puertaDerecha.localPosition,
                    destinoLateralDerecha) > 0.01f)
                {
                    puertasAbiertas = false;
                }
            }
            else
            {
                puertaDerecha.localRotation =
                    Quaternion.RotateTowards(
                        puertaDerecha.localRotation,
                        destinoDerecha,
                        Mathf.Max(velocidadPuertas, 0f) *
                        Time.deltaTime
                    );

                if (Quaternion.Angle(
                    puertaDerecha.localRotation,
                    destinoDerecha) > 0.1f)
                {
                    puertasAbiertas = false;
                }
            }
        }

        return puertasAbiertas;
    }
}
