using UnityEngine;
using UnityEngine.SceneManagement; // •K{

public class ReturnToMap : MonoBehaviour
{

    public string mapSceneName = "stagechoose";

    // ƒ{ƒ^ƒ“‚É“o˜^‚·‚é‹@”\
    public void GoBack()
    {
        SceneManager.LoadScene(mapSceneName);
    }
}