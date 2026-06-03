using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using TruOS.Features.Hardware.Executables;
using UnityEngine;

namespace TruOS.Features.Hardware.UniversalRobots
{
    public class UrUnity : MonoBehaviour
    {
        [SerializeField] private string _urIp;

        private UrControl _ur;

        private void Start()
        {
            IPAddress ip = IPAddress.Parse(_urIp);
            _ur = new(ip, false, true, false, false);
            _ur.Start();
        }

        private void OnApplicationQuit()
        {
            _ur.Stop();
        }

        public List<RobotProgram> GetPrograms()
        {
            return _ur.URPrograms;
        }

        public string GetLoadedProgram()
        {
            return _ur.GetLoadedProgram();
        }

        public string GetProgramState()
        {
            return GetProgramWithState().state;
        }

        public (string program, string state) GetProgramWithState()
        {
            string result = _ur.GetProgramState();
            string[] split = result.Split(' ');

            if (split.Length != 2)
            {
                Debug.LogError($"Unexpected result to UR program state request: {result}");
                return (string.Empty, string.Empty);
            }

            return (split[1], split[0]);
        }

        public IEnumerator RunProgram(string program)
        {
            Task task = Task.Run(delegate ()
            {
                _ur.RunUrProgram(program,
                delegate (bool s, string r)
                    {
                        if (s)
                        {
                            Debug.Log($"UR program {program} finished. {r}");
                        }
                        else
                        {
                            Debug.LogError($"UR program {program} problem. {r}");
                        }
                    });
            });

            yield return new WaitUntil(delegate () { return task.IsCompleted; });
        }
    }
}