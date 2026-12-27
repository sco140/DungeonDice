using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDice
{
    public class StartGameBtn : MonoBehaviour
    {
        public void StartGame()
        {
            SceneManager.LoadScene("MapPrototype");
        }
    }
}
