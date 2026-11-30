using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public abstract class HoldableItem : MonoBehaviour
{
	[Range(0.1f, 5f)]
	public float ItemCooldown = 0.15f;
	[SerializeField]
	public Vector3 preferredFacingDirection = Vector3.forward;
	private InputAction useAction;
	public Rigidbody rb;
	
	private void Start()
	{
		rb = this.gameObject.GetComponent<Rigidbody>();
	}

	void FixedUpdate()
	{
		if (useAction != null && useAction.WasPressedThisFrame())
		{
			UseItem();
		}
	}

	public abstract void UseItem();

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.firebrick;
		Gizmos.DrawLine(gameObject.transform.position, gameObject.transform.position + preferredFacingDirection);
	}
}
