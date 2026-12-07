using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TokenManager : MonoBehaviour
{
    [Serializable]
    private class JefeDesbloqueable
    {
        [SerializeField] private string nombreJefe;
        [SerializeField] private string escenaJefe;
        [SerializeField, Min(0)] private int tokensNecesarios;

        public string EscenaJefe
        {
            get { return escenaJefe; }
        }

        public int TokensNecesarios
        {
            get { return tokensNecesarios; }
        }
    }

    public static TokenManager Instance { get; private set; }

    public event Action<int> TokensEnemigosCambiados;

    [Header("Tokens obtenidos")]
    [SerializeField]
    private TokenEnemigos tokenEnemigos =
        new TokenEnemigos();

    [Header("Jefes desbloqueables")]
    [SerializeField]
    private List<JefeDesbloqueable> jefes =
        new List<JefeDesbloqueable>();

    [Header("Pruebas")]
    [SerializeField] private bool modoPruebas;
    [SerializeField, Min(1)] private int cantidadTokenPrueba = 1;

    public int CantidadTokenEnemigos
    {
        get { return tokenEnemigos.cantidad; }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void AñadirTokenEnemigos(int cantidad = 1)
    {
        tokenEnemigos.Añadir(cantidad);

        TokensEnemigosCambiados?.Invoke(CantidadTokenEnemigos);
    }

    public void ReiniciarTokenEnemigos()
    {
        tokenEnemigos = new TokenEnemigos();

        TokensEnemigosCambiados?.Invoke(CantidadTokenEnemigos);
    }

    public bool GastarTokenEnemigos(int cantidad)
    {
        if (modoPruebas)
        {
            Debug.Log(
                "TokenManager: modo pruebas activo. " +
                "Los tokens no se gastarán."
            );

            return CantidadTokenEnemigos >= cantidad;
        }

        bool seGastaronTokens = tokenEnemigos.Gastar(cantidad);

        if (seGastaronTokens)
            TokensEnemigosCambiados?.Invoke(CantidadTokenEnemigos);

        return seGastaronTokens;
    }

    public bool EstaJefeDesbloqueado(int indiceJefe)
    {
        if (!IndiceJefeValido(indiceJefe))
            return false;

        return CantidadTokenEnemigos >=
            jefes[indiceJefe].TokensNecesarios;
    }

    public bool IntentarCargarJefe(int indiceJefe)
    {
        if (!IndiceJefeValido(indiceJefe))
            return false;

        if (!EstaJefeDesbloqueado(indiceJefe))
            return false;

        string escenaJefe = jefes[indiceJefe].EscenaJefe;

        if (string.IsNullOrWhiteSpace(escenaJefe))
            return false;

        SceneManager.LoadScene(escenaJefe);
        return true;
    }

    private bool IndiceJefeValido(int indiceJefe)
    {
        return indiceJefe >= 0 &&
            indiceJefe < jefes.Count;
    }

    private void Update()
    {
        if (modoPruebas)
        {
            tokenEnemigos = new TokenEnemigos();
            tokenEnemigos.Añadir(cantidadTokenPrueba);

            TokensEnemigosCambiados?.Invoke(CantidadTokenEnemigos);

            modoPruebas = false;
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            AñadirTokenEnemigos();
        }
    }

    public void AñadirTokenDePrueba()
    {
        if (!modoPruebas)
            return;

        AñadirTokenEnemigos(cantidadTokenPrueba);

        Debug.Log(
            "TokenManager: se añadieron " +
            cantidadTokenPrueba +
            " token(s) de prueba."
        );
    }
}
