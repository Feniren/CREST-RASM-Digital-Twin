using System;
using System.Collections.Generic;

using UnityEngine;

[CreateAssetMenu(menuName = "Quest/Quest Library")]
public class Quest_Library : ScriptableObject{
	[SerializeField]
	List<GameObject> Quests = new List<GameObject>();

	Dictionary<string, GameObject> QuestDictionary;

	void OnEnable(){
		BuildDictionary();
	}

	void BuildDictionary(){
		QuestDictionary = new Dictionary<string, GameObject>();

		for (int Index = 0; Index < Quests.Count; Index++){
			Quest_Step_Listener_Parent QuestStepListener = Quests[Index].GetComponent<Quest_Step_Listener_Parent>();

			QuestDictionary.Add(QuestStepListener.Name, Quests[Index]);
		}
	}

	public GameObject GetQuestFromName(string Name){
		GameObject QuestStepListener;

		if (QuestDictionary == null){
			BuildDictionary();
		}

		if (QuestDictionary.TryGetValue(Name, out QuestStepListener)){
			return QuestStepListener;
		}
		else{
			Debug.LogError(Name + " not found as a Quest");

			return null;
		}
	}
}