using System;
using System.Collections;

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class Quest_Step_Listener_Input : Quest_Step_Listener_Parent{
	int CurrentInputCount;
	float ElapsedInputHoldTime;
	InputAction InputActionInstance;
	Coroutine InputHoldOperation;
	Quest_Step_Input QuestStepInputData;
	int RequiredInputCount;
	float RequiredInputHoldTime;

	public UnityEvent<int> CurrentInputCountChanged;
	public UnityEvent<float> ElapsedInputHoldTimeChanged;

	public Quest_Step_Listener_Input(){
		CurrentInputCount = 0;
		ElapsedInputHoldTime = 0.0f;
		Name = "Quest Step Listener Input";
		RequiredInputHoldTime = float.MaxValue;
	}

	protected override void OnDisable(){
		base.OnDisable();

		EndInputHold();

		if (InputActionInstance != null){
			InputActionInstance.started -= OnInputActionStarted;
			InputActionInstance.canceled -= OnInputActionCanceled;
		}

		QuestStepComplete.RemoveListener(OnQuestStepComplete);
	}

	protected override void OnEnable(){
		base.OnEnable();

		QuestStepComplete.AddListener(OnQuestStepComplete);
	}

	public override void SetQuestStepData(Quest_Step_Parent Data){
		QuestStepInputData = (Data as Quest_Step_Input);

		base.SetQuestStepData(QuestStepInputData);

		InputActionInstance = QuestStepInputData.GetInputAction().action;
		RequiredInputCount = QuestStepInputData.GetRequiredInputCount();
		RequiredInputHoldTime = QuestStepInputData.GetRequiredInputHoldTime();

		InputActionInstance.started += OnInputActionStarted;
		InputActionInstance.canceled += OnInputActionCanceled;
	}

	void OnInputActionStarted(InputAction.CallbackContext Context){
		InputHoldOperation = StartCoroutine(InputHold());
	}

	void OnInputActionCanceled(InputAction.CallbackContext Context){
		EndInputHold();
	}

	void OnQuestStepComplete(){
		if (InputActionInstance != null){
			InputActionInstance.started -= OnInputActionStarted;
			InputActionInstance.canceled -= OnInputActionCanceled;
		}
	}

	void EndInputHold(){
		if (InputHoldOperation != null){
			StopCoroutine(InputHoldOperation);

			InputHoldOperation = null;
		}
	}

	public int GetCurrentInputCount(){
		return CurrentInputCount;
	}

	public float GetElapsedInputHoldTime(){
		return ElapsedInputHoldTime;
	}

	public int GetRequiredInputCount(){
		return RequiredInputCount;
	}

	public float GetRequiredInputHoldTime(){
		return RequiredInputHoldTime;
	}

	IEnumerator InputHold(){
		double StartTime = Time.realtimeSinceStartupAsDouble;
		double EndTime;

		while (true){
			EndTime = Time.realtimeSinceStartupAsDouble;

			ElapsedInputHoldTime += (float)(EndTime - StartTime);

			ElapsedInputHoldTimeChanged.Invoke(ElapsedInputHoldTime);

			StartTime = EndTime;

			if (ElapsedInputHoldTime >= RequiredInputHoldTime){
				CurrentInputCount++;

				CurrentInputCountChanged.Invoke(CurrentInputCount);

				if (CurrentInputCount >= RequiredInputCount){
					QuestStepComplete.Invoke();
					QuestStepCompleted = true;
				}
				else{
					ElapsedInputHoldTime = 0.0f;
				}

				yield break;
			}

			yield return null;
		}
	}
}
