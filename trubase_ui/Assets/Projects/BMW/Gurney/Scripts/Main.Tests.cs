using UnityEngine;

namespace TruOS.Projects.BMW.Gurney
{
    public partial class Main
    {
        [ContextMenu("Start Test1")]
        private void StartTPTest1()
        {
            _urDriver.UrControl.RunUrProgram("bmw/test1", (success, error) =>
            {
                Debug.Log($"Start TP Program 'test1' callback: success={success}, error={error}");
            });
        }

        [ContextMenu("Start Test2")]
        private void StartTPTest2()
        {
            string response = _urDriver.UrControl.DashboardClient.SendMessage("list programs");
            Debug.Log($"Available programs:\n{response}");
            _urDriver.UrControl.RunUrProgram("bmw/test2", (success, error) =>
            {
                Debug.Log($"Start TP Program 'test2' callback: success={success}, error={error}");
            });
        }
    }
}
