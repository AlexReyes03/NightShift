using UnityEngine;

// Marca un pilar de la arena del jefe. Si el Paciente Cero choca con él durante la embestida
// queda aturdido 3 s (GDD §13). BossSetup lo agrega a cada Marker_Pillar_* junto con su collider.
public class BossPillar : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.18f, 0.8f, 0.44f, 0.6f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 2f, new Vector3(1.6f, 4f, 1.6f));
    }
}
