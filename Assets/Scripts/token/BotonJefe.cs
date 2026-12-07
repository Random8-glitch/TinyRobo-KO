using UnityEngine;
using UnityEngine.UI;

public class BotonJefe : MonoBehaviour
{
    [SerializeField] private int indiceJefe;
    [SerializeField] private Button boton;

    private void Awake()
    {
        if (boton == null)
            boton = GetComponent<Button>();
    }

    private void Start()
    {
        if (TokenManager.Instance == null)
        {
            Debug.LogWarning(
                "BotonJefe: no existe un TokenManager en la escena.",
                this
            );

            return;
        }

        TokenManager.Instance.TokensEnemigosCambiados +=
            ActualizarEstado;

        if (boton != null)
        {
            boton.onClick.AddListener(
                IntentarTransportarJugador
            );
        }

        ActualizarEstado(
            TokenManager.Instance.CantidadTokenEnemigos
        );
    }

    private void OnDestroy()
    {
        if (TokenManager.Instance != null)
        {
            TokenManager.Instance.TokensEnemigosCambiados -=
                ActualizarEstado;
        }

        if (boton != null)
        {
            boton.onClick.RemoveListener(
                IntentarTransportarJugador
            );
        }
    }

    private void ActualizarEstado(int cantidadTokens)
    {
        if (boton == null || TokenManager.Instance == null)
            return;

        boton.interactable =
            TokenManager.Instance.EstaJefeDesbloqueado(indiceJefe);
    }

    private void IntentarTransportarJugador()
    {
        if (TokenManager.Instance == null)
            return;

        bool escenaCargada =
            TokenManager.Instance.IntentarCargarJefe(indiceJefe);

        if (!escenaCargada)
        {
            Debug.LogWarning(
                "BotonJefe: el jefe no está desbloqueado o no tiene una escena asignada.",
                this
            );
        }
    }
}