using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class SessionsModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string DayFilter { get; private set; } = "القادمة";
    public IReadOnlyList<LegalSessionView> Sessions { get; private set; } = [];

    public async Task OnGetAsync(string? q, string? range, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        DayFilter = range == "all" ? "الكل" : "القادمة";
        var sessions = (await legalApi.SessionsAsync(cancellationToken)).AsEnumerable();
        if (DayFilter == "القادمة") sessions = sessions.Where(item => item.SessionOn >= DateTime.Today);
        if (!string.IsNullOrWhiteSpace(Query))
            sessions = sessions.Where(item => item.CaseNumber.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.CourtName.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.LawyerName.Contains(Query, StringComparison.OrdinalIgnoreCase));
        Sessions = sessions.OrderBy(item => item.SessionOn).ToArray();
    }
}
