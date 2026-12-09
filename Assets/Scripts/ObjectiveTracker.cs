using TMPro;
using UnityEngine;

// Shows the objective list in the corner of the screen and crosses objectives off as the player finishes them.
// It goes on an empty Objectives object in the scene. Other scripts call CompleteObjective or RevealObjective.
public class ObjectiveTracker : MonoBehaviour
{
    // The on-screen text the list is written into.
    [SerializeField] TextMeshProUGUI objectiveText;
    // The line at the top that tells the player why they're doing all this.
    [SerializeField] string heading = "Need to get the main gate open to link up with the rest of the team.";
    // One slot per objective, in the order they're listed. Fill them in the Inspector.
    [SerializeField] ObjectiveSlot[] objectives;

    // A pairing of an objective's wording with whether it stays hidden until something reveals it.
    // [System.Serializable] is what lets the Inspector show it.
    [System.Serializable]
    private class ObjectiveSlot
    {
        public string description;
        public bool startsHidden;
        // These two change during the game, so the Inspector doesn't need to show them.
        [HideInInspector] public bool isDone;
        [HideInInspector] public bool isShown;
    }

    // Runs once when the game starts.
    void Start()
    {
        foreach (ObjectiveSlot slot in objectives)
        {
            slot.isDone = false;
            slot.isShown = !slot.startsHidden;
        }
        ShowObjectives();
    }

    // Crosses an objective off the list. The number is its place in the list, starting at 0.
    public void CompleteObjective(int number)
    {
        if (number < 0 || number >= objectives.Length) { return; }

        objectives[number].isDone = true;
        ShowObjectives();
    }

    // Makes a hidden objective appear on the list.
    // If the player already finished it (like finding the key early), it stays hidden, since they don't need it anymore.
    public void RevealObjective(int number)
    {
        if (number < 0 || number >= objectives.Length) { return; }
        if (objectives[number].isDone) { return; }

        objectives[number].isShown = true;
        ShowObjectives();
    }

    // Rewrites the whole list. In TextMeshPro, <i> makes text italic, <s> strikes it through, and <color> greys it out.
    private void ShowObjectives()
    {
        if (objectiveText == null) { return; }

        string list = "<i>" + heading + "</i>\n";
        foreach (ObjectiveSlot slot in objectives)
        {
            if (!slot.isShown) { continue; }

            if (slot.isDone)
            {
                list += "\n<color=#888888><s>- " + slot.description + "</s></color>";
            }
            else
            {
                list += "\n- " + slot.description;
            }
        }
        objectiveText.text = list;
    }
}
