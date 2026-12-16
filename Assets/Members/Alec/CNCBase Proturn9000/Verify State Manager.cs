using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

public class VerifyStateManager : MonoBehaviour
{
    private Boolean redrawFlag;

    // video players, will go unutilized until full implementation is brought into scope
    [SerializeField] private VideoPlayer verifyPlayer; 

    /* 
        button lists, unless there's a better way to do this, these buttons' active status will be toggled
        following the state of the verify menu
        holds both the canvas button objects and the sprite objects, lists are guaranteed to be unordered
    */
    [Header("Alert UI")]
    [SerializeField] private List<GameObject> verifyAlert;
    [SerializeField] private List<GameObject> requestStopAlert;
    [SerializeField] private List<GameObject> normalStopAlert;
    [Header("Normal Verify UI")]
    [SerializeField] private List<GameObject> baseButtons;
    [SerializeField] private List<GameObject> startButtons;
    [SerializeField] private List<GameObject> stopButtons;
    [SerializeField] private List<GameObject> pauseButtons;
    [SerializeField] private GameObject continueAlert;
    [Header("Redraw UI")]
    [SerializeField] private List<GameObject> redrawMenu;
   
    
    // [SerializeField] private VideoPlayer rePlayer;

    void Start()
    {
        redrawFlag = false;
        // go through all start buttons and ensure they're active, however, 
        // the starting base frame should already have everything active as is
        ToggleGroupState(baseButtons, true);
        
    }

    public void StartVerify() // called by top bar verify button ONLY
    {
        print("start verify");
        //verify prgm alert becomes active, this is the first part of the start seq for verification
        //verify alert buttons active, top bar verify button inactive (aka base buttons)
        ToggleGroupState(verifyAlert, true);
        ToggleGroupState(baseButtons, false);

    }

    public void VerifyConfirm() // called by verify alert
    {
        // 2nd part of the start sequence, this is the part that actually starts the whole verification after confirmation
        print("verify confirm");
        ToggleGroupState(verifyAlert, false);
        TogglePlayerButtons(true);
    }

    public void Verify() // called by start buttons
    {
        // verification state itself, ienum here to play through video
        // all start buttons are deactivated
        // verifyPlayer.Play();
        print("verify");
        ToggleGroupState(startButtons, false);
        // timer for like 15 secs then VerifyFinish() for testing, change to actual verify video later
        StartCoroutine(Sleep());
        redrawFlag = true;
    }

    public void VerifyCancel() // called by stop buttons
    {
        // stopping, triggered by stop buttons, can occur before actual verifcation is started after confirmation
        // start + pause + stop buttons deactivated, op req alert active
        // note: redundancy for start since verify can be stopped before starting + actual 
        // deactivation of button seq is out of sync so some buttons shouldn't actually be, but for simplicity sakes
        print("verify cancel");
        TogglePlayerButtons(false);
        ToggleGroupState(requestStopAlert, true);
        
    }

    public void VerifyPause() // called by pause buttons
    {
        // pausing in middle of verifcation
        // start buttons reactivate, pause buttons deactivate
        print("verify pause");
        ToggleGroupState(startButtons, true);

    }

    public void VerifyFinish() // called by Verify(), this NEEDS a normal finish of the verify
    {
        // normal stop, verification has reached its end
        // turn off all start, pause, stop buttons, normal stop alert activated
        print("verify finish");
        TogglePlayerButtons(false);
        ToggleGroupState(normalStopAlert, true);
    }

    public void ExitVerify() // called by both normal stop confirm and op req stop confirm
    {
        // follows either normal or operator request stop alert confirmations
        // cycles through both alert options to deactivate, reactivate base buttons
        print("exit verify");
        ToggleGroupState(normalStopAlert, false);
        ToggleGroupState(requestStopAlert, false);
        ToggleGroupState(baseButtons, true);

    }

    public void RedrawEnabled() // called by normal stop confirm button
    {
        print("redraw enable");
        ToggleGroupState(redrawMenu, true);
    }

    public void Redraw()  // redraw button
    {
        print("redraw");
        if(redrawFlag) { // look into this boolean and if its necessary post button toggling due to states
            verifyPlayer.time = 0f;
            verifyPlayer.Play();
        }
    }

    public void StopRedraw() // stop redraw button, different from the typical stop button
    {
        print("redraw stop");
    }

    public void Reset() // reset button
    {
        print("reset");
        ToggleGroupState(redrawMenu, false);
        // stop video
        verifyPlayer.time = 0f;
        // scriptPlayer.time = 0f;
        redrawFlag = false;
    } 

    private void TogglePlayerButtons(bool state)
    {
        ToggleGroupState(pauseButtons, state);
        ToggleGroupState(stopButtons, state);
        ToggleGroupState(startButtons, state);
    }

    private void ToggleGroupState(List<GameObject> group, bool state)
    {
        foreach(GameObject obj in group)
        {
            obj.SetActive(state);
        }
    }
    
    IEnumerator aaa()
    {
        // prepare
        // the verification start up steps, ignored till assets are made
        // start video
        verifyPlayer.Play();
        yield return new WaitForSeconds(0.8f);
        verifyPlayer.Pause();
        Debug.Log("verify prepared");
        // set all start verify sim buttons active
    }

    /* 
        this coroutine will very likely be swapped out to the above actual video player co-routine.
        behavior surrounding the video player will be different from WaitForSeconds(20f) most likely,
        just some form of waiting until the video player itself is finished
        
        the major concern is how to interact with the video player and the pausing of it mid way through, 
        it could be a while w/ a boolean watching for video end but that means a forever while loop. bad 
        for resource usage.
    */
    IEnumerator Sleep() 
    {
        yield return new WaitForSeconds(20f); 
        VerifyFinish();
    }
}
