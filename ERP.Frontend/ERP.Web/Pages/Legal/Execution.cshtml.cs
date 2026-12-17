using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class ExecutionModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string? CaseId { get; private set; }
    public IReadOnlyList<LegalExecutionView> Executions { get; private set; } = [];

    public async Task OnGetAsync(string? q, string? caseId, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        CaseId = caseId;
        Executions = (await legalApi.ExecutionsAsync(cancellationToken))
            .Where(item => string.IsNullOrWhiteSpace(CaseId) || item.CaseId == CaseId)
            .Where(item => string.IsNullOrWhiteSpace(Query)
                || item.Description.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.CaseId.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.Status.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.RecordedOn)
            .ToArray();
    }
}
