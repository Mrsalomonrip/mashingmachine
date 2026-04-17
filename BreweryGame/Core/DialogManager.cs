using System;
using System.Collections.Generic;
using System.Text.Json;

namespace BreweryGame.Core;

public class DialogManager
{
    private readonly Dictionary<string, DialogTree> _trees = new();

    public DialogNode? CurrentNode { get; private set; }
    public bool IsActive => CurrentNode != null;
    public event Action<string>? OnDialogEnded;

    public void LoadFromJson(string json)
    {
        var tree = JsonSerializer.Deserialize<DialogTree>(json);
        if (tree != null)
            _trees[tree.NpcId] = tree;
    }

    public void StartDialog(string npcId)
    {
        if (!_trees.TryGetValue(npcId, out var tree)) return;
        CurrentNode = tree.Nodes.TryGetValue("start", out var node) ? node : null;
    }

    public void SelectResponse(int index)
    {
        if (CurrentNode == null) return;
        if (index < 0 || index >= CurrentNode.Responses.Count) return;

        var response = CurrentNode.Responses[index];

        // Try to find tree containing current dialog — find by checking all trees
        foreach (var tree in _trees.Values)
        {
            if (tree.Nodes.TryGetValue(response.Next, out var nextNode))
            {
                CurrentNode = nextNode;
                if (nextNode.Ending != null)
                {
                    OnDialogEnded?.Invoke(nextNode.Ending);
                    CurrentNode = null;
                }
                return;
            }
        }
    }

    public void Cancel()
    {
        CurrentNode = null;
    }
}
