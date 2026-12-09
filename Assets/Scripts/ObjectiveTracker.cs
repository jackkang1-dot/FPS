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
    // What the player thinks before they know the power is out. It shows in place of the list until RevealList() is called.
    [SerializeField] [TextArea] string introText = "Those gates - I need to get them open. That's a command tower over there, the controls must be in there.";

    // What he thinks when he finds the controls have no power. It stays up for thoughtTime seconds, then the list appears.
    [SerializeField] [TextArea] string powerOutText = "Storm must've blown the fuse...don't suppose there's one just lying around. Generator must need restart now, too.";
    // How long the power-out thought stays on screen before the list replaces it, in seconds.
    [SerializeField] float thoughtTime = 10f;

    // False until the player finds out the power is out. Until then, only the intro text shows.
    private bool listRevealed = false;
    // True during the seconds the power-out thought is on screen.
    private bool showingPowerOutThought = false;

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
        // Finishing anything (like finding the fuse early) means the player should see the list right away.
        listRevealed = true;
        showingPowerOutThought = false;
        CancelInvoke("ShowList");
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

    // LevelComplete calls this when the controls have no power.
    // It shows the power-out thought first, then the objective list after thoughtTime seconds.
    public void RevealList()
    {
        if (listRevealed || showingPowerOutThought) { return; }

        showingPowerOutThought = true;
        ShowObjectives();

        // Invoke runs a method after a delay, in seconds.
        Invoke("ShowList", thoughtTime);
    }

    // Runs thoughtTime seconds after RevealList(). Swaps the thought for the objective list.
    private void ShowList()
    {
        showingPowerOutThought = false;
        listRevealed = true;
        ShowObjectives();
    }

    // Rewrites the whole list. In TextMeshPro, <i> makes text italic, <s> strikes it through, and <color> greys it out.
    private void ShowObjectives()
    {
        if (objectiveText == null) { return; }

        // Before the list appears, show what he's thinking: the intro, or the power-out thought.
        // The \" adds quotation marks around it, so players can tell he's talking to himself.
        if (!listRevealed)
        {
            string thought = showingPowerOutThought ? powerOutText : introText;
            objectiveText.text = "<i>\"" + thought + "\"</i>";
            return;
        }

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
