using UnityEngine;

[DisallowMultipleComponent]
public class PairedRelativeTeleport : MonoBehaviour
{
	[SerializeField]
	public string playerTagName;
	[SerializeField]
	public BoxCollider pairedRelativeTrigger;
	[SerializeField]
	public bool flipX = false;
	[SerializeField]
	public bool flipZ = false;

	private BoxCollider trigger;
	private GameObject playerInTrigger;

    
	//TODO: add a configurable delay w/ animation for the teleport
    void Start()
    {		
        trigger = this.gameObject.GetComponent<BoxCollider>();
		playerInTrigger = null;
    }

	void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.tag == playerTagName)
		{
			playerInTrigger = other.gameObject;
		}
	}

	void OnTriggerExit(Collider other)
	{
		if (other.gameObject.tag == playerTagName)
		{
			playerInTrigger = null;
		}
	}

	public void TryRelativePlayerTeleport()
	{
		if (playerInTrigger != null && pairedRelativeTrigger != null)
		{
			Vector3 currOffset = playerInTrigger.transform.position - trigger.transform.position;

			if (flipX)
			{
				currOffset.x *= -1;
			}

			if (flipZ)
			{
				currOffset.z *= -1;
			}

			playerInTrigger.transform.position = pairedRelativeTrigger.transform.position + currOffset;
		}
	}

	public bool IsPlayerInPrt()
	{
		return this.playerInTrigger != null;
	}

	private void OnDrawGizmos()
	{
		if (playerInTrigger != null && pairedRelativeTrigger != null)
		{
			Vector3 currOffset = playerInTrigger.transform.position - trigger.transform.position;
			if (flipX)
			{
				currOffset.x *= -1;
			}
			if (flipZ)
			{
				currOffset.z *= -1;
			}

			Gizmos.color = Color.indigo;
			Gizmos.DrawLine(trigger.transform.position, playerInTrigger.transform.position);

			Gizmos.color = Color.hotPink;
			Gizmos.DrawCube(pairedRelativeTrigger.transform.position + currOffset + Vector3.up, new Vector3(1f, 2f, 1f));
		}
	}
}
