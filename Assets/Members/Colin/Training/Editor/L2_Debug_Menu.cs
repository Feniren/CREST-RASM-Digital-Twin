using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Lathe Module 2 — play-mode debug commands. Auto-Run walks the quest the way a
// trainee would (Continue on info lines, the highlighted control on step lines),
// after one deliberate out-of-order click, and logs each transition.
public static class L2_Debug_Menu{
	const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

	[MenuItem("Training/8 Debug - L2 Auto-Run")]
	public static void AutoRun(){
		Quest_Startup_Runner runner = Find_Runner();
		if (runner == null) return;

		runner.Begin();

		Text_Line_Manager lines = Get<Text_Line_Manager>(runner, "lines");
		Button continueButton = Get<Button>(runner, "ContinueButton");
		Quest_Parent quest = Get<Quest_Parent>(runner, "Quest");

		// A visible control pressed on the intro (info) line: must be rejected.
		Click("scorbase_launch");
		Debug.Log($"L2 wrong-order test (info line): completed={runner.Completed_Steps} errors={Get<int>(runner, "errors")} (expect 0 / 1)");

		// The guided finish hands straight over to the practice pass (Mode flips).
		for (int guard = 0; guard < 60 && runner.Mode == Lesson_Mode.Guided && !Get<bool>(runner, "finished"); guard++){
			Text_Data line = lines.GetCurrentLine();

			if (line.LockProgress){
				string id = ((Quest_Step_Action)quest.GetQuestSteps()[runner.Completed_Steps]).Get_Action_Id();

				// The distractor shares cncbase_online's tab: wrong control on a step line.
				if (id == "cncbase_online"){
					Click("distractor_simulation");
					Debug.Log($"L2 wrong-order test (step line): completed={runner.Completed_Steps} errors={Get<int>(runner, "errors")} (expect 10 / 2)");
				}

				bool visible = Click(id);
				Debug.Log($"L2 line {lines.GetCurrentLineNumber()}: step '{id}' visible={visible} -> completed {runner.Completed_Steps}/{runner.Step_Count}");
			}
			else{
				continueButton.onClick.Invoke();
				Debug.Log($"L2 Continue -> line {lines.GetCurrentLineNumber()}");
			}
		}

		Debug.Log($"L2 guided done: mode={runner.Mode} completed={runner.Completed_Steps} (expect Practice / 0)");

		if (runner.Mode != Lesson_Mode.Practice)
			return;

		// Practice: one out-of-order click on the first step, then every step in order.
		Click("scorbase_launch");

		for (int i = 0; i < runner.Step_Count; i++)
			Click(((Quest_Step_Action)quest.GetQuestSteps()[i]).Get_Action_Id());

		Debug.Log($"L2 practice done: finished={Get<bool>(runner, "finished")} firstTry={Get<int>(runner, "firstTry")} errors={Get<int>(runner, "errors")} results={Get<GameObject>(runner, "ResultsPanel").activeInHierarchy} (expect True / 13 / 1 / True)");
	}

	[MenuItem("Training/8 Debug - L2 Restart")]
	public static void Restart(){
		Quest_Startup_Runner runner = Find_Runner();
		if (runner != null) runner.Begin();
	}

	[MenuItem("Training/8 Debug - L2 Return To Menu")]
	public static void Return(){
		Quest_Startup_Runner runner = Find_Runner();
		if (runner != null) runner.ReturnButton.onClick.Invoke();
	}

	// Presses the scene control with this action id; returns whether it was
	// visible (its tab revealed) when pressed.
	static bool Click(string id){
		foreach (Startup_Action_Button button in Object.FindObjectsByType<Startup_Action_Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			if (button.Action_Id == id){
				bool visible = button.gameObject.activeInHierarchy;
				button.GetComponent<Button>().onClick.Invoke();
				return visible;
			}

		foreach (Action_Interactable interactable in Object.FindObjectsByType<Action_Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			if (interactable.Action_Id == id){
				bool visible = interactable.gameObject.activeInHierarchy;
				interactable.Notify_Clicked();
				return visible;
			}

		Debug.LogError($"L2_Debug_Menu: no control with action id '{id}'.");
		return false;
	}

	static Quest_Startup_Runner Find_Runner(){
		if (!Application.isPlaying){
			Debug.LogError("L2_Debug_Menu: enter play mode first.");
			return null;
		}

		Quest_Startup_Runner runner = Object.FindFirstObjectByType<Quest_Startup_Runner>();

		if (runner == null)
			Debug.LogError("L2_Debug_Menu: no Quest_Startup_Runner (load L2 first).");

		return runner;
	}

	static T Get<T>(Quest_Startup_Runner runner, string field){
		return (T)typeof(Quest_Startup_Runner).GetField(field, Private).GetValue(runner);
	}
}
