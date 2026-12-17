using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class CourtOrdersModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string? CaseId { get; private set; }
    public IReadOnlyList<LegalCourtOrderView> Orders { get; private set; } = [];

    public async Task OnGetAsync(string? q, string? caseId, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        CaseId = caseId;
        Orders = (await legalApi.OrdersAsync(cancellationToken))
            .Where(item => string.IsNullOrWhiteSpace(CaseId) || item.CaseId == CaseId)
            .Where(item => string.IsNullOrWhiteSpace(Query)
                || item.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.CaseId.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.Note.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.IssuedOn)
            .ToArray();
    }
}
