using System;
using UnityEngine;

public class CameraBobDriver : MonoBehaviour
{
	Rigidbody player;
	PlayerMovementDriver playerMovement;
	Transform camera;

	//[Range(0.2f, 2f)]
	//public float stepDistance = 0.4f;
	[Range(0.01f, 0.5f)]
	public float swayDistance = 0.01f;

	private float distTraveled = 0f;
	private float acceleration = 0f;
	Vector3 origin;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = this.gameObject.GetComponent<Rigidbody>();
		playerMovement = this.gameObject.GetComponent<PlayerMovementDriver>();
		camera = GameObject.FindGameObjectWithTag("CameraBob").transform;
		origin = camera.localPosition;
    }

    // Update is called once per frame
    void Update()
    {
		if (playerMovement.GetCurrentHorizonalState() == MovementStates.WALK || playerMovement.GetCurrentHorizonalState() == MovementStates.SPRINT 
				&& playerMovement.GetCurrentVerticalState() == MovementStates.GROUNDED)
		{
			distTraveled += player.linearVelocity.magnitude * Time.deltaTime * 3f;

			//Cosine wave has twice the period (gap between vertical peaks) of the Sine wave to prevent awkward circles
			float yOffset = Mathf.Sin(distTraveled) * swayDistance;
			float xOffset = Mathf.Cos(distTraveled / 2f) * swayDistance;

			Vector3 targetPos = origin;
			targetPos += yOffset * Vector3.up;
			targetPos += xOffset * Vector3.right;

			float maxSpeed = playerMovement.GetCurrentHorizonalState().MaxSpeed;
			Debug.Log(acceleration + ", Total = " + (Time.deltaTime * (90f * Mathf.Min(acceleration, 1f)) * (player.linearVelocity.magnitude / maxSpeed)));
			camera.localPosition = Vector3.MoveTowards(camera.localPosition, targetPos, Time.deltaTime * (45f * Mathf.Min(acceleration, 2f)) * (player.linearVelocity.magnitude / maxSpeed));

			acceleration += Time.fixedDeltaTime / 4f;
		}
		else
		{
			camera.localPosition = Vector3.MoveTowards(camera.localPosition, origin, Time.deltaTime);
			distTraveled = 0f;
			acceleration = 0f;
		}
    }

}
