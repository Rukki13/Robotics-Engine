using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TruOS.Features.ObjectSelection
{
    public class ChangeScene : MonoBehaviour
    {
        [field: SerializeField]
        public int SceneIndex { get; set; }
        public void Change_Scene()
        {
            SceneManager.LoadScene(SceneIndex);
        }

        public void Update()
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                Change_Scene();
            }
        }
    }
}