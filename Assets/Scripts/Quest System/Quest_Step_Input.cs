using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(menuName = "Quest/Quest Step/Input")]
public class Quest_Step_Input : Quest_Step_Parent{
	[SerializeField]
	InputActionReference InputAction;

	[SerializeField]
	int RequiredInputCount;

	[SerializeField]
	float RequiredInputHoldTime;

	protected override void OnEnable(){
		base.OnEnable();

		Name = "Quest Step Listener Input";
	}

	public InputActionReference GetInputAction(){
		return InputAction;
	}

	public int GetRequiredInputCount(){
		return RequiredInputCount;
	}

	public float GetRequiredInputHoldTime(){
		return RequiredInputHoldTime;
	}
}
