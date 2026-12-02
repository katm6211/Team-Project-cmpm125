using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class NPCInteract : MonoBehaviour
{
    [SerializeField] GameObject promptText;
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TMP_Text dialogueLabel;
    [TextArea] [SerializeField] string dialogue = "Instructions for gameplay mechanic.";

    bool playerInRange;
    void Start()
{
    promptText.SetActive(false);
    dialoguePanel.SetActive(false);
}

    void Update()
    {
        if (!playerInRange) return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            bool opening = !dialoguePanel.activeSelf;
            dialoguePanel.SetActive(opening);
            promptText.SetActive(!opening);
            if (opening) dialogueLabel.text = dialogue;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        promptText.SetActive(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        promptText.SetActive(false);
        dialoguePanel.SetActive(false);
    }
}