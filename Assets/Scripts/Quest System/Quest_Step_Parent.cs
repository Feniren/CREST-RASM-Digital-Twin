using UnityEngine;

[CreateAssetMenu(menuName = "Quest/Quest Step/Quest Step")]
public class Quest_Step_Parent : ScriptableObject{
	[SerializeField]
	protected Text_Line QuestStepText;

	protected string Name;
	protected bool QuestStepComplete;

	protected virtual void OnEnable(){
	}

	public virtual GameObject ExecuteQuestStep(){
		GameObject Listener = Instantiate(Data_Loader.GetDataLoader().QuestLibrary.GetQuestFromName(Name));

		Listener.GetComponent<Quest_Step_Listener_Parent>().SetQuestStepData(this);

		return Listener;
	}

	public Text_Line GetQuestStepText(){
		return QuestStepText;
	}
}
