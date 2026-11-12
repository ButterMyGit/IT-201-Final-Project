using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Something a dialogue choice does besides moving the conversation along.</summary>
public enum DialogueAction
{
    None,
    OpenShop,
    TrustUp,
    TrustDown,
    GiveTape,
}

/// <summary>
/// Feature 13 (Social, core): a scripted conversation as a ScriptableObject. Each node is a line;
/// nodes with choices branch, nodes without choices continue to the next node (or end).
/// </summary>
[CreateAssetMenu(menuName = "Erasers Against Pencils/Dialogue")]
public class DialogueData : ScriptableObject
{
    [Serializable]
    public class Choice
    {
        public string text;
        [Tooltip("Node to go to; -1 ends the conversation.")]
        public int next = -1;
        public DialogueAction action;
    }

    [Serializable]
    public class Node
    {
        [Tooltip("Leave empty to use the dialogue's speaker.")]
        public string speaker;
        [TextArea(2, 6)] public string text;
        public List<Choice> choices = new List<Choice>();
    }

    public string speaker = "???";
    public List<Node> nodes = new List<Node>();
}
