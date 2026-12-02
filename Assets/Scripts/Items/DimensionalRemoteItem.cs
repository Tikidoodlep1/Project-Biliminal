using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class DimensionalRemoteItem : HoldableItem
{
	PairedRelativeTeleport[] prtsInScene;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
		this.useAction = InputSystem.actions.FindAction("Player/Interact");

		SceneManager.activeSceneChanged += OnSceneChange;
		GetAllPairedRelativeTeleportsInScene();
    }

	private void OnDisable()
	{
		SceneManager.activeSceneChanged -= OnSceneChange;
	}

	void OnSceneChange(Scene old, Scene cur)
	{
		GetAllPairedRelativeTeleportsInScene();
	}

	private void GetAllPairedRelativeTeleportsInScene()
	{
		PairedRelativeTeleport prt;
		GameObject[] prts = GameObject.FindGameObjectsWithTag("PairedRelativeTeleportTrigger");
		prtsInScene = new PairedRelativeTeleport[prts.Length];

		int i = 0;
		foreach (GameObject o in prts)
		{
			if (o.TryGetComponent<PairedRelativeTeleport>(out prt))
			{
				prtsInScene[i++] = prt;
			}
		}
	}

    public override void UseItem()
	{
		foreach (PairedRelativeTeleport prt in prtsInScene)
		{
			if (prt.IsPlayerInPrt())
			{
				prt.TryRelativePlayerTeleport();
			}
		}
	}

}
