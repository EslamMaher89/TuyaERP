using ERP.Web.Pages.Legal;
using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal.Cases;

public sealed class IndexModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string StatusFilter { get; private set; } = "الكل";
    public IReadOnlyList<LegalCaseView> Cases { get; private set; } = [];
    public IReadOnlyList<string> StatusOptions { get; } = ["الكل", "مفتوحة", "جلسة محددة", "قيد المداولة", "مغلقة"];

    public async Task OnGetAsync(string? q, string? status, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        StatusFilter = StatusOptions.Contains(status) ? status! : "الكل";
        Cases = (await legalApi.SearchCasesAsync(Query, cancellationToken))
            .Where(item => StatusFilter == "الكل" || item.Status == StatusFilter)
            .OrderByDescending(item => item.OpenedOn)
            .ToArray();
    }
}
