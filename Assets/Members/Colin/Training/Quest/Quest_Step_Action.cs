using UnityEngine;

// A quest step completed by one scene action — a Startup_Action_Button or
// Action_Interactable whose Action_Id matches. ScriptableObjects can't reference
// scene objects, so the step names its target by id and Quest_Startup_Runner
// routes scene clicks to the active listener.
[CreateAssetMenu(menuName = "Quest/Quest Step/Action")]
public class Quest_Step_Action : Quest_Step_Parent{
	[SerializeField]
	string Action_Id;

	public string Get_Action_Id(){
		return Action_Id;
	}

	public override GameObject ExecuteQuestStep(){
		GameObject Listener = base.ExecuteQuestStep();

		Listener.GetComponent<Quest_Step_Listener_Action>().Set_Action_Id(Action_Id);

		return Listener;
	}
}
