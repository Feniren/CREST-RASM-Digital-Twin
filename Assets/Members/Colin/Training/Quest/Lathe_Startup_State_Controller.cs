using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lathe Module 2 visual state, the quest-driven counterpart of the mill's
// Startup_State_Controller: lights the floating PC screens, advances the
// SCORBASE/CNCBase readouts, ticks the Search-Home rows and tints the lathe's
// real power switch. Driven by Quest_Startup_Runner — reset on Quest_Started,
// per-action effects on Action_Performed (only fired for accepted, in-order actions).
public class Lathe_Startup_State_Controller : MonoBehaviour{
	[SerializeField] private Quest_Startup_Runner Runner;

	[Header("Screens")]
	[SerializeField] private CanvasGroup ArmScreen;
	[SerializeField] private CanvasGroup LatheScreen;

	[Header("Indicators")]
	[SerializeField] private Image ControllerIndicator;

	[Header("Lathe main power (real ProTurn 9000 switch)")]
	[SerializeField] private Renderer LathePowerPart;

	[Header("Status readouts")]
	[SerializeField] private TMP_Text ArmStatus;
	[SerializeField] private TMP_Text ScorbaseMode;
	[SerializeField] private TMP_Text LatheStatus;
	[SerializeField] private TMP_Text LatheReadout;
	[SerializeField] private GameObject[] AxisCheckRows;

	private static readonly Color OnColor = new Color(0.2f, 1f, 0.3f, 1f);
	private static readonly Color OffColor = new Color(0.25f, 0.25f, 0.28f, 1f);
	private const float ScreenOffAlpha = 0.25f;

	private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
	private MaterialPropertyBlock partBlock;
	private Color lathePowerOffColor;
	private bool lathePowerCaptured;

	private void OnEnable(){
		Runner.Quest_Started += Reset_Cold;
		Runner.Action_Performed += OnActionPerformed;
	}

	private void OnDisable(){
		Runner.Quest_Started -= Reset_Cold;
		Runner.Action_Performed -= OnActionPerformed;
	}

	private void OnActionPerformed(string actionId){
		switch (actionId){
			case "arm_pc_on":
				Set_Screen(ArmScreen, true);
				Set_Text(ArmStatus, "SCORBASE: not launched");
				break;
			case "arm_controller_on":
				Set_Indicator(ControllerIndicator, true);
				break;
			case "lathe_pc_on":
				Set_Screen(LatheScreen, true);
				Set_Text(LatheStatus, "CNCBase: not launched");
				break;
			case "lathe_power_on":
				Set_Lathe_Power(true);
				break;
			case "scorbase_launch":
				Set_Text(ArmStatus, "Status: Offline");
				break;
			case "cncbase_launch":
				Set_Text(LatheStatus, "Connect: choose Active");
				break;
			case "scorbase_online":
				Set_Text(ArmStatus, "Status: <color=#66FF88>Active</color>");
				break;
			case "scorbase_home":
				StopAllCoroutines();
				StartCoroutine(Search_Home());
				break;
			case "scorbase_standalone":
				Set_Text(ScorbaseMode, "Mode: <color=#66FF88>Standalone</color>");
				break;
			case "verify_arm":
				// Finish Search Home now so its last write can't overwrite this status.
				StopAllCoroutines();
				Show_All_Axis_Rows();
				Set_Text(ArmStatus, "Status: <color=#66FF88>Active · Homed · Standalone</color>");
				break;
			case "cncbase_online":
				Set_Text(LatheStatus, "Connect: <color=#66FF88>Active</color>");
				break;
			case "cncbase_home":
				Set_Text(LatheReadout, "X 0.000   Z 0.000");
				Set_Text(LatheStatus, "<color=#66FF88>Homed</color>");
				break;
			case "run_start_fms":
			case "verify_lathe":
				Set_Text(LatheStatus, "<color=#66FF88>Running: start_fms.nc</color>");
				break;
		}
	}

	private void Reset_Cold(){
		StopAllCoroutines();

		Set_Screen(ArmScreen, false);
		Set_Screen(LatheScreen, false);
		Set_Indicator(ControllerIndicator, false);
		Set_Lathe_Power(false);
		Set_Text(ArmStatus, "Status: —");
		Set_Text(ScorbaseMode, "Mode: CIM");
		Set_Text(LatheStatus, "—");
		Set_Text(LatheReadout, "X ---   Z ---");

		if (AxisCheckRows != null)
			foreach (GameObject row in AxisCheckRows)
				if (row != null)
					row.SetActive(false);
	}

	private IEnumerator Search_Home(){
		if (AxisCheckRows != null)
			foreach (GameObject row in AxisCheckRows){
				if (row != null)
					row.SetActive(true);

				yield return new WaitForSeconds(0.35f);
			}

		Set_Text(ArmStatus, "Status: <color=#66FF88>Active · Homed</color>");
	}

	private void Show_All_Axis_Rows(){
		if (AxisCheckRows != null)
			foreach (GameObject row in AxisCheckRows)
				if (row != null)
					row.SetActive(true);
	}

	private void Set_Screen(CanvasGroup screen, bool on){
		if (screen != null)
			screen.alpha = on ? 1f : ScreenOffAlpha;
	}

	private void Set_Indicator(Image indicator, bool on){
		if (indicator != null)
			indicator.color = on ? OnColor : OffColor;
	}

	// Per-renderer MaterialPropertyBlock, as in the mill's Set_Mill_Power —
	// never touches the shared material.
	private void Set_Lathe_Power(bool on){
		if (LathePowerPart == null)
			return;

		if (partBlock == null)
			partBlock = new MaterialPropertyBlock();

		if (!lathePowerCaptured){
			lathePowerOffColor = LathePowerPart.sharedMaterial != null && LathePowerPart.sharedMaterial.HasProperty(BaseColorId)
				? LathePowerPart.sharedMaterial.GetColor(BaseColorId)
				: Color.white;
			lathePowerCaptured = true;
		}

		LathePowerPart.GetPropertyBlock(partBlock);
		partBlock.SetColor(BaseColorId, on ? OnColor : lathePowerOffColor);
		LathePowerPart.SetPropertyBlock(partBlock);
	}

	private void Set_Text(TMP_Text text, string value){
		if (text != null)
			text.text = value;
	}
}
