using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class HeldItem : MonoBehaviour
{
	public HoldableItem heldItem = null;
	[SerializeField]
	public GameObject hand;
	[Range(0.5f, 2f)]
	public float placeItemCheckRadius = 1.0f;
	[Range(0.5f, 2f)]
	public float pickupItemCheckRadius = 1.5f;
	[Range(0.5f, 5f)]
	public float reachDistance = 2.0f;
	[SerializeField]
	public Camera playerCamera;

	private static int sceneIndex = -1;
	private static bool sceneContainsHoldableItems = false;
	private HoldableItem lookingAtItem;
	private HoldableItem distanceCheck;
	private Collider[] lookingAtItems = new Collider[10];
	private InputAction pickupAction;
	private InputAction dropAction;


	void Start()
	{
		pickupAction = InputSystem.actions.FindAction("Player/Attack");
		dropAction = InputSystem.actions.FindAction("Player/Drop");
	}

	void Update()
	{
		if (sceneContainsHoldableItems)
		{
			TryGetLookingAtItem();
		}
	}

	//TODO: Add a small transparent ring around the center of the screen for drop hold time
	void FixedUpdate()
    {
		if (sceneIndex != SceneManager.GetActiveScene().buildIndex)
		{
			long ticks = DateTime.Now.Ticks;
			sceneContainsHoldableItems = GameObject.FindAnyObjectByType<HoldableItem>(FindObjectsInactive.Include) != null;
			Debug.Log("Scene Contains holdable Items: " + sceneContainsHoldableItems + ", took " + ((DateTime.Now.Ticks - ticks) / TimeSpan.TicksPerSecond) + " to evalutate.");
			sceneIndex = SceneManager.GetActiveScene().buildIndex;
		}

        if (sceneContainsHoldableItems && pickupAction != null && pickupAction.WasPerformedThisFrame())
		{
			if (heldItem == null)
			{
				TryPickupItemFromWorld();
			}
		}

		if (dropAction != null && dropAction.WasPerformedThisFrame())
		{
			if (heldItem != null)
			{
				TryPlaceItemInWorld();
			}
		}
	}

	private void TryGetLookingAtItem()
	{
		if (heldItem != null || playerCamera == null)
		{
			return;
		}

		Vector3 lookDir = playerCamera.transform.forward;
		RaycastHit lookSurface;
		bool lookHit = Physics.Raycast(playerCamera.transform.position, lookDir, out lookSurface, reachDistance, LayerMask.GetMask(new string[] { "Default", "Ground", "Interactable" }));

		if (lookHit)
		{
			if (Physics.OverlapSphereNonAlloc(lookSurface.point, pickupItemCheckRadius, lookingAtItems, LayerMask.GetMask(new string[] { "Interactable" })) > 0)
			{
				float closestDist = float.MaxValue;
				Collider closest = null;
				foreach (Collider c in lookingAtItems)
				{
					if (c == null)
					{
						continue;
					}

					if (c.TryGetComponent<HoldableItem>(out distanceCheck))
					{
						Vector3 cp = c.ClosestPoint(lookSurface.point);
						float dist = (cp - lookSurface.point).sqrMagnitude;

						if (closest == null)
						{
							closest = c;
							closestDist = dist;
						}
						else if (dist < closestDist)
						{
							closest = c;
							closestDist = dist;
						}
					}
				}

				distanceCheck = lookingAtItem;
				lookingAtItem = closest.GetComponent<HoldableItem>();
				if (distanceCheck != lookingAtItem)
				{
					Debug.Log("Looking At Item Changed to " + lookingAtItem.gameObject.name + "!");
				}
				return;
			}
		}
		else
		{
			if (Physics.OverlapSphereNonAlloc(playerCamera.transform.position + (reachDistance * playerCamera.transform.forward), pickupItemCheckRadius, lookingAtItems, LayerMask.GetMask(new string[] { "Interactable" })) > 0)
			{
				float closestDist = float.MaxValue;
				Collider closest = null;
				foreach (Collider c in lookingAtItems)
				{
					if (c == null)
					{  
						continue; 
					}

					if (c.TryGetComponent<HoldableItem>(out distanceCheck))
					{
						Vector3 cp = c.ClosestPoint(playerCamera.transform.position);
						float dist = (cp - playerCamera.transform.position).sqrMagnitude;

						if (closest == null)
						{
							closest = c;
							closestDist = dist;
						}
						else if (dist < closestDist)
						{
							closest = c;
							closestDist = dist;
						}
					}
				}

				distanceCheck = lookingAtItem;
				lookingAtItem = closest.GetComponent<HoldableItem>();
				if (distanceCheck != lookingAtItem)
				{
					Debug.Log("Looking At Item Changed to " + lookingAtItem.gameObject.name + "!");
				}
				return;
			}
		}

		if (lookingAtItem != null)
		{
			lookingAtItem = null;
			Debug.Log("Looking At Item Changed to null!");
		}
	}

	private void TryPlaceItemInWorld()
	{
		if (heldItem == null || playerCamera == null)
		{
			return;
		}

		//Vector3 lookDir = playerCamera.transform.forward;
		//RaycastHit lookSurface;
		//bool lookHit = Physics.Raycast(playerCamera.transform.position, lookDir, out lookSurface, 15.0f, LayerMask.GetMask(new string[] { "Ground" }));

		//if (lookHit)
		//{

		//}

		sceneContainsHoldableItems = true;
	}

	private void TryPickupItemFromWorld()
	{
		Debug.Log("Trying to pick up item!");
		if (heldItem != null || playerCamera == null || lookingAtItem == null)
		{
			if (heldItem != null)
			{
				Debug.LogError("HeldItem is null");
			}
			if (playerCamera == null)
			{
				Debug.LogError("playerCamera is null");
			}
			if (lookingAtItem == null)
			{
				Debug.LogError("lookingAtItem is null");
			}
			return;
		}

		heldItem = lookingAtItem;

		if (heldItem.rb != null && heldItem.TryGetComponent<Rigidbody>(out Rigidbody irb))
		{
			//Will have to re-add the component to the game item upon dropping it later
			Destroy(irb);
		}
		if (heldItem.TryGetComponent<Collider>(out Collider ic))
		{
			ic.enabled = false;
		}

		Vector3 prefFacing = heldItem.preferredFacingDirection.normalized;
		Quaternion targetRotation = Quaternion.LookRotation(heldItem.gameObject.transform.TransformVector(prefFacing), hand.transform.up);
		heldItem.gameObject.transform.SetParent(hand.transform, true);
		heldItem.gameObject.transform.SetPositionAndRotation(hand.transform.position, targetRotation);

		heldItem.StartCooldown();
		
		//Recalculate sceneContainsHoldableItems
		//sceneIndex = -999;

		Debug.Log("Picked up item " + heldItem.gameObject.name);
	}

	void OnDrawGizmos()
	{
		Gizmos.color = Color.darkGoldenRod;

		if (playerCamera != null)
		{
			Gizmos.DrawLine(playerCamera.transform.position, playerCamera.transform.position + (reachDistance * playerCamera.transform.forward));

			Vector3 lookDir = playerCamera.transform.forward;
			RaycastHit lookSurface;
			bool lookHit = Physics.Raycast(playerCamera.transform.position, lookDir, out lookSurface, reachDistance, LayerMask.GetMask(new string[] { "Default", "Ground", "Interactable" }));

			if (lookHit)
			{
				Gizmos.DrawWireSphere(lookSurface.point, pickupItemCheckRadius);
			}
			else
			{
				Gizmos.DrawWireSphere(playerCamera.transform.position + (reachDistance * playerCamera.transform.forward), pickupItemCheckRadius);
			}
		}
	}
}
