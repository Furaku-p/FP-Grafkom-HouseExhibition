using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RoomTriggerZone : MonoBehaviour
{
    [Header("Room Information")]
    [SerializeField] private string roomName = "Exhibition Room";
    [SerializeField] private string cgTopicTitle = "Computer Graphics Topic";
    [SerializeField] private bool isOutdoorZone = false;

    [TextArea(4, 10)]
    [SerializeField] private string lectureNotes = "";

    private BoxCollider triggerCollider;

    public string RoomName => roomName;
    public string CgTopicTitle => cgTopicTitle;
    public bool IsOutdoorZone => isOutdoorZone;
    public string LectureNotes => lectureNotes;

    private void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void Start()
    {
        if (triggerCollider == null)
        {
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && triggerCollider.bounds.Contains(player.transform.position + Vector3.up * 0.5f))
        {
            NotifyZoneEntered();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
        {
            return;
        }

        NotifyZoneEntered();
    }

    private void NotifyZoneEntered()
    {
        if (ExhibitionUIManager.Instance != null)
        {
            ExhibitionUIManager.Instance.SetActiveRoom(roomName, cgTopicTitle, lectureNotes);
        }

        if (WeatherAndParticleManager.Instance != null)
        {
            WeatherAndParticleManager.Instance.OnPlayerZoneChanged(roomName, isOutdoorZone);
        }
    }
}
