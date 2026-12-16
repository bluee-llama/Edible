namespace Edible.Web.ViewModels;

public enum FlashMessageType
{
    Success,
    Warning,
    Error
}

public sealed class FlashMessageViewModel
{
    public FlashMessageViewModel(string message, FlashMessageType type)
    {
        Message = message;
        Type = type;
    }

    public string Message { get; }
    public FlashMessageType Type { get; }
}
