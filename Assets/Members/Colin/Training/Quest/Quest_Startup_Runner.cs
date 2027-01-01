using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Runs a startup procedure authored as a Development quest (Quest_Parent +
// Quest_Step_Action steps + a Text_Line script) on the world-space Prompt_Panel.
// Scene action sources under ButtonsRoot (Startup_Action_Button, Action_Interactable)
// report clicks here; a click only counts when the prompt is on the line locked to
// the active step and the id matches — anything else is a wrong-order error and
// has no effect. Lesson_Controller calls Begin() when the module scene loads, and
// Begin(Practice) when the guided pass finishes: the same quest from cold with no
// highlights, no tab reveals and no Continue — every in-order action is the answer.
public class Quest_Startup_Runner : MonoBehaviour{
	private const string PracticePrompt = "Practice: bring the cell up from cold, in the correct order.";

	[SerializeField] private Quest_Parent Quest;
	[SerializeField] private Transform ButtonsRoot;

	[Header("Prompt")]
	[SerializeField] private GameObject PromptPanel;
	[SerializeField] private TMP_Text PromptText;
	[SerializeField] private Button ContinueButton;
	[SerializeField] private Button BackButton;

	[Header("Results")]
	[SerializeField] private GameObject ResultsPanel;
	[SerializeField] private TMP_Text ResultsText;
	[SerializeField] private Button RestartButton;
	public Button ReturnButton;

	public event Action Quest_Started;
	public event Action<string> Action_Performed;
	public event Action<int, int> Step_Changed;
	public event Action<Lesson_Result> Quest_Completed;

	public Lesson_Mode Mode { get; private set; }
	public int Completed_Steps => completed;
	public int Step_Count => Quest != null ? Quest.GetQuestSteps().Count : 0;

	private readonly Dictionary<string, Action<bool>> highlights = new Dictionary<string, Action<bool>>();
	private readonly List<GameObject> spawned = new List<GameObject>();
	private Panel_Tab_Group[] tabGroups;
	private TMP_Text continueLabel;

	private Quest_Manager manager;
	private Text_Line_Manager lines;
	private int completed;
	private int errors;
	private int firstTry;
	private bool stepMissed;
	private bool finished;
	private string feedback;
	private float startTime;
	private readonly HashSet<string> done = new HashSet<string>();

	private void Awake(){
		foreach (Startup_Action_Button button in ButtonsRoot.GetComponentsInChildren<Startup_Action_Button>(true)){
			button.Clicked += OnAction;
			highlights[button.Action_Id] = button.Set_Highlight;
		}

		foreach (Action_Interactable interactable in ButtonsRoot.GetComponentsInChildren<Action_Interactable>(true)){
			interactable.Clicked += OnAction;
			highlights[interactable.Action_Id] = interactable.Set_Highlight;
		}

		tabGroups = ButtonsRoot.GetComponentsInChildren<Panel_Tab_Group>(true);
		continueLabel = ContinueButton.GetComponentInChildren<TMP_Text>(true);

		ContinueButton.onClick.AddListener(OnContinue);
		RestartButton.onClick.AddListener(() => Begin(Mode));

		if (BackButton != null)
			BackButton.onClick.AddListener(OnBack);

		ResultsPanel.SetActive(false);
	}

	private void OnDestroy(){
		Cleanup();
	}

	public void Begin(){
		Begin(Lesson_Mode.Guided);
	}

	public void Begin(Lesson_Mode mode){
		Cleanup();

		Mode = mode;
		completed = 0;
		errors = 0;
		firstTry = 0;
		stepMissed = false;
		finished = false;
		feedback = null;
		startTime = Time.time;
		done.Clear();

		foreach (Panel_Tab_Group group in tabGroups)
			group.Reset_To_First();

		ResultsPanel.SetActive(false);
		PromptPanel.SetActive(true);
		ContinueButton.gameObject.SetActive(mode == Lesson_Mode.Guided);

		if (BackButton != null)
			BackButton.gameObject.SetActive(mode == Lesson_Mode.Guided);

		GameObject managerObject = Quest.StartQuest();
		spawned.Add(managerObject);
		manager = managerObject.GetComponent<Quest_Manager>();
		lines = manager.GetTextLineManager();
		spawned.Add(lines.gameObject);
		Track_Active_Step();

		Quest_Started?.Invoke();
		Step_Changed?.Invoke(completed, Step_Count);
		Refresh();
	}

	private void OnAction(string actionId){
		// Already performed — ignore (absorbs double-clicks / VR ray jitter).
		if (manager == null || finished || done.Contains(actionId))
			return;

		bool practice = Mode == Lesson_Mode.Practice;
		Text_Data line = lines.GetCurrentLine();
		Quest_Step_Listener_Action active = manager.GetActiveStep() as Quest_Step_Listener_Action;
		// Practice has no prompt lines to step through: any in-order action counts.
		bool onStepLine = completed < Step_Count && (practice || line.QuestStepIndex == completed);

		if (!onStepLine || active == null || !active.Try_Complete(actionId)){
			errors++;
			stepMissed = true;
			feedback = practice ? "Out of order. Try a different action."
				: onStepLine ? "Not that one. Follow the highlighted control." : "Not yet. Read the prompt and press Continue first.";
			Refresh();
			return;
		}

		// Try_Complete fired QuestStepComplete: Quest_Manager has unlocked this
		// line and started the next step.
		completed++;
		done.Add(actionId);

		if (!stepMissed)
			firstTry++;

		stepMissed = false;
		feedback = null;
		Track_Active_Step();

		Action_Performed?.Invoke(actionId);
		Step_Changed?.Invoke(completed, Step_Count);

		if (practice){
			if (completed >= Step_Count)
				Finish();
			else
				Refresh();

			return;
		}

		if (lines.GetCurrentLineNumber() < Last_Line())
			lines.NextLine();

		Refresh();
	}

	private void OnContinue(){
		if (manager == null || finished || lines.GetCurrentLine().LockProgress)
			return;

		feedback = null;

		if (lines.GetCurrentLineNumber() >= Last_Line()){
			if (completed >= Step_Count)
				Finish();

			return;
		}

		lines.NextLine();
		Refresh();
	}

	private void OnBack(){
		if (manager == null || finished)
			return;

		feedback = null;
		lines.PreviousLine();
		Refresh();
	}

	private void Finish(){
		finished = true;
		Set_Highlight(null);

		PromptPanel.SetActive(false);
		ResultsPanel.SetActive(true);
		ResultsText.text = "All systems active.\n\nWrong-order actions: " + errors;

		// Lesson_Controller starts the practice pass from here after a guided run
		// (which rebuilds the quest), and calls Show_Results after a practice run.
		Quest_Completed?.Invoke(new Lesson_Result{
			Mode = Mode,
			Correct_Answers = firstTry,
			Quiz_Total = Step_Count,
			Errors = errors,
			Elapsed_Seconds = Time.time - startTime
		});
	}

	public void Show_Results(Lesson_Result result, bool passed){
		string verdict = passed ? "<color=#66FF88>Module complete!</color>" : "<color=#FF6666>Not passed — try again.</color>";
		ResultsText.text = $"Steps right first time: {result.Correct_Answers} / {result.Quiz_Total}\nOut-of-order errors: {result.Errors}\n\n{verdict}";
	}

	private void Refresh(){
		if (Mode == Lesson_Mode.Practice){
			PromptText.text = $"{PracticePrompt}\n\nStep {completed + 1} of {Step_Count}"
				+ (feedback == null ? "" : "\n\n<color=#FF8866>" + feedback + "</color>");
			Set_Highlight(null);
			return;
		}

		Text_Data line = lines.GetCurrentLine();
		bool last = lines.GetCurrentLineNumber() >= Last_Line();

		PromptText.text = feedback == null ? line.Text : line.Text + "\n\n<color=#FF8866>" + feedback + "</color>";

		ContinueButton.interactable = !line.LockProgress;

		if (BackButton != null)
			BackButton.interactable = lines.GetCurrentLineNumber() > 0;

		if (continueLabel != null)
			continueLabel.text = line.LockProgress ? "Complete the step" : last ? "Finish" : "Continue";

		bool onStepLine = line.QuestStepIndex == completed && completed < Step_Count;
		Set_Highlight(onStepLine ? Step_Action_Id(completed) : null);
	}

	private void Set_Highlight(string id){
		foreach (KeyValuePair<string, Action<bool>> entry in highlights)
			entry.Value(entry.Key == id);

		if (id != null)
			foreach (Panel_Tab_Group group in tabGroups)
				group.Reveal(id);
	}

	private string Step_Action_Id(int index){
		Quest_Step_Action step = Quest.GetQuestSteps()[index] as Quest_Step_Action;
		return step != null ? step.Get_Action_Id() : null;
	}

	private int Last_Line(){
		return Quest.GetQuestText().GetTextLines().Count - 1;
	}

	// Quest_Manager instantiates step listeners without keeping them for cleanup;
	// collect each one so a restart doesn't leave stale listeners behind.
	private void Track_Active_Step(){
		Quest_Step_Listener_Parent step = manager.GetActiveStep();

		if (step != null && !spawned.Contains(step.gameObject))
			spawned.Add(step.gameObject);
	}

	private void Cleanup(){
		foreach (GameObject go in spawned)
			if (go != null)
				Destroy(go);

		spawned.Clear();
		manager = null;
		lines = null;
	}
}
