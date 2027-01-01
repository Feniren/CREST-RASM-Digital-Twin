using UnityEngine;

// A quest step completed by one scene action — a Startup_Action_Button or
// Action_Interactable whose Action_Id matches. ScriptableObjects can't reference
// scene objects, so the step names its target by id and Quest_Startup_Runner
// routes scene clicks to the active listener.
[CreateAssetMenu(menuName = "Quest/Quest Step/Action")]
public class Quest_Step_Action : Quest_Step_Parent{
	[SerializeField]
	string Action_Id;

	protected override void OnEnable(){
		base.OnEnable();

		Name = "Quest Step Listener Action";
	}

	public string Get_Action_Id(){
		return Action_Id;
	}
}
