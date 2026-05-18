using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void StartGame()
    {
        Debug.Log("Start 버튼 클릭됨");

        SceneManager.LoadScene("Scene_A");
    }

    public void ExitGame()
    {
        Debug.Log("Exit 버튼 클릭됨");

        Application.Quit();
    }
}