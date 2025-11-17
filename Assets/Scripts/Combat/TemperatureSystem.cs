using UnityEngine;
using System.Linq;

namespace FirePillar.Combat
{
    public class TemperatureSystem : MonoBehaviour
    {
        public int ColdDamagePerTurn = 2;
        public int HeatDamagePerTurn = 1;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
                ApplyEnvironmentalEffects();
        }

        public void ApplyEnvironmentalEffects()
        {
            foreach (var u in GameObject.FindObjectsOfType<Unit>().Where(u => u.CurrentTile != null))
            {
                float temp = u.CurrentTile.Temperature;
                if (temp > 1.5f && !u.IsFireImmune) u.ReceiveDamage(HeatDamagePerTurn);
                if (temp < -1.5f) u.ReceiveDamage(ColdDamagePerTurn);
            }
        }
    }
}
