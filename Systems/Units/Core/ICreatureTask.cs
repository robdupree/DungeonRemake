// DK/Tasks/ICreatureTask.cs
using UnityEngine;

namespace DK.Tasks
{
    public interface ICreatureTask
    {
        void OnEnter(DK.CreatureAI ai);
        bool UpdateTask(DK.CreatureAI ai); // return true => finished
        void OnExit(DK.CreatureAI ai);
    }
}
