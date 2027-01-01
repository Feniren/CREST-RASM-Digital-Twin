public class Quest_Step_Listener_Action : Quest_Step_Listener_Parent{
	string Action_Id;

	public string Get_Action_Id(){
		return Action_Id;
	}

	public void Set_Action_Id(string Id){
		Action_Id = Id;
	}

	// Completes the step when the action matches; false means the action was
	// out of order (or this step is already done).
	public bool Try_Complete(string Id){
		if (QuestStepCompleted || Id != Action_Id)
			return false;

		QuestStepCompleted = true;
		QuestStepComplete.Invoke();

		return true;
	}
}
