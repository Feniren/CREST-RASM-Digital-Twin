using UnityEngine;
using UnityEngine.Events;

public class Quest_Step_Listener_Parent : MonoBehaviour{
	Quest_Step_Parent QuestStepData;
	Text_Line QuestStepText;

	[ReadOnly]
	public string Name;

	public bool QuestStepCompleted;
	public UnityEvent QuestStepComplete;

	public Quest_Step_Listener_Parent(){
		Name = "";
		QuestStepCompleted = false;
	}

	protected virtual void OnDisable(){
	}

	protected virtual void OnEnable(){
	}

	public Text_Line GetQuestStepText(){
		return QuestStepText;
	}

	public virtual void SetQuestStepData(Quest_Step_Parent Data){
		QuestStepData = Data;

		QuestStepText = QuestStepData.GetQuestStepText();
	}
}
