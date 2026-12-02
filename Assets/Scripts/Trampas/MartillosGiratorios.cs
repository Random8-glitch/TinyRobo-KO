using System.Collections;
using UnityEngine;

[System.Serializable]
public class ConfiguracionMazo
{
    [Header("Referencia")]
    public Transform mazo;

    [Header("Particulas")]
    public ParticleSystem particulas;

    [Header("Posicion inicial")]
    public float posicionInicialX;
    public float posicionInicialZ;

    [Header("Posicion final")]
    public float posicionFinalX;
    public float posicionFinalZ;
}

public class MartillosGiratorios : MonoBehaviour
{
    [Header("Configuracion de los cuatro mazos")]
    public ConfiguracionMazo[] mazos = new ConfiguracionMazo[4];

    [Header("Movimiento del cilindro")]
    public float alturaElevacion = 2f;
    public float tiempoSubida = 1.5f;
    public float tiempoBajada = 1.5f;

    [Header("Movimiento de los mazos")]
    public float tiempoExtension = 1f;
    public float tiempoRetraccion = 1f;

    [Header("Rotacion del cilindro")]
    public float cantidadVueltas = 3f;
    public float velocidadRotacion = 180f;
    public float tiempoAceleracion = 1f;
    public float tiempoDesaceleracion = 1f;
    public bool invertirSentido = false;

    [Header("Agitacion del cilindro")]
    public float intensidadAgitacionCilindro = 0.08f;
    public float intensidadAgitacionRotacion = 3f;

    [Header("Agitacion de los mazos")]
    public float intensidadAgitacionMazos = 0.06f;

    [Header("Configuracion de agitacion")]
    public float duracionAgitacion = 0.45f;
    public int cantidadVibraciones = 3;

    [Header("Ciclo")]
    public float esperaEntreCiclos = 2f;

    private Vector3 posicionInicialCilindro;
    private Quaternion rotacionInicialCilindro;

    private TrampaGolpeMazo[] trampasGolpe;

    private void Awake()
    {
        posicionInicialCilindro = transform.position;
        rotacionInicialCilindro = transform.localRotation;

        // Colocar los mazos en sus posiciones iniciales.
        for (int i = 0; i < mazos.Length; i++)
        {
            if (mazos[i] == null || mazos[i].mazo == null)
                continue;

            Vector3 posicion = mazos[i].mazo.localPosition;

            posicion.x = mazos[i].posicionInicialX;
            posicion.z = mazos[i].posicionInicialZ;

            mazos[i].mazo.localPosition = posicion;
        }

        // Mantener todas las particulas apagadas al iniciar la escena.
        foreach (ConfiguracionMazo configuracion in mazos)
        {
            if (configuracion == null || configuracion.particulas == null)
                continue;

            configuracion.particulas.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            configuracion.particulas.Clear(true);
        }

        trampasGolpe = GetComponentsInChildren<TrampaGolpeMazo>(true);

        ActualizarMultiplicadorImpacto(0f);
    }

    private void Start()
    {
        StartCoroutine(CicloTrampa());
    }

    IEnumerator CicloTrampa()
    {
        while (true)
        {
            // 1. El cilindro sale del suelo.
            yield return StartCoroutine(
                MoverCilindro(
                    posicionInicialCilindro,
                    posicionInicialCilindro + Vector3.up * alturaElevacion,
                    tiempoSubida
                )
            );

            // 2. Los mazos se extienden.
            yield return StartCoroutine(
                MoverMazos(true, tiempoExtension)
            );

            // 3. El cilindro comienza a girar.
            yield return StartCoroutine(GirarCilindro());

            // 4. Los mazos se retraen.
            yield return StartCoroutine(
                MoverMazos(false, tiempoRetraccion)
            );

            // 5. El cilindro vuelve al suelo.
            yield return StartCoroutine(
                MoverCilindro(
                    posicionInicialCilindro + Vector3.up * alturaElevacion,
                    posicionInicialCilindro,
                    tiempoBajada
                )
            );

            // 6. Esperar antes de repetir.
            yield return new WaitForSeconds(esperaEntreCiclos);
        }
    }

    // --------------------------------------------------
    // MOVIMIENTO DEL CILINDRO
    // --------------------------------------------------

    IEnumerator MoverCilindro(
        Vector3 inicio,
        Vector3 destino,
        float duracion)
    {
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(tiempo / duracion);
            float suavizado = Mathf.SmoothStep(0f, 1f, progreso);

            transform.position = Vector3.Lerp(
                inicio,
                destino,
                suavizado
            );

            yield return null;
        }

        transform.position = destino;

        yield return StartCoroutine(
            AgitarCilindro(inicio, destino)
        );
    }

    IEnumerator AgitarCilindro(
        Vector3 inicio,
        Vector3 destino)
    {
        float tiempo = 0f;

        Vector3 direccion = (destino - inicio).normalized;

        while (tiempo < duracionAgitacion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracionAgitacion
            );

            float vibracion = Mathf.Sin(
                progreso * Mathf.Max(1, cantidadVibraciones)
                * Mathf.PI * 2f
            );

            float intensidad = Mathf.Pow(1f - progreso, 2f);

            transform.position = destino +
                direccion * vibracion *
                intensidadAgitacionCilindro *
                intensidad;

            yield return null;
        }

        transform.position = destino;
    }

    // --------------------------------------------------
    // MOVIMIENTO DE LOS MAZOS
    // --------------------------------------------------

    IEnumerator MoverMazos(bool extender, float duracion)
    {
        Vector2[] posicionesInicio = new Vector2[mazos.Length];
        Vector2[] posicionesDestino = new Vector2[mazos.Length];

        for (int i = 0; i < mazos.Length; i++)
        {
            if (mazos[i] == null || mazos[i].mazo == null)
                continue;

            Transform mazo = mazos[i].mazo;

            posicionesInicio[i] = new Vector2(
                mazo.localPosition.x,
                mazo.localPosition.z
            );

            if (extender)
            {
                posicionesDestino[i] = new Vector2(
                    mazos[i].posicionFinalX,
                    mazos[i].posicionFinalZ
                );
            }
            else
            {
                posicionesDestino[i] = new Vector2(
                    mazos[i].posicionInicialX,
                    mazos[i].posicionInicialZ
                );
            }
        }

        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(tiempo / duracion);
            float suavizado = Mathf.SmoothStep(0f, 1f, progreso);

            for (int i = 0; i < mazos.Length; i++)
            {
                if (mazos[i] == null || mazos[i].mazo == null)
                    continue;

                Vector2 posicion = Vector2.Lerp(
                    posicionesInicio[i],
                    posicionesDestino[i],
                    suavizado
                );

                Vector3 posicionActual = mazos[i].mazo.localPosition;

                posicionActual.x = posicion.x;
                posicionActual.z = posicion.y;

                mazos[i].mazo.localPosition = posicionActual;
            }

            yield return null;
        }

        // Asegurar que todos los mazos lleguen a su destino.
        for (int i = 0; i < mazos.Length; i++)
        {
            if (mazos[i] == null || mazos[i].mazo == null)
                continue;

            Vector3 posicion = mazos[i].mazo.localPosition;

            posicion.x = posicionesDestino[i].x;
            posicion.z = posicionesDestino[i].y;

            mazos[i].mazo.localPosition = posicion;
        }

        yield return StartCoroutine(
            AgitarMazos(posicionesInicio, posicionesDestino)
        );
    }

    IEnumerator AgitarMazos(
        Vector2[] posicionesInicio,
        Vector2[] posicionesDestino)
    {
        float tiempo = 0f;

        while (tiempo < duracionAgitacion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracionAgitacion
            );

            float vibracion = Mathf.Sin(
                progreso * Mathf.Max(1, cantidadVibraciones)
                * Mathf.PI * 2f
            );

            float intensidad = Mathf.Pow(1f - progreso, 2f);

            for (int i = 0; i < mazos.Length; i++)
            {
                if (mazos[i] == null || mazos[i].mazo == null)
                    continue;

                Vector2 direccion = (
                    posicionesDestino[i] - posicionesInicio[i]
                ).normalized;

                Vector2 desplazamiento = direccion *
                    vibracion *
                    intensidadAgitacionMazos *
                    intensidad;

                Vector3 posicion = mazos[i].mazo.localPosition;

                posicion.x = posicionesDestino[i].x + desplazamiento.x;
                posicion.z = posicionesDestino[i].y + desplazamiento.y;

                mazos[i].mazo.localPosition = posicion;
            }

            yield return null;
        }

        for (int i = 0; i < mazos.Length; i++)
        {
            if (mazos[i] == null || mazos[i].mazo == null)
                continue;

            Vector3 posicion = mazos[i].mazo.localPosition;

            posicion.x = posicionesDestino[i].x;
            posicion.z = posicionesDestino[i].y;

            mazos[i].mazo.localPosition = posicion;
        }
    }

    // --------------------------------------------------
    // PARTICULAS DE LOS MAZOS
    // --------------------------------------------------

    void ActivarParticulas()
    {
        foreach (ConfiguracionMazo configuracion in mazos)
        {
            if (configuracion == null || configuracion.particulas == null)
                continue;

            // Limpiar cualquier particula anterior.
            configuracion.particulas.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            configuracion.particulas.Clear(true);

            // Comenzar a emitir.
            configuracion.particulas.Play(true);
        }
    }

    void DetenerParticulas()
    {
        foreach (ConfiguracionMazo configuracion in mazos)
        {
            if (configuracion == null ||
                configuracion.particulas == null)
                continue;

            configuracion.particulas.Stop(
                false,
                ParticleSystemStopBehavior.StopEmitting
            );
        }
    }

    // --------------------------------------------------
    // ROTACION DEL CILINDRO
    // --------------------------------------------------

    IEnumerator GirarCilindro()
    {
        float anguloTotal = Mathf.Abs(cantidadVueltas) * 360f;

        if (anguloTotal <= 0f)
            yield break;

        float velocidadMaxima = Mathf.Max(0.01f, velocidadRotacion);

        float aceleracion = Mathf.Max(0f, tiempoAceleracion);
        float desaceleracion = Mathf.Max(0f, tiempoDesaceleracion);

        float distanciaAceleracion =
            velocidadMaxima * aceleracion * 0.5f;

        float distanciaDesaceleracion =
            velocidadMaxima * desaceleracion * 0.5f;

        // Ajustar los tiempos si el recorrido es demasiado corto.
        float distanciaNecesaria =
            distanciaAceleracion + distanciaDesaceleracion;

        if (distanciaNecesaria > anguloTotal &&
            distanciaNecesaria > 0f)
        {
            float factor = anguloTotal / distanciaNecesaria;

            aceleracion *= factor;
            desaceleracion *= factor;

            distanciaAceleracion =
                velocidadMaxima * aceleracion * 0.5f;

            distanciaDesaceleracion =
                velocidadMaxima * desaceleracion * 0.5f;
        }

        float anguloAceleracion = distanciaAceleracion;

        float anguloDesaceleracion = distanciaDesaceleracion;

        float anguloConstante = Mathf.Max(
            0f,
            anguloTotal - anguloAceleracion - anguloDesaceleracion
        );

        float tiempoConstante = anguloConstante / velocidadMaxima;

        float tiempoTotal =
            aceleracion + tiempoConstante + desaceleracion;

        float sentido = invertirSentido ? -1f : 1f;

        float tiempo = 0f;

        bool particulasDetenidas = false;

        // Activar partículas cuando comienza la rotación.
        ActivarParticulas();

        while (tiempo < tiempoTotal)
        {
            tiempo += Time.deltaTime;

            float anguloActual;

            if (tiempo <= aceleracion && aceleracion > 0f)
            {
                // Fase de aceleración.
                float aceleracionAngular =
                    velocidadMaxima / aceleracion;

                anguloActual = 0.5f *
                    aceleracionAngular *
                    tiempo * tiempo;
            }
            else if (tiempo <= aceleracion + tiempoConstante)
            {
                // Fase de velocidad constante.
                float tiempoEnConstante = tiempo - aceleracion;

                anguloActual = anguloAceleracion +
                    velocidadMaxima * tiempoEnConstante;
            }
            else
            {
                // Fase de desaceleración.
                float tiempoEnDesaceleracion =
                    tiempo - aceleracion - tiempoConstante;

                if (desaceleracion > 0f)
                {
                    float desaceleracionAngular =
                        velocidadMaxima / desaceleracion;

                    anguloActual =
                        anguloAceleracion +
                        anguloConstante +
                        velocidadMaxima * tiempoEnDesaceleracion -
                        0.5f * desaceleracionAngular *
                        tiempoEnDesaceleracion *
                        tiempoEnDesaceleracion;
                }
                else
                {
                    anguloActual = anguloTotal;
                }
            }

            anguloActual = Mathf.Clamp(
                anguloActual,
                0f,
                anguloTotal
            );

            // Al comenzar la ultima vuelta, detener la emision.
            float inicioUltimaVuelta = Mathf.Max(
                0f,
                anguloTotal - 360f
            );

            if (!particulasDetenidas &&
                anguloActual >= inicioUltimaVuelta)
            {
                DetenerParticulas();
                particulasDetenidas = true;
            }

            transform.localRotation =
                rotacionInicialCilindro *
                Quaternion.Euler(
                    0f,
                    anguloActual * sentido,
                    0f
                );

            float progresoRotacion = anguloActual / anguloTotal;

            float multiplicadorImpacto = Mathf.Sin(
                progresoRotacion * Mathf.PI
            );

            ActualizarMultiplicadorImpacto(multiplicadorImpacto);

            yield return null;
        }

        // Asegurar que la rotación termine exactamente.
        transform.localRotation = rotacionInicialCilindro;

        // Agitación al terminar de girar.
        yield return StartCoroutine(AgitarRotacion());
    }

    IEnumerator AgitarRotacion()
    {
        float tiempo = 0f;

        while (tiempo < duracionAgitacion)
        {
            tiempo += Time.deltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracionAgitacion
            );

            float vibracion = Mathf.Sin(
                progreso * Mathf.Max(1, cantidadVibraciones)
                * Mathf.PI * 2f
            );

            float intensidad = Mathf.Pow(1f - progreso, 2f);

            float angulo = vibracion *
                intensidadAgitacionRotacion *
                intensidad;

            transform.localRotation =
                rotacionInicialCilindro *
                Quaternion.Euler(0f, angulo, 0f);

            yield return null;
        }

        transform.localRotation = rotacionInicialCilindro;
    }

    private void ActualizarMultiplicadorImpacto(float multiplicador)
    {
        if (trampasGolpe == null)
            return;

        foreach (TrampaGolpeMazo trampa in trampasGolpe)
        {
            if (trampa == null)
                continue;

            trampa.EstablecerMultiplicadorImpacto(multiplicador);
        }
    }
}