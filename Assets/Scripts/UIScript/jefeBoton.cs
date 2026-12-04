using UnityEngine;
using UnityEngine.UI;

public class jefeBoton : MonoBehaviour
{
    [Header("Configuración del jefe")]
    [SerializeField, Min(0)] private int indiceJefe;

    [SerializeField] private Button boton;

    private void Awake()
    {
        if (boton == null)
            boton = GetComponent<Button>();

        if (boton != null)
            boton.interactable = false;
    }

    private void OnEnable()
    {
        if (TokenManager.Instance == null)
            return;

        TokenManager.Instance.TokensEnemigosCambiados +=
            AlCambiarCantidadDeTokens;

        ActualizarEstado();
    }

    private void OnDisable()
    {
        if (TokenManager.Instance == null)
            return;

        TokenManager.Instance.TokensEnemigosCambiados -=
            AlCambiarCantidadDeTokens;
    }

    private void Start()
    {
        ActualizarEstado();
    }

    private void AlCambiarCantidadDeTokens(int cantidadTokens)
    {
        ActualizarEstado();
    }

    private void ActualizarEstado()
    {
        if (boton == null || TokenManager.Instance == null)
            return;

        boton.interactable =
            TokenManager.Instance.EstaJefeDesbloqueado(indiceJefe);
    }

    public void CargarJefe()
    {
        if (TokenManager.Instance == null)
            return;

        TokenManager.Instance.IntentarCargarJefe(indiceJefe);
    }
}