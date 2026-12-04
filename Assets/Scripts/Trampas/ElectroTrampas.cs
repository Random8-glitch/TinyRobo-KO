using System.Collections.Generic;
using UnityEngine;

public class ElectroTrampas : MonoBehaviour
{
    [Header("Carga automática")]
    [SerializeField] private float tiempoCarga = 3f;
    [SerializeField] private float tiempoCargaCompleta = 2f;
    [SerializeField] private float tiempoEsperaAntesDeRecargar = 1f;

    [Header("Daño por segundo")]
    [SerializeField] private float danoJugadorPorSegundo = 10f;
    [SerializeField] private float danoEnemigoPorSegundo = 10f;

    [Header("Pérdida de velocidad por segundo")]
    [SerializeField] private float perdidaVelocidadJugadorPorSegundo = 2f;
    [SerializeField] private float perdidaVelocidadEnemigoPorSegundo = 2f;

    [Header("Capas afectadas")]
    [SerializeField] private LayerMask capasAfectadas;

    [Header("Emisión")]
    [SerializeField] private Renderer rendererEmission;
    [SerializeField] private Color colorEmission = Color.cyan;
    [SerializeField] private float intensidadEmissionMaxima = 5f;

    [Header("Partículas de carga")]
    [SerializeField] private ParticleSystem[] particulasCarga;
    [Header("Partícula de impacto")]
    [SerializeField] private ParticleSystem particulaExplosionChispas;

    [SerializeField] private AgitarCamara agitarCamara;

    private float porcentajeCarga;
    private float tiempoRestanteCargaCompleta;
    private float tiempoRestanteEspera;
    private bool esperandoParaRecargar;

    private readonly Dictionary<GameObject, float> objetivosDentro =
        new Dictionary<GameObject, float>();

    private Material materialEmission;

    private void Awake()
    {
        if (rendererEmission == null)
            rendererEmission = GetComponent<Renderer>();

        if (rendererEmission != null)
        {
            // Crea una instancia del material para no modificar
            // el material compartido por otros objetos.
            materialEmission = rendererEmission.material;
            materialEmission.EnableKeyword("_EMISSION");
        }

        ActivarParticulasCarga();
        ActualizarEmission();

        if (agitarCamara == null &&
            Camera.main != null)
        {
            agitarCamara =
                Camera.main.GetComponent<AgitarCamara>();
        }
    }

    private void FixedUpdate()
    {
        if (esperandoParaRecargar)
        {
            tiempoRestanteEspera -= Time.fixedDeltaTime;

            if (tiempoRestanteEspera > 0f)
                return;

            esperandoParaRecargar = false;
            porcentajeCarga = 0f;

            ActivarParticulasCarga();
        }

        float duracionCarga = Mathf.Max(
            0.01f,
            tiempoCarga
        );

        if (porcentajeCarga < 1f)
        {
            porcentajeCarga = Mathf.MoveTowards(
                porcentajeCarga,
                1f,
                Time.fixedDeltaTime / duracionCarga
            );

            if (Mathf.Approximately(porcentajeCarga, 1f))
            {
                porcentajeCarga = 1f;
                tiempoRestanteCargaCompleta =
                    Mathf.Max(0f, tiempoCargaCompleta);
            }

            return;
        }

        if (tiempoRestanteCargaCompleta > 0f)
        {
            tiempoRestanteCargaCompleta -=
                Time.fixedDeltaTime;

            return;
        }

        IniciarEsperaAntesDeRecargar();
    }

    private void Update()
    {
        ActualizarEmission();
    }

    private void OnTriggerEnter(Collider otroCollider)
    {
        if (esperandoParaRecargar ||
            !EstaEnCapaAfectada(otroCollider.gameObject))
        {
            return;
        }

        PlayerStats estadisticasJugador =
            otroCollider.GetComponentInParent<PlayerStats>();

        RoboMovPlayer movimientoJugador =
            otroCollider.GetComponentInParent<RoboMovPlayer>();

        GameObject objetivo = ObtenerObjetivo(
            otroCollider,
            estadisticasJugador,
            movimientoJugador
        );

        if (objetivo == null ||
            objetivosDentro.ContainsKey(objetivo) ||
            porcentajeCarga <= 0f)
        {
            return;
        }

        float porcentajeAplicacion = porcentajeCarga;

        objetivosDentro.Add(
            objetivo,
            porcentajeAplicacion
        );

        AplicarEfectos(
            otroCollider,
            estadisticasJugador,
            movimientoJugador,
            porcentajeAplicacion
        );
    }

    private void OnTriggerExit(Collider otroCollider)
    {
        PlayerStats estadisticasJugador =
            otroCollider.GetComponentInParent<PlayerStats>();

        RoboMovPlayer movimientoJugador =
            otroCollider.GetComponentInParent<RoboMovPlayer>();

        GameObject objetivo = ObtenerObjetivo(
            otroCollider,
            estadisticasJugador,
            movimientoJugador
        );

        if (objetivo != null)
            objetivosDentro.Remove(objetivo);
    }

    private void AplicarEfectos(
        Collider otroCollider,
        PlayerStats estadisticasJugador,
        RoboMovPlayer movimientoJugador,
        float porcentajeAplicacion
    )
    {
        float danoJugador =
            danoJugadorPorSegundo *
            porcentajeAplicacion;

        float perdidaJugador =
            perdidaVelocidadJugadorPorSegundo *
            porcentajeAplicacion;

        if (estadisticasJugador != null ||
            movimientoJugador != null)
        {
            if (estadisticasJugador != null)
            {
                estadisticasJugador.RecibirDanio(
                    danoJugador
                );
            }

            if (movimientoJugador != null)
            {
                movimientoJugador.ReducirVelocidad(
                    perdidaJugador
                );
            }

            ActivarParticulaExplosion();

            if (agitarCamara != null)
                agitarCamara.Agitar();

            IniciarEsperaAntesDeRecargar();
            return;
        }

        float danoEnemigo =
            danoEnemigoPorSegundo *
            porcentajeAplicacion;

        float perdidaEnemigo =
            perdidaVelocidadEnemigoPorSegundo *
            porcentajeAplicacion;

        otroCollider.SendMessageUpwards(
            "RecibirDanio",
            danoEnemigo,
            SendMessageOptions.DontRequireReceiver
        );

        otroCollider.SendMessageUpwards(
            "ReducirVelocidad",
            perdidaEnemigo,
            SendMessageOptions.DontRequireReceiver
        );

        ActivarParticulaExplosion();

        if (agitarCamara != null)
            agitarCamara.Agitar();

        IniciarEsperaAntesDeRecargar();
    }

    private void ReiniciarCarga()
    {
        porcentajeCarga = 0f;
        tiempoRestanteCargaCompleta = 0f;
        esperandoParaRecargar = false;

        ActivarParticulasCarga();
    }

    private void IniciarEsperaAntesDeRecargar()
    {
        porcentajeCarga = 0f;
        tiempoRestanteCargaCompleta = 0f;
        objetivosDentro.Clear();

        esperandoParaRecargar = true;

        tiempoRestanteEspera = Mathf.Max(
            0f,
            tiempoEsperaAntesDeRecargar
        );

        DesactivarParticulasCarga();
    }

    private GameObject ObtenerObjetivo(
        Collider otroCollider,
        PlayerStats estadisticasJugador,
        RoboMovPlayer movimientoJugador
    )
    {
        if (estadisticasJugador != null)
            return estadisticasJugador.gameObject;

        if (movimientoJugador != null)
            return movimientoJugador.gameObject;

        return otroCollider.transform.root.gameObject;
    }

    private bool EstaEnCapaAfectada(GameObject objeto)
    {
        return (capasAfectadas.value &
            (1 << objeto.layer)) != 0;
    }

    private void ActualizarEmission()
    {
        if (materialEmission == null)
            return;

        float intensidadActual =
            porcentajeCarga *
            intensidadEmissionMaxima;

        materialEmission.SetColor(
            "_EmissionColor",
            colorEmission * intensidadActual
        );
    }

    private void ActivarParticulasCarga()
    {
        if (particulasCarga == null)
            return;

        foreach (ParticleSystem particula in particulasCarga)
        {
            if (particula == null)
                continue;

            if (!particula.isPlaying)
                particula.Play();
        }
    }

    private void DesactivarParticulasCarga()
    {
        if (particulasCarga == null)
            return;

        foreach (ParticleSystem particula in particulasCarga)
        {
            if (particula == null)
                continue;

            particula.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    private void ActivarParticulaExplosion()
    {
        if (particulaExplosionChispas == null)
            return;

        ParticleSystem.MainModule moduloPrincipal =
            particulaExplosionChispas.main;

        moduloPrincipal.loop = false;

        particulaExplosionChispas.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        particulaExplosionChispas.Play();
    }

    private void OnDisable()
    {
        if (particulaExplosionChispas == null)
            return;

        particulaExplosionChispas.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }
}
