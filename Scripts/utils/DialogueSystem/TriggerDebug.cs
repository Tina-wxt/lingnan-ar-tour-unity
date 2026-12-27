using System;
using UnityEngine;

namespace DialogueSystem
{
    public class TriggerDebug:MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            print("进入碰撞碰撞体区域"+other.name);
        }
    }
}