using UnityEngine;

namespace MotoVlogBeta.World
{
    public class HideoutZone : MonoBehaviour
    {
        public string hideoutName = "Esconderijo do Beco";

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<MotoVlogBeta.Vehicles.MotorcyclePhysics>() != null && Police.PoliceDispatchManager.Instance != null)
            {
                Police.PoliceDispatchManager.Instance.IsPlayerHiddenInHideout = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<MotoVlogBeta.Vehicles.MotorcyclePhysics>() != null && Police.PoliceDispatchManager.Instance != null)
            {
                Police.PoliceDispatchManager.Instance.IsPlayerHiddenInHideout = false;
            }
        }
    }
}
