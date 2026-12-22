using PcHealth.Core;

namespace PcHealth.UI.ViewModels;

/// <summary>One result as the window shows it: the result itself, plus whether its card is open.</summary>
public sealed class ResultViewModel : ObservableObject
{
    private bool _isExpanded;

    public ResultViewModel(CheckResult result)
    {
        Result = result;
        // Anything that needs action starts open, so the advice is read without a click.
        _isExpanded = result.Status != CheckStatus.Ok;
    }

    public CheckResult Result { get; }

    public string Name => Result.Name;

    public CheckStatus Status => Result.Status;

    public string Value => Result.Value;

    public string Explanation => Result.Explanation;

    public string Advice => Result.Advice;

    public IReadOnlyList<string> Details => Result.Details;

    public bool HasDetails => Result.Details.Count > 0;

    /// <summary>What a screen reader says for the card: name, status word and value.</summary>
    public string SpokenName => $"{Name}: {StatusWords.For(Status)}. {Value}";

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value);
    }

    /// <summary>Screen readers name a list item by this text.</summary>
    public override string ToString() => SpokenName;
}
