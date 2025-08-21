using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Navigation {
    public class NavigationHandle  {

        public NavigationAgent agent;
        public NavigationPath path;
        public bool done { get { if (path.done) { context?.PopStatus(); context = null; return true;  } else { context?.ChangeStatus(path.status.ToString()); return false;  } } }
        public bool aborded { get { return path.aborted; } }

        public float progress;
        private Mission context;


        public NavigationHandle (NavigationAgent agent, NavigationPath path, Mission context) {
            this.agent = agent;
            this.path = path;
            this.context = context;
            context?.PushSatus("Start Navigation");
        }

        public void Abort() {
            agent.Stop();
            context?.PopStatus(); 
            context = null;
        }
    }
}