using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class ObjectionsModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string? CaseId { get; private set; }
    public IReadOnlyList<LegalObjectionView> Objections { get; private set; } = [];

    public async Task OnGetAsync(string? q, string? caseId, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        CaseId = caseId;
        Objections = (await legalApi.ObjectionsAsync(cancellationToken))
            .Where(item => string.IsNullOrWhiteSpace(CaseId) || item.CaseId == CaseId)
            .Where(item => string.IsNullOrWhiteSpace(Query)
                || item.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.CaseId.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.Note.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}
