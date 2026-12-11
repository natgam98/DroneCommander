using System;
using System.Globalization;
using System.IO;
using System.Linq;
using LLMUnity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Sends the operator's instruction to the LLM agent, shows the proposed command, and flies the drone
/// only after the operator approves it. Every decision is appended to decisions.csv.
/// Send stays disabled while a proposal is waiting, so each proposal ends in Approve or Reject.
/// The model's reply goes through CommandPolicy before it is proposed.
/// </summary>
public class CommandPanel : MonoBehaviour
{
    [Header("Agent and drone")]
    [SerializeField] LLMAgent agent;
    [SerializeField] DroneController drone;

    [Header("UI")]
    [SerializeField] TMP_InputField instruction;
    [SerializeField] TMP_Text proposalText;
    [SerializeField] Button send;
    [SerializeField] Button approve;
    [SerializeField] Button reject;

    [Header("Waypoints")]
    [SerializeField] Transform north;
    [SerializeField] Transform south;
    [SerializeField] Transform east;
    [SerializeField] Transform west;
    [SerializeField] Transform home;

    const string Hold = CommandPolicy.Hold;
    const string LogHeader = "time,instruction,model_reply,command,policy_reason,decision";

    // The proposal waiting for a decision. Null when there is none.
    string pendingInstruction;
    string pendingModelReply;
    string pendingCommand;
    string pendingPolicyReason;

    bool logHeaderChecked;

    string LogPath => Path.Combine(Application.persistentDataPath, "decisions.csv");

    void Awake()
    {
        // Enter in the instruction box sends, like the Send button.
        instruction.onSubmit.AddListener(OnInstructionSubmitted);

        // Approve and Reject are mouse-only, so keyboard navigation and Enter can never press them.
        DisableKeyboardNavigation(approve);
        DisableKeyboardNavigation(reject);
    }

    void OnDestroy()
    {
        if (instruction != null) instruction.onSubmit.RemoveListener(OnInstructionSubmitted);
    }

    void Start() => ClearProposal("");

    // Enter can raise onSubmit twice (the field's own key handling and the UI Submit action),
    // and must do nothing while a proposal is waiting or a reply is pending: both leave Send disabled.
    void OnInstructionSubmitted(string _)
    {
        if (!send.interactable) return;
        OnSend();
    }

    /// <summary>Asks the agent for a command for the current instruction. Wire to the Send button.</summary>
    public async void OnSend()
    {
        string sentText = instruction.text; // stored now, in case the box changes while waiting
        if (string.IsNullOrWhiteSpace(sentText)) return;

        send.interactable = false;
        approve.interactable = false;
        reject.interactable = false;
        proposalText.text = "Thinking...";

        string modelReply;
        try
        {
            modelReply = await agent.Chat(sentText, null, null, false);
        }
        catch (Exception e)
        {
            if (!this) return; // Play mode ended while waiting

            // No proposal to decide on: log the error, show HOLD and let the operator try again.
            LogDecision(sentText, $"ERROR: {e.GetType().Name}: {e.Message}", Hold, "not checked: agent error", "error");
            proposalText.text = $"HOLD (error: {e.Message})";
            send.interactable = true;
            return;
        }

        if (!this) return; // Play mode ended while waiting

        string trimmed = modelReply?.Trim() ?? "";
        var (command, policyReason) = CommandPolicy.Check(sentText, trimmed);
        string note = command != trimmed ? $" (rule: {policyReason})" : "";

        pendingInstruction = sentText;
        pendingModelReply = modelReply;
        pendingCommand = command;
        pendingPolicyReason = policyReason;

        proposalText.text = $"Proposed: {command}{note}";
        approve.interactable = true;
        reject.interactable = true;
        // Send stays disabled until the proposal is approved or rejected.
    }

    /// <summary>Carries out the pending command. Wire to the Approve button.</summary>
    public void OnApprove()
    {
        if (pendingCommand == null) return;

        LogDecision(pendingInstruction, pendingModelReply, pendingCommand, pendingPolicyReason, "approved");
        Transform target = WaypointFor(pendingCommand);
        if (target != null) drone.FlyTo(target.position); // HOLD has no waypoint, so nothing moves
        ClearProposal("");
    }

    /// <summary>Discards the pending command. Wire to the Reject button.</summary>
    public void OnReject()
    {
        if (pendingCommand == null) return;

        LogDecision(pendingInstruction, pendingModelReply, pendingCommand, pendingPolicyReason, "rejected");
        ClearProposal("Rejected");
    }

    /// <summary>Empties the instruction box and puts the cursor back in it. Wire to the Clear button.
    /// Doesn't touch a waiting proposal and isn't logged.</summary>
    public void OnClear()
    {
        instruction.text = "";
        instruction.Select();
        instruction.ActivateInputField();
    }

    Transform WaypointFor(string command) => command switch
    {
        "FLY_NORTH" => north,
        "FLY_SOUTH" => south,
        "FLY_EAST" => east,
        "FLY_WEST" => west,
        "RETURN_HOME" => home,
        _ => null,
    };

    void ClearProposal(string message)
    {
        pendingInstruction = null;
        pendingModelReply = null;
        pendingCommand = null;
        pendingPolicyReason = null;
        proposalText.text = message;
        approve.interactable = false;
        reject.interactable = false;
        send.interactable = true;

        // Don't leave Approve or Reject selected, so the next proposal can't be accepted with Enter.
        var eventSystem = EventSystem.current;
        if (eventSystem != null &&
            (eventSystem.currentSelectedGameObject == approve.gameObject ||
             eventSystem.currentSelectedGameObject == reject.gameObject))
            eventSystem.SetSelectedGameObject(null);
    }

    void LogDecision(string sentInstruction, string modelReply, string command, string policyReason, string decision)
    {
        string line = string.Join(",",
            Csv(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)),
            Csv(sentInstruction),
            Csv(modelReply),
            Csv(command),
            Csv(policyReason),
            Csv(decision));

        try
        {
            EnsureLogHeader();
            File.AppendAllText(LogPath, line + "\n");
        }
        catch (Exception e)
        {
            Debug.LogError($"[CommandPanel] Could not write {LogPath}: {e.Message}");
        }

        Debug.Log($"[CommandPanel] {line}");
    }

    // Starts decisions.csv with the current header. A file with any other header (an older format)
    // is renamed with a date and time suffix first, so rows with different columns never mix.
    void EnsureLogHeader()
    {
        if (logHeaderChecked) return;

        if (File.Exists(LogPath))
        {
            string firstLine = File.ReadLines(LogPath).FirstOrDefault();
            if (firstLine != LogHeader)
            {
                string archived = Path.Combine(Application.persistentDataPath,
                    $"decisions_{DateTime.Now:yyyy-MM-dd_HHmmss}.csv");
                File.Move(LogPath, archived);
                Debug.Log($"[CommandPanel] decisions.csv had an older header; moved it to {archived}");
            }
        }

        if (!File.Exists(LogPath)) File.WriteAllText(LogPath, LogHeader + "\n");
        logHeaderChecked = true;
    }

    static void DisableKeyboardNavigation(Selectable selectable)
    {
        var navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.None;
        selectable.navigation = navigation;
    }

    // Quotes a CSV field and doubles any quotes inside it.
    static string Csv(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
}
