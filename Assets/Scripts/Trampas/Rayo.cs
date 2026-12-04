using System.Collections;
using UnityEngine;

public class Rayo : MonoBehaviour
{
    [Header("Seguimiento")]
    [SerializeField] private float tiempoSeguimiento = 3f;
    [SerializeField] private Vector3 desplazamientoSobreJugador =
        new Vector3(0f, 5f, 0f);

    [Header("Preparación del ataque")]
    [SerializeField] private float tiempoDetenido = 2f;

    [Header("Ataque")]
    [SerializeField] private float dano = 25f;
    [SerializeField] private float radioAreaImpacto = 1.5f;
    [SerializeField] private Vector3 desplazamientoAreaImpacto =
        new Vector3(0f, -5f, 0f);
    [SerializeField] private LayerMask capasAfectadas;
    [SerializeField] private ParticleSystem particulaAtaque;

    [Header("Cooldown")]
    [SerializeField] private float tiempoCooldown = 4f;

    [Header("Decal")]
    [SerializeField] private string nombreObjetoDecal =
        "DecalRayo";

    [Header("Activación inicial")]
    [SerializeField] private float tiempoAntesDeActivar = 2f;

    [Header("Opacidad del decal")]
    [SerializeField] private Renderer rendererDecal;

    [Header("Desplazamiento inicial")]
    [SerializeField] private float duracionDesplazamientoInicial = 1f;

    [Header("Decal")]
    [SerializeField] private Vector3 velocidadRotacionDecal = new Vector3(0f, 180f, 0f);

    private Transform jugador;
    private Transform objetivoSeguimiento;
    private Coroutine cicloAtaque;

    private bool decalRotando;

    private Transform decal;
    private Material materialDecal;
    private string propiedadColorDecal;
    private float opacidadMaximaDecal = 1f;

    private void Awake()
    {
        InicializarDecal();
    }

    private void Start()
    {
        BuscarJugador();

        cicloAtaque = StartCoroutine(
            EjecutarCicloAtaque()
        );
    }

    private void InicializarDecal()
    {
        if (string.IsNullOrWhiteSpace(nombreObjetoDecal))
            return;

        GameObject objetoDecal =
            GameObject.Find(nombreObjetoDecal);

        if (objetoDecal == null)
        {
            Debug.LogWarning(
                "No se encontró el objeto del decal: " +
                nombreObjetoDecal,
                this
            );

            return;
        }

        decal = objetoDecal.transform;

        rendererDecal =
            objetoDecal.GetComponent<Renderer>();

        if (rendererDecal == null)
        {
            rendererDecal =
                objetoDecal.GetComponentInChildren<Renderer>(
                    true
                );
        }

        if (rendererDecal == null)
        {
            Debug.LogWarning(
                "El objeto del decal no tiene un Renderer: " +
                nombreObjetoDecal,
                this
            );

            return;
        }

        materialDecal = rendererDecal.material;

        if (materialDecal.HasProperty("_BaseColor"))
        {
            propiedadColorDecal = "_BaseColor";
        }
        else if (materialDecal.HasProperty("_Color"))
        {
            propiedadColorDecal = "_Color";
        }

        if (string.IsNullOrEmpty(propiedadColorDecal))
        {
            Debug.LogWarning(
                "El material del decal no tiene _BaseColor ni _Color.",
                this
            );

            return;
        }

        Color colorDecal =
            materialDecal.GetColor(propiedadColorDecal);

        opacidadMaximaDecal = colorDecal.a;

        EstablecerOpacidadDecal(0f);
    }

    private IEnumerator EjecutarCicloAtaque()
    {
        yield return new WaitForSeconds(
            Mathf.Max(0f, tiempoAntesDeActivar)
        );

        while (true)
        {
            EstablecerOpacidadDecal(1f);

            yield return MoverProgresivamenteAlJugador();

            yield return SeguirJugadorDuranteTiempo();

            yield return new WaitForSeconds(
                Mathf.Max(0f, tiempoDetenido)
            );

            LanzarAtaque();

            yield return DesvanecerDecalDuranteCooldown();
        }
    }

    private IEnumerator SeguirJugadorDuranteTiempo()
    {
        float tiempoTranscurrido = 0f;
        float duracionSeguimiento =
            Mathf.Max(0f, tiempoSeguimiento);

        decalRotando = true;

        while (tiempoTranscurrido < duracionSeguimiento)
        {
            if (!BuscarJugador())
            {
                decalRotando = false;
                yield break;
            }

            ActualizarPosicionSobreJugador();
            RotarDecal();

            tiempoTranscurrido += Time.deltaTime;
            yield return null;
        }

        ActualizarPosicionSobreJugador();
        decalRotando = false;
    }

    private void LanzarAtaque()
    {
        decalRotando = false;

        if (particulaAtaque != null)
        {
            ParticleSystem.MainModule moduloPrincipal =
                particulaAtaque.main;

            moduloPrincipal.loop = false;

            particulaAtaque.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            particulaAtaque.Play();
        }

        Vector3 centroImpacto =
            transform.position +
            desplazamientoAreaImpacto;

        Collider[] objetosImpactados =
            Physics.OverlapSphere(
                centroImpacto,
                Mathf.Max(0f, radioAreaImpacto),
                capasAfectadas,
                QueryTriggerInteraction.Collide
            );

        foreach (Collider objetoImpactado in objetosImpactados)
        {
            PlayerStats estadisticasJugador =
                objetoImpactado.GetComponentInParent<PlayerStats>();

            if (estadisticasJugador == null)
                continue;

            estadisticasJugador.RecibirDanio(dano);
            break;
        }
    }

    private bool BuscarJugador()
    {
        if (jugador == null)
        {
            GameObject objetoJugador =
                GameObject.FindGameObjectWithTag("Player");

            if (objetoJugador == null)
                return false;

            jugador = objetoJugador.transform;
        }

        objetivoSeguimiento =
            jugador.parent != null
                ? jugador.parent
                : jugador;

        return objetivoSeguimiento != null;
    }

    private void ActualizarPosicionSobreJugador()
    {
        if (objetivoSeguimiento == null)
            return;

        transform.position =
            objetivoSeguimiento.position +
            desplazamientoSobreJugador;

        transform.rotation =
            objetivoSeguimiento.rotation;
    }

    private void RotarDecal()
    {
        if (!decalRotando ||
            decal == null)
        {
            return;
        }

        Vector3 rotacionPorFrame =
            velocidadRotacionDecal *
            Time.deltaTime;

        decal.Rotate(
            rotacionPorFrame,
            Space.Self
        );
    }

    private IEnumerator DesvanecerDecalDuranteCooldown()
    {
        float duracionCooldown =
            Mathf.Max(0f, tiempoCooldown);

        float tiempoTranscurrido = 0f;

        while (tiempoTranscurrido < duracionCooldown)
        {
            float porcentaje =
                tiempoTranscurrido / duracionCooldown;

            float opacidad =
                1f - porcentaje;

            EstablecerOpacidadDecal(opacidad);

            tiempoTranscurrido += Time.deltaTime;
            yield return null;
        }

        EstablecerOpacidadDecal(0f);
    }

    private void EstablecerOpacidadDecal(float porcentaje)
    {
        if (materialDecal == null ||
            string.IsNullOrEmpty(propiedadColorDecal))
        {
            return;
        }

        Color colorDecal =
            materialDecal.GetColor(propiedadColorDecal);

        colorDecal.a =
            opacidadMaximaDecal *
            Mathf.Clamp01(porcentaje);

        materialDecal.SetColor(
            propiedadColorDecal,
            colorDecal
        );
    }

    private void OnDisable()
    {
        decalRotando = false;
        EstablecerOpacidadDecal(0f);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 centroImpacto =
            transform.position +
            desplazamientoAreaImpacto;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            centroImpacto,
            radioAreaImpacto
        );
    }

    private IEnumerator MoverProgresivamenteAlJugador()
    {
        if (!BuscarJugador())
            yield break;

        Vector3 posicionInicial =
            transform.position;

        Quaternion rotacionInicial =
            transform.rotation;

        float tiempoTranscurrido = 0f;
        float duracion =
            Mathf.Max(0f, duracionDesplazamientoInicial);

        decalRotando = true;

        while (tiempoTranscurrido < duracion)
        {
            if (!BuscarJugador())
            {
                decalRotando = false;
                yield break;
            }

            Vector3 posicionObjetivo =
                objetivoSeguimiento.position +
                desplazamientoSobreJugador;

            Quaternion rotacionObjetivo =
                objetivoSeguimiento.rotation;

            float porcentaje =
                tiempoTranscurrido / duracion;

            porcentaje = Mathf.SmoothStep(
                0f,
                1f,
                porcentaje
            );

            transform.position =
                Vector3.Lerp(
                    posicionInicial,
                    posicionObjetivo,
                    porcentaje
                );

            transform.rotation =
                Quaternion.Slerp(
                    rotacionInicial,
                    rotacionObjetivo,
                    porcentaje
                );

            RotarDecal();

            tiempoTranscurrido += Time.deltaTime;
            yield return null;
        }

        ActualizarPosicionSobreJugador();
        decalRotando = false;
    }
}