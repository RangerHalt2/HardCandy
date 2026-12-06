using UnityEngine;

public interface IDialogueOutcome
{
    public void Execute();
}

public interface IKeyedDialogueOutcome : IDialogueOutcome
{
    public string OutcomeKey { get; }
}