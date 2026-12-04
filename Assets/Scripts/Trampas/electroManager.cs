using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PasoPatronElectro
{
    [Min(1)]
    public int jerarquia = 1;

    [Min(0f)]
    public float tiempoActivo = 3f;

    [Min(0f)]
    public float tiempoEspera = 1f;
}

public class electroManager : MonoBehaviour
{
    [Header("Búsqueda de trampas")]
    [SerializeField] private string tagTrampas = "ElectroTrampa";

    [Header("Patrón de activación")]
    [SerializeField] private PasoPatronElectro[] patron;

    [Header("Configuración")]
    [SerializeField] private bool repetirPatron = true;
    [SerializeField] private bool iniciarAutomaticamente = true;

    private ElectroTrampasPatrones[] trampas;
    private Coroutine patronActual;

    private void Start()
    {
        BuscarTrampasPorTag();

        if (iniciarAutomaticamente)
            IniciarPatron();
    }

    public void BuscarTrampasPorTag()
    {
        GameObject[] objetosConTag =
            GameObject.FindGameObjectsWithTag(tagTrampas);

        List<ElectroTrampasPatrones> trampasEncontradas =
            new List<ElectroTrampasPatrones>();

        foreach (GameObject objeto in objetosConTag)
        {
            ElectroTrampasPatrones trampa =
                objeto.GetComponent<ElectroTrampasPatrones>();

            if (trampa != null &&
                !trampasEncontradas.Contains(trampa))
            {
                trampasEncontradas.Add(trampa);
            }
        }

        trampas = trampasEncontradas.ToArray();
    }

    public void IniciarPatron()
    {
        DetenerPatron();

        if (trampas == null ||
            trampas.Length == 0)
        {
            BuscarTrampasPorTag();
        }

        patronActual = StartCoroutine(
            EjecutarPatron()
        );
    }

    public void DetenerPatron()
    {
        if (patronActual != null)
        {
            StopCoroutine(patronActual);
            patronActual = null;
        }

        DesactivarTodasLasTrampas();
    }

    private IEnumerator EjecutarPatron()
    {
        if (patron == null ||
            patron.Length == 0)
        {
            yield break;
        }

        DesactivarTodasLasTrampas();

        int indicePaso = 0;

        while (repetirPatron ||
               indicePaso < patron.Length)
        {
            PasoPatronElectro pasoActual =
                patron[indicePaso];

            ActivarPorJerarquia(
                pasoActual.jerarquia
            );

            yield return new WaitForSeconds(
                Mathf.Max(0f, pasoActual.tiempoActivo)
            );

            DesactivarPorJerarquia(
                pasoActual.jerarquia
            );

            yield return new WaitForSeconds(
                Mathf.Max(0f, pasoActual.tiempoEspera)
            );

            indicePaso++;

            if (indicePaso >= patron.Length)
                indicePaso = 0;
        }

        patronActual = null;
    }

    private void ActivarPorJerarquia(int jerarquia)
    {
        if (trampas == null)
            return;

        foreach (ElectroTrampasPatrones trampa in trampas)
        {
            if (trampa == null)
                continue;

            if (trampa.ObtenerJerarquia() == jerarquia)
                trampa.ActivarDesdeManager();
        }
    }

    private void DesactivarPorJerarquia(int jerarquia)
    {
        if (trampas == null)
            return;

        foreach (ElectroTrampasPatrones trampa in trampas)
        {
            if (trampa == null)
                continue;

            if (trampa.ObtenerJerarquia() == jerarquia)
                trampa.DesactivarDesdeManager();
        }
    }

    private void DesactivarTodasLasTrampas()
    {
        if (trampas == null)
            return;

        foreach (ElectroTrampasPatrones trampa in trampas)
        {
            if (trampa != null)
                trampa.DesactivarDesdeManager();
        }
    }
}
