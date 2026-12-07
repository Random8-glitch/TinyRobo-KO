using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class SistemaDialogos : MonoBehaviour
{
    [System.Serializable]
    public class LineaDialogo
    {
        public string nombrePersonaje;

        [TextArea(3, 6)]
        public string texto;

        public Sprite imagenPersonaje;

        [Header("Animaciones")]
        public bool activarSaltoPersonaje = true;
        public bool activarMovimientoLateral = false;
        public bool activarAgitacion = false;
        public bool activarFadePersonaje = false;
    }

    [Header("UI")]
    [SerializeField] private GameObject uiDialogo;
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private TMP_Text textoDialogo;
    [SerializeField] private Image imagenPersonajeUI;
    [SerializeField] private Image imagenPersonajeUISecundaria;

    [Header("Dialogos")]
    [SerializeField] private LineaDialogo[] dialogos;

    [Header("Interaccion")]
    [SerializeField] private KeyCode teclaInteractuar = KeyCode.E;
    [SerializeField] private string tagJugador = "Player";

    [Header("Texto progresivo")]
    [SerializeField] private float velocidadTexto = 0.04f;

    [Header("Opciones")]
    [SerializeField] private bool iniciarAlComenzarEscena = false;
    [SerializeField] private bool pausarJuegoDuranteDialogo = true;

    [Header("Animaciones de personaje")]
    [SerializeField] private bool activarSaltoPersonaje = true;

    [Tooltip("Altura del salto en píxeles.")]
    [SerializeField, Min(0f)] private float alturaSaltoPersonaje = 25f;

    [Tooltip("Duración del salto en segundos.")]
    [SerializeField, Min(0.01f)] private float duracionSaltoPersonaje = 0.25f;

    [Tooltip("Distancia horizontal del movimiento lateral en píxeles.")]
    [SerializeField, Min(0f)] private float distanciaMovimientoLateral = 35f;

    [Tooltip("Duración del movimiento lateral en segundos.")]
    [SerializeField, Min(0.01f)] private float duracionMovimientoLateral = 0.5f;

    [Tooltip("Intensidad de la agitación en grados.")]
    [SerializeField, Min(0f)] private float intensidadAgitacion = 8f;

    [Tooltip("Duración de la agitación en segundos.")]
    [SerializeField, Min(0.01f)] private float duracionAgitacion = 0.35f;

    [Tooltip("Duración del fade de personaje en segundos.")]
    [SerializeField, Min(0.01f)] private float duracionFadePersonaje = 0.5f;

    [Header("Escena al finalizar")]
    [SerializeField] private string escenaSiguiente;

    private bool jugadorCerca = false;
    private bool dialogoActivo = false;
    private bool escribiendoTexto = false;
    private bool animacionPersonajeActiva;

    private int indiceDialogo = 0;

    private Coroutine corrutinaTexto;
    private Coroutine corrutinaAnimacionPersonaje;
    private Coroutine corrutinaFadeImagen;

    private RectTransform rectTransformImagenPersonaje;
    private Vector2 posicionInicialImagenPersonaje;
    private Quaternion rotacionInicialImagenPersonaje;

    private float escalaTiempoAnterior = 1f;

    private bool imagenPersonajeInicializada;

    private void Start()
    {
        if (uiDialogo != null)
            uiDialogo.SetActive(false);

        if (imagenPersonajeUI != null)
        {
            rectTransformImagenPersonaje =
                imagenPersonajeUI.rectTransform;

            posicionInicialImagenPersonaje =
                rectTransformImagenPersonaje.anchoredPosition;

            rotacionInicialImagenPersonaje =
                rectTransformImagenPersonaje.localRotation;
        }

        if (iniciarAlComenzarEscena)
        {
            IniciarDialogo();
        }
    }

    private void Update()
    {
        if (dialogoActivo)
        {
            if (animacionPersonajeActiva)
                return;

            if (TeclaInteractuarPresionada())
            {
                if (escribiendoTexto)
                {
                    MostrarTextoCompleto();
                }
                else
                {
                    AvanzarDialogo();
                }
            }

            return;
        }

        if (jugadorCerca && TeclaInteractuarPresionada())
        {
            IniciarDialogo();
        }
    }

    private bool TeclaInteractuarPresionada()
    {
        if (Keyboard.current == null)
            return false;

        switch (teclaInteractuar)
        {
            case KeyCode.E:
                return Keyboard.current.eKey.wasPressedThisFrame;

            case KeyCode.F:
                return Keyboard.current.fKey.wasPressedThisFrame;

            case KeyCode.Q:
                return Keyboard.current.qKey.wasPressedThisFrame;

            case KeyCode.Space:
                return Keyboard.current.spaceKey.wasPressedThisFrame;

            case KeyCode.Return:
                return Keyboard.current.enterKey.wasPressedThisFrame;

            case KeyCode.Y:
                return Keyboard.current.yKey.wasPressedThisFrame;

            case KeyCode.N:
                return Keyboard.current.nKey.wasPressedThisFrame;

            default:
                return false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(tagJugador))
        {
            jugadorCerca = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(tagJugador))
        {
            jugadorCerca = false;
        }
    }

    public void IniciarDialogo()
    {
        if (dialogoActivo || dialogos == null || dialogos.Length == 0)
            return;

        dialogoActivo = true;
        indiceDialogo = 0;

        if (uiDialogo != null)
            uiDialogo.SetActive(true);

        if (pausarJuegoDuranteDialogo)
        {
            escalaTiempoAnterior = Time.timeScale;
            Time.timeScale = 0f;
        }

        MostrarDialogo();
    }

    private void MostrarDialogo()
    {
        if (indiceDialogo >= dialogos.Length)
        {
            TerminarDialogo();
            return;
        }

        LineaDialogo linea = dialogos[indiceDialogo];

        // Mostrar nombre
        if (textoNombre != null)
            textoNombre.text = linea.nombrePersonaje;

        // Mostrar imagen del personaje
        if (linea.activarFadePersonaje &&
            imagenPersonajeInicializada &&
            imagenPersonajeUI != null &&
            imagenPersonajeUISecundaria != null)
        {
            IniciarFadePersonaje(linea.imagenPersonaje);
        }
        else
        {
            MostrarImagenPersonajeDirectamente(
                linea.imagenPersonaje
            );
        }

        imagenPersonajeInicializada = true;

        // Mostrar texto progresivamente
        if (corrutinaTexto != null)
            StopCoroutine(corrutinaTexto);

        corrutinaTexto = StartCoroutine(
            EscribirTexto(linea.texto)
        );

        if (linea.activarSaltoPersonaje)
        {
            IniciarSaltoPersonaje();
        }
        else
        {
            DetenerSaltoPersonaje();
        }

        IniciarAnimacionPersonaje(linea);
    }

    private IEnumerator EscribirTexto(string texto)
    {
        escribiendoTexto = true;
        textoDialogo.text = "";

        foreach (char letra in texto)
        {
            textoDialogo.text += letra;

            yield return new WaitForSecondsRealtime(
                velocidadTexto
            );
        }

        escribiendoTexto = false;
        corrutinaTexto = null;
    }

    private void MostrarTextoCompleto()
    {
        if (corrutinaTexto != null)
        {
            StopCoroutine(corrutinaTexto);
            corrutinaTexto = null;
        }

        textoDialogo.text = dialogos[indiceDialogo].texto;
        escribiendoTexto = false;
    }

    private void AvanzarDialogo()
    {
        if (animacionPersonajeActiva)
            return;

        indiceDialogo++;
        MostrarDialogo();
    }

    private void TerminarDialogo()
    {
        dialogoActivo = false;
        escribiendoTexto = false;

        if (corrutinaTexto != null)
        {
            StopCoroutine(corrutinaTexto);
            corrutinaTexto = null;
        }

        if (uiDialogo != null)
            uiDialogo.SetActive(false);

        if (pausarJuegoDuranteDialogo)
        {
            Time.timeScale = escalaTiempoAnterior;
        }

        if (!string.IsNullOrWhiteSpace(escenaSiguiente))
        {
            SceneManager.LoadScene(escenaSiguiente);
        }
        else
        {
            Debug.LogWarning(
                "SistemaDialogos: no se ha asignado una escena siguiente.",
                this
            );
        }
    }

    private void OnDisable()
    {
        if (corrutinaTexto != null)
        {
            StopCoroutine(corrutinaTexto);
            corrutinaTexto = null;
        }

        DetenerSaltoPersonaje();

        if (dialogoActivo && pausarJuegoDuranteDialogo)
        {
            Time.timeScale = escalaTiempoAnterior;
        }

        dialogoActivo = false;
        escribiendoTexto = false;
    }

    private void IniciarSaltoPersonaje()
    {
        if (rectTransformImagenPersonaje == null)
            return;

        DetenerSaltoPersonaje();

        animacionPersonajeActiva = true;

        corrutinaAnimacionPersonaje = StartCoroutine(
            SaltoPersonaje()
        );
    }

    private void DetenerSaltoPersonaje()
    {
        if (corrutinaAnimacionPersonaje != null)
        {
            StopCoroutine(corrutinaAnimacionPersonaje);
            corrutinaAnimacionPersonaje = null;
        }

        animacionPersonajeActiva = false;

        if (rectTransformImagenPersonaje != null)
        {
            rectTransformImagenPersonaje.anchoredPosition =
                posicionInicialImagenPersonaje;
        }
    }

    private IEnumerator SaltoPersonaje()
    {
        float tiempo = 0f;

        float duracion = Mathf.Max(
            duracionSaltoPersonaje,
            0.01f
        );

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracion
            );

            float altura = Mathf.Sin(
                progreso * Mathf.PI
            ) * alturaSaltoPersonaje;

            rectTransformImagenPersonaje.anchoredPosition =
                posicionInicialImagenPersonaje +
                Vector2.up * altura;

            yield return null;
        }

        rectTransformImagenPersonaje.anchoredPosition =
            posicionInicialImagenPersonaje;

        corrutinaAnimacionPersonaje = null;
        animacionPersonajeActiva = false;
    }

    private void IniciarAnimacionPersonaje(LineaDialogo linea)
    {
        if (rectTransformImagenPersonaje == null)
            return;

        DetenerAnimacionPersonaje();

        if (!linea.activarSaltoPersonaje &&
            !linea.activarMovimientoLateral &&
            !linea.activarAgitacion)
        {
            return;
        }

        animacionPersonajeActiva = true;

        corrutinaAnimacionPersonaje = StartCoroutine(
            AnimarPersonaje(linea)
        );
    }

    private void DetenerAnimacionPersonaje()
    {
        if (corrutinaAnimacionPersonaje != null)
        {
            StopCoroutine(corrutinaAnimacionPersonaje);
            corrutinaAnimacionPersonaje = null;
        }

        animacionPersonajeActiva = false;

        if (rectTransformImagenPersonaje != null)
        {
            rectTransformImagenPersonaje.anchoredPosition =
                posicionInicialImagenPersonaje;

            rectTransformImagenPersonaje.localRotation =
                rotacionInicialImagenPersonaje;
        }
    }

    private IEnumerator AnimarPersonaje(LineaDialogo linea)
    {
        float tiempo = 0f;

        float duracionSalto = linea.activarSaltoPersonaje
            ? Mathf.Max(duracionSaltoPersonaje, 0.01f)
            : 0f;

        float duracionMovimiento = linea.activarMovimientoLateral
            ? Mathf.Max(duracionMovimientoLateral, 0.01f)
            : 0f;

        float duracionAgitacionActual = linea.activarAgitacion
            ? Mathf.Max(duracionAgitacion, 0.01f)
            : 0f;

        float duracionTotal = Mathf.Max(
            duracionSalto,
            duracionMovimiento,
            duracionAgitacionActual
        );

        while (tiempo < duracionTotal)
        {
            tiempo += Time.unscaledDeltaTime;

            Vector2 posicion = posicionInicialImagenPersonaje;
            Quaternion rotacion = rotacionInicialImagenPersonaje;

            if (linea.activarSaltoPersonaje &&
                tiempo < duracionSalto)
            {
                float progresoSalto = Mathf.Clamp01(
                    tiempo / duracionSalto
                );

                float altura = Mathf.Sin(
                    progresoSalto * Mathf.PI
                ) * alturaSaltoPersonaje;

                posicion += Vector2.up * altura;
            }

            if (linea.activarMovimientoLateral &&
                tiempo < duracionMovimiento)
            {
                float progresoLateral = Mathf.Clamp01(
                    tiempo / duracionMovimiento
                );

                float desplazamiento = Mathf.Sin(
                    progresoLateral * Mathf.PI * 2f
                ) * distanciaMovimientoLateral;

                posicion += Vector2.right * desplazamiento;
            }

            if (linea.activarAgitacion &&
                tiempo < duracionAgitacionActual)
            {
                float progresoAgitacion = Mathf.Clamp01(
                    tiempo / duracionAgitacionActual
                );

                float rotacionZ = Mathf.Sin(
                    progresoAgitacion * Mathf.PI * 6f
                ) * intensidadAgitacion;

                rotacion *= Quaternion.Euler(
                    0f,
                    0f,
                    rotacionZ
                );
            }

            rectTransformImagenPersonaje.anchoredPosition = posicion;
            rectTransformImagenPersonaje.localRotation = rotacion;

            yield return null;
        }

        rectTransformImagenPersonaje.anchoredPosition =
            posicionInicialImagenPersonaje;

        rectTransformImagenPersonaje.localRotation =
            rotacionInicialImagenPersonaje;

        corrutinaAnimacionPersonaje = null;
        animacionPersonajeActiva = false;
    }

    private void MostrarImagenPersonajeDirectamente(Sprite nuevaImagen)
    {
        if (corrutinaFadeImagen != null)
        {
            StopCoroutine(corrutinaFadeImagen);
            corrutinaFadeImagen = null;
        }

        if (imagenPersonajeUI != null)
        {
            imagenPersonajeUI.sprite = nuevaImagen;
            imagenPersonajeUI.enabled = nuevaImagen != null;

            EstablecerAlphaImagen(
                imagenPersonajeUI,
                1f
            );
        }

        if (imagenPersonajeUISecundaria != null)
        {
            imagenPersonajeUISecundaria.enabled = false;

            EstablecerAlphaImagen(
                imagenPersonajeUISecundaria,
                0f
            );
        }
    }

    private void IniciarFadePersonaje(Sprite nuevaImagen)
    {
        if (corrutinaFadeImagen != null)
        {
            StopCoroutine(corrutinaFadeImagen);
        }

        corrutinaFadeImagen = StartCoroutine(
            FadePersonaje(nuevaImagen)
        );
    }

    private IEnumerator FadePersonaje(Sprite nuevaImagen)
    {
        imagenPersonajeUISecundaria.sprite = nuevaImagen;
        imagenPersonajeUISecundaria.enabled = nuevaImagen != null;

        EstablecerAlphaImagen(
            imagenPersonajeUI,
            1f
        );

        EstablecerAlphaImagen(
            imagenPersonajeUISecundaria,
            0f
        );

        float tiempo = 0f;
        float duracion = Mathf.Max(
            duracionFadePersonaje,
            0.01f
        );

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;

            float progreso = Mathf.Clamp01(
                tiempo / duracion
            );

            EstablecerAlphaImagen(
                imagenPersonajeUI,
                1f - progreso
            );

            EstablecerAlphaImagen(
                imagenPersonajeUISecundaria,
                progreso
            );

            yield return null;
        }

        imagenPersonajeUI.sprite = nuevaImagen;
        imagenPersonajeUI.enabled = nuevaImagen != null;

        EstablecerAlphaImagen(
            imagenPersonajeUI,
            1f
        );

        imagenPersonajeUISecundaria.enabled = false;

        EstablecerAlphaImagen(
            imagenPersonajeUISecundaria,
            0f
        );

        corrutinaFadeImagen = null;
    }

    private void EstablecerAlphaImagen(Image imagen, float alpha)
    {
        if (imagen == null)
            return;

        Color color = imagen.color;
        color.a = alpha;
        imagen.color = color;
    }
}