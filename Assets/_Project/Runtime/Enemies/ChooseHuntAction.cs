using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>One synchronous guarded choice. Unity's Try In Order owns the priority.</summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Choose Hunt Response", story: "If [Signal] choose [Response] for [Decision]",
        category: "Action/Sphere Corridor", id: "37bf2cf64eb847918701818dad01ff9a")]
    public sealed partial class ChooseHuntAction : Unity.Behavior.Action
    {
        [SerializeReference] public BlackboardVariable<bool> Signal;
        [SerializeReference] public BlackboardVariable<HuntPhase> Response;
        [SerializeReference] public BlackboardVariable<HuntPhase> Decision;

        protected override Status OnStart()
        {
            if (!Signal.Value) return Status.Failure;
            Decision.Value = Response.Value;
            return Status.Success;
        }
    }
}
