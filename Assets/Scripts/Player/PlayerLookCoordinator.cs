using Unity.Cinemachine;
using UnityEngine;

public class PlayerLookCoordinator : MonoBehaviour
{
	[Range(0.0f, 1.0f)]
	public float responsiveness = 0.8f;
	[Range(0.5f, 4f)]
	public float sensitivity = 2f;
	[Range(0.001f, 1.0f)]
	public float turnTime = 0.1f;

	Rigidbody player;
	Transform playerCamera;
	CinemachineInputAxisController cameraSettings;

	// Start is called once before the first execution of Update after the MonoBehaviour is created
	void Start()
	{
		player = this.gameObject.GetComponent<Rigidbody>();

		playerCamera = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<Camera>().transform;
		cameraSettings = GameObject.FindGameObjectWithTag("ActiveCamera").GetComponent<CinemachineInputAxisController>();

		SetCameraSettings();
	}

	void SetCameraSettings()
	{
		cameraSettings.Controllers.ForEach(x => x.Input.Gain *= sensitivity);
		cameraSettings.Controllers.ForEach(x => 
		{ 
			x.Driver.AccelTime = 1.1f - responsiveness; 
			x.Driver.DecelTime = 1.1f - responsiveness;
		});
	}

	/// <summary>
	/// Resets all sensitivity values to 1 or negative 1, preserving flipped input directions.
	/// </summary>
	public void ResetCameraSensitivity()
	{
		cameraSettings.Controllers.ForEach(x => x.Input.Gain /= Mathf.Abs(x.Input.Gain));
	}

	public void CameraSettingsChanged()
	{
		ResetCameraSensitivity();
		SetCameraSettings();
	}

	//Done on Update instead of FixedUpdate because it only affects visual objects, not physics related.
	void FixedUpdate()
	{
		//Get the y axis of our camera rotation for the rotation of the player body on the horizontal axis
		float y = playerCamera.rotation.eulerAngles.y;

		//No need to rotate if we're already facing the correct direction
		if (Mathf.Abs(player.transform.eulerAngles.y - y) > 0.5f)
		{
			//Set the Euler Angles of the player transform to our rotation vector, which visually rotates our body
			Vector3 lerpedAngles = Vector3.zero;

			lerpedAngles.x = player.transform.eulerAngles.x;
			lerpedAngles.y = playerCamera.rotation.eulerAngles.y;
			lerpedAngles.z = player.transform.eulerAngles.z;

			Quaternion targetRotation = Quaternion.RotateTowards(player.rotation, Quaternion.Euler(lerpedAngles), 1f / turnTime * Time.fixedDeltaTime);
			player.transform.eulerAngles = lerpedAngles;
		}
	}

	void OnDrawGizmos()
	{
		Transform t = this.gameObject.transform;
		Gizmos.color = Color.aquamarine;
		Gizmos.DrawLine(t.position, t.position + t.forward);
	}
}
