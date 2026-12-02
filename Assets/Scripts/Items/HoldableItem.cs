using Unity.Android.Types;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public abstract class HoldableItem : MonoBehaviour
{
	[Range(0f, 5f)]
	public float itemCooldown = 0.15f;
	[SerializeField]
	public Vector3 preferredFacingDirection = Vector3.forward;
	[HideInInspector]
	public InputAction useAction;
	public Rigidbody rb;
	private float currCooldown = 0f;
	
	private void Start()
	{
		rb = Rigidbody.Instantiate(this.gameObject.GetComponent<Rigidbody>());
	}

	void FixedUpdate()
	{
		if (currCooldown > 0)
		{
			currCooldown -= Time.fixedDeltaTime;
		}

		if (useAction != null && useAction.WasPressedThisFrame() && currCooldown <= 0f)
		{
			UseItem();
		}
	}

	public abstract void UseItem();

	public void StartCooldown()
	{
		currCooldown = itemCooldown;
	}

	private void OnDrawGizmosSelected()
	{
		if (preferredFacingDirection != Vector3.zero)
		{
			Gizmos.color = Color.darkRed;
			Gizmos.DrawLine(gameObject.transform.position, gameObject.transform.position + gameObject.transform.TransformVector(preferredFacingDirection.normalized).normalized);
		}
	}
}
