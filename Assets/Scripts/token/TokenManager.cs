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
        if (Input.GetKeyDown(KeyCode.M))
        {
            AñadirTokenEnemigos();
        }
    }
}
