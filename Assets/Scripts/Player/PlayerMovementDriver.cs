using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovementDriver : MonoBehaviour
{
	[SerializeField]
	public Transform playerCamera;
	InputAction movement;
	InputAction jump;
	InputAction crouch;
	InputAction sprint;
	MovementStates currentHorizontalState;
	MovementStates currentVerticalState;
	Rigidbody player;

	[Range(0.1f, 2f)]
	public float jumpHeight = 1.2f;

	[Range(15f, 75f)]
	public float maxWalkableSlope = 45f;
	private float minSlope = 10f;

	private int _curFrame = 0;
	private float _jumpCD = 0f;
	private int _updframe = -1;
	private RaycastHit _groundHit;
	private bool _isGrounded;
	private bool isGrounded
	{
		get
		{
			if (_updframe < _curFrame && player != null)
			{
				_updframe = _curFrame;
				_isGrounded = Physics.SphereCast(player.transform.position, 0.1f, Vector3.down, out _groundHit, 1.25f, LayerMask.GetMask(new string[] { "Ground" }));
			}

			return _isGrounded;
		}
	}

	private int _headSpaceFrame = -1;
	private RaycastHit _headHit;
	private bool _hasSpaceToStand;
	private bool hasSpaceToStand
	{
		get
		{
			if (_headSpaceFrame < _curFrame && player != null)
			{
				_headSpaceFrame = _curFrame;
				_hasSpaceToStand = Physics.SphereCast(player.transform.position, 0.1f, Vector3.up, out _headHit, 1.5f, LayerMask.GetMask(new string[] { "Ground" }));
			}

			return _hasSpaceToStand;
		}
	}

	// Start is called once before the first execution of Update after the MonoBehaviour is created
	void Start()
    {
		movement = InputSystem.actions.FindAction("Player/Move");
		jump = InputSystem.actions.FindAction("Player/Jump");
		crouch = InputSystem.actions.FindAction("Player/Crouch");
		sprint = InputSystem.actions.FindAction("Player/Sprint");

		player = this.gameObject.GetComponent<Rigidbody>();

		currentHorizontalState = MovementStates.IDLE;
	}

    // FixedUpdate is called once per physics tick
    void FixedUpdate()
    {
		//Update the current fixed frame, check how far the ground is, and if we're grounded or not
		_curFrame++;
		bool groundCheck = isGrounded;


		//Set the movement state
		SetMovementState();


		#region Horizontal Movement
		//===================================================================REGION HORIZONTAL MOVEMENT===================================================================\\
		//Get the target velocity
		Vector2 input = movement.ReadValue<Vector2>();
		Vector3 inputDir = (player.transform.forward * input.y + player.transform.right * input.x).normalized;

		Vector3 targetVel = inputDir * currentHorizontalState.MaxSpeed;
		

		//When walking up a slope, project the input direction onto the slope and use that as the target velocity instead
		float slope = Vector3.Angle(_groundHit.normal, Vector3.up);
		Vector3 currentVel;
		if (groundCheck && slope <= maxWalkableSlope && slope > minSlope)
		{
			currentVel = Vector3.ProjectOnPlane(player.linearVelocity, _groundHit.normal);
			targetVel = Vector3.ProjectOnPlane(inputDir, _groundHit.normal).normalized * currentHorizontalState.MaxSpeed;
		}
		else
		{
			currentVel = Vector3.ProjectOnPlane(player.linearVelocity, Vector3.up);
			targetVel = Vector3.ProjectOnPlane(inputDir, Vector3.up).normalized * currentHorizontalState.MaxSpeed;
		}


		//Lerp the velocity towards the target velocity of the current movement state
		bool reversing = Vector3.Dot(player.linearVelocity, inputDir) < 0f;
		float accel;
		if (movement.inProgress)
		{
			if (reversing)
			{
				accel = currentHorizontalState.StopSpeed * currentVerticalState.StopSpeed;
			}
			else
			{
				accel = currentHorizontalState.Accel * currentVerticalState.Accel;
			}
		}
		else
		{
			accel = currentHorizontalState.Decel * currentVerticalState.Decel;
		}

		Vector3 deltaVel = Vector3.MoveTowards(currentVel, targetVel, accel * Time.fixedDeltaTime) - currentVel;

		if (Mathf.Abs(deltaVel.magnitude) > 0.0001)
		{
			player.AddForce(deltaVel, ForceMode.VelocityChange);
		}

		//Synchronize camera and player rotation
		if (player.transform.rotation.eulerAngles.y != playerCamera.transform.rotation.eulerAngles.y)
		{
			Quaternion targetRotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.Euler(0f, playerCamera.transform.rotation.eulerAngles.y, 0f), Time.fixedDeltaTime * 360f);
			player.MoveRotation(targetRotation);
		}
		//===================================================================REGION HORIZONTAL MOVEMENT===================================================================\\
		#endregion

		#region Vertical Movement
		//===================================================================REGION VERTICAL MOVEMENT===================================================================\\
		//States: jumping, falling, grounded
		if (isGrounded && !IsJumping())
		{
			//Get the vertical component of the vector
			Vector3 normalVel = Vector3.Project(player.linearVelocity, _groundHit.normal);

			if (Vector3.Dot(normalVel, _groundHit.normal) > 0f)
			{
				player.AddForce(normalVel * -1, ForceMode.VelocityChange);
			}
		}

		if (jump.WasPerformedThisFrame() && CanJump())
		{
			targetVel = Vector3.zero;
			targetVel.y = Mathf.Sqrt(2f * Physics.gravity.magnitude * jumpHeight);

			player.AddForce(targetVel, ForceMode.VelocityChange);

			_jumpCD = 0.15f;
		}
		else
		{
			_jumpCD -= Time.fixedDeltaTime;
		}
		//===================================================================REGION VERTICAL MOVEMENT===================================================================\\
		#endregion
	}

	private void SetMovementState()
	{
		//Set Horizontal movement state
		MovementStates prev = currentHorizontalState;
		if (((crouch.WasPerformedThisFrame() && CanCrouch()) || IsCrouching()) && ( !(crouch.WasPerformedThisFrame() && IsCrouching()) /*&& hasSpaceToStand*/) )
		{
			currentHorizontalState = MovementStates.CROUCH;
		}
		else if (movement.inProgress && sprint.inProgress)
		{
			currentHorizontalState = MovementStates.SPRINT;
		}
		else if (movement.inProgress)
		{
			currentHorizontalState = MovementStates.WALK;
		}
		else
		{
			currentHorizontalState = MovementStates.IDLE;
		}

		if (prev != currentHorizontalState)
		{
			Debug.Log("Horizontal Movement State: " + GetCurrrentHorizontalStateName());
		}

		//Set Vertical movement state
		prev = currentVerticalState;
		if ((jump.WasPerformedThisFrame() && CanJump()) || IsJumping())
		{
			currentVerticalState = MovementStates.JUMP;
		}
		else if (!isGrounded)
		{
			currentVerticalState = MovementStates.FALL;
		}
		else
		{
			currentVerticalState = MovementStates.GROUNDED;
		}

		if (prev != currentVerticalState)
		{
			Debug.Log("Vertical Movement State: " + GetCurrrentVerticalStateName());
		}
	}

	public string GetCurrrentHorizontalStateName()
	{
		if (currentHorizontalState == MovementStates.IDLE)
		{
			return nameof(MovementStates.IDLE);
		}
		else if (currentHorizontalState == MovementStates.WALK)
		{
			return nameof(MovementStates.WALK);
		}
		else if (currentHorizontalState == MovementStates.CROUCH)
		{
			return nameof(MovementStates.CROUCH);
		}
		else if (currentHorizontalState == MovementStates.SPRINT)
		{
			return nameof(MovementStates.SPRINT);
		}

		return "UNKNOWN";
	}

	public string GetCurrrentVerticalStateName()
	{
		if (currentVerticalState == MovementStates.JUMP)
		{
			return nameof(MovementStates.JUMP);
		}
		else if (currentVerticalState == MovementStates.FALL)
		{
			return nameof(MovementStates.FALL);
		}
		else if (currentVerticalState == MovementStates.GROUNDED)
		{
			return nameof(MovementStates.GROUNDED);
		}

		return "UNKNOWN";
	}

	public MovementStates GetCurrentHorizonalState()
	{
		return this.currentHorizontalState;
	}

	public MovementStates GetCurrentVerticalState()
	{
		return this.currentVerticalState;
	}

	//TODO: Ground detection, ceiling detection
	private bool CanJump()
	{
		return isGrounded;
	}

	//TODO: Ground detection
	private bool IsJumping()
	{
		return currentVerticalState == MovementStates.JUMP && (!isGrounded || _jumpCD > 0);
	}

	//TODO: Idk yet, maybe if they're holding something big don't let them crouch, or in the middle of reality swapping
	private bool CanCrouch()
	{
		return true && !IsJumping();
	}

	//TODO: 
	private bool IsCrouching()
	{
		return currentHorizontalState == MovementStates.CROUCH;
	}

	private void OnDrawGizmos()
	{
		if (player != null)
		{
			Gizmos.color = Color.blueViolet;
			Gizmos.DrawWireCube(player.transform.position - new Vector3(0f, 0.625f, 0f), new Vector3(0.1f, -1.25f, 0.1f));
			Gizmos.DrawWireCube(player.transform.position + Vector3.ProjectOnPlane(player.linearVelocity, player.transform.up).normalized - new Vector3(0f, 0.625f, 0f), new Vector3(0.1f, -1.25f, 0.1f));
		}

	}
}

public struct MovementStates
{
	public float MaxSpeed { private set; get; }
	public float Accel { private set; get; }
	public float Decel { private set; get; }
	public float StopSpeed { private set; get; }
	public byte StaminaConsumption { private set; get; }
	public bool IsHorizontal { private set; get; }

	public override bool Equals(object obj)
	{
		return obj is MovementStates && this.MaxSpeed == ((MovementStates)obj).MaxSpeed && this.Accel == ((MovementStates)obj).Accel && this.Decel == ((MovementStates)obj).Decel
			&& this.StopSpeed == ((MovementStates)obj).StopSpeed && this.StaminaConsumption == ((MovementStates)obj).StaminaConsumption && this.IsHorizontal == ((MovementStates)obj).IsHorizontal;
	}

	public override int GetHashCode()
	{
		return base.GetHashCode();
	}

	public static bool operator ==(MovementStates a, MovementStates b)
	{
		return a.MaxSpeed == b.MaxSpeed && a.Accel == b.Accel && a.Decel == b.Decel && a.StopSpeed == b.StopSpeed 
			&& a.StaminaConsumption == b.StaminaConsumption && a.IsHorizontal == b.IsHorizontal;
	}

	public static bool operator !=(MovementStates a, MovementStates b)
	{
		return a.MaxSpeed != b.MaxSpeed || a.Accel != b.Accel || a.Decel != b.Decel || a.StopSpeed != b.StopSpeed 
			|| a.StaminaConsumption != b.StaminaConsumption || a.IsHorizontal != b.IsHorizontal;
	}

	public static readonly MovementStates IDLE = new MovementStates
	{
		MaxSpeed = 0f,
		Accel = 0f,
		Decel = 10f,
		StopSpeed = 14f,
		StaminaConsumption = 0,
		IsHorizontal = true
	};

	public static readonly MovementStates WALK = new MovementStates
	{
		MaxSpeed = 3.5f,
		Accel = 8f,
		Decel = 10f,
		StopSpeed = 14f,
		StaminaConsumption = 0,
		IsHorizontal = true
	};

	public static readonly MovementStates SPRINT = new MovementStates
	{
		MaxSpeed = 6f,
		Accel = 10f,
		Decel = 9f,
		StopSpeed = 14f,
		StaminaConsumption = 1,
		IsHorizontal = true
	};

	public static readonly MovementStates CROUCH = new MovementStates
	{
		MaxSpeed = 2f,
		Accel = 9f,
		Decel = 12f,
		StopSpeed = 100f,
		StaminaConsumption = 0,
		IsHorizontal = true
	};

	public static readonly MovementStates JUMP = new MovementStates
	{
		MaxSpeed = 5f,
		Accel = 1.1f,
		Decel = 0.3f,
		StopSpeed = 0.2f,
		StaminaConsumption = 1,
		IsHorizontal = false
	};

	public static readonly MovementStates FALL = new MovementStates
	{
		MaxSpeed = 180f,
		Accel = 1.1f,
		Decel = 0.3f,
		StopSpeed = 0.5f,
		StaminaConsumption = 0,
		IsHorizontal = false
	};

	public static readonly MovementStates GROUNDED = new MovementStates
	{
		MaxSpeed = 0f,
		Accel = 1f,
		Decel = 1f,
		StopSpeed = 1f,
		StaminaConsumption = 0,
		IsHorizontal = false
	};
}