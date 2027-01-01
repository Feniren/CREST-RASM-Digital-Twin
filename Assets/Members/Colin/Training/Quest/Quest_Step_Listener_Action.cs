public class Quest_Step_Listener_Action : Quest_Step_Listener_Parent{
	string Action_Id;

	public string Get_Action_Id(){
		return Action_Id;
	}

	public Quest_Step_Listener_Action(){
		Name = "Quest Step Listener Action";
	}

	public override void SetQuestStepData(Quest_Step_Parent Data){
		base.SetQuestStepData(Data);

		Action_Id = (Data as Quest_Step_Action).Get_Action_Id();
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
