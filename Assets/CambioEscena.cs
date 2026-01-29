using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class CambioEscena : MonoBehaviour
{
    [SerializeField] private string nombreEscena;

    void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;

        Button button1 = root.Q<Button>("Button1");
        Button button2 = root.Q<Button>("Button2");
        Button button3 = root.Q<Button>("Button3");

        if (button1 != null)
        {
            button1.clicked += CambiarEscena;
        }
    }

    private void CambiarEscena()
    {
        if (!string.IsNullOrEmpty(nombreEscena))
        {
            SceneManager.LoadScene(nombreEscena);
        }
        else
        {
            Debug.LogWarning("No se ha especificado el nombre de la escena en el inspector.");
        }
    }
}
