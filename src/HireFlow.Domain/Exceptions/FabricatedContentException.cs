namespace HireFlow.Domain.Exceptions;

public sealed class FabricatedContentException : Exception
{
    public string ContentField { get; }

    public FabricatedContentException(string contentField, string message)
        : base(message)
    {
        ContentField = contentField;
    }
}