using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class LawyersModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public IReadOnlyList<LegalLawyerView> Lawyers { get; private set; } = [];

    public async Task OnGetAsync(string? q, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        Lawyers = (await legalApi.LawyersAsync(cancellationToken))
            .Where(item => string.IsNullOrWhiteSpace(Query)
                || item.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.Specialty.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.City.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}
