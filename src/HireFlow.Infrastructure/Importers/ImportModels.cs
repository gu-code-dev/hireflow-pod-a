namespace HireFlow.Infrastructure.Importers;

public sealed record ImportedOpening(
    string ExternalId,
    string Source,
    string Company,
    string Title,
    string Location,
    bool IsRemote,
    string Department,
    decimal MinSalary,
    decimal MaxSalary,
    string Currency,
    IReadOnlyList<string> Skills);

public sealed record ImportRowError(
    int RowNumber,
    string Reason,
    string RawSnippet);

public sealed record ImportResult(
    string Source,
    IReadOnlyList<ImportedOpening> Openings,
    IReadOnlyList<ImportRowError> Errors)
{
    public int SuccessCount => Openings.Count;
    public int ErrorCount => Errors.Count;
}