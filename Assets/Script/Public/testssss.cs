using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class testssss : MonoBehaviour
{

    [System.Serializable]
    public class AgentType
    {
        public string name;
        public string level;
        public GameObject bar;
    }

    public List<AgentType> agentType = new List<AgentType>();
}
