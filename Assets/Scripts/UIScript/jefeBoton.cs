using UnityEngine;

public class jefeBoton : MonoBehaviour
{
    [SerializeField, Min(0)] private int indiceJefe;

    public void Starter()
    {
        if (TokenManager.Instance == null)
            return;

        TokenManager.Instance.IntentarCargarJefe(indiceJefe);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
