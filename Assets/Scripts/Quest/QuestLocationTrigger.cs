using UnityEngine;

namespace InfiniteLabyrinth.Quest
{
  /// <summary>
  /// Vùng Trigger báo cáo khi người chơi đặt chân tới một khu vực (VD: Cổng Làng Haven) cho QuestManager.
  /// </summary>
  [RequireComponent(typeof(Collider))]
  public class QuestLocationTrigger : MonoBehaviour
  {
    [Tooltip("Mã khu vực khớp với TargetLocationId trong QuestData (VD: haven_village)")]
    [SerializeField] private string locationId = "haven_village";

    public string LocationId => locationId;

    public Vector3 GetMarkerWorldPosition()
    {
      Collider col = GetComponent<Collider>();
      return col != null ? col.bounds.center : transform.position;
    }

    private void Awake()
    {
      Collider col = GetComponent<Collider>();
      if (col != null)
      {
        col.isTrigger = true;
      }
    }

    private void OnTriggerEnter(Collider other)
    {
      if (!other.CompareTag("Player")) return;

      QuestManager.EnsureInstance();
      if (QuestManager.HasInstance)
      {
        QuestManager.Instance.ReportLocationReached(locationId);
      }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
      Gizmos.color = new Color(0.2f, 0.9f, 0.5f, 0.25f);
      BoxCollider box = GetComponent<BoxCollider>();
      if (box != null)
      {
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(0.2f, 0.9f, 0.5f, 0.85f);
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.matrix = old;
      }
    }
#endif
  }
}
