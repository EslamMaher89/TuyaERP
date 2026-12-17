using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class DocumentsModel(LegalApiClient legalApi) : PageModel
{
    public string? Query { get; private set; }
    public string CategoryFilter { get; private set; } = "الكل";
    public IReadOnlyList<LegalDocumentView> Documents { get; private set; } = [];
    public IReadOnlyList<string> Categories { get; } = ["الكل", "ملف القضية", "عقد", "محضر", "مذكرة", "إخطار", "حكم"];

    public async Task OnGetAsync(string? q, string? category, CancellationToken cancellationToken)
    {
        Query = q?.Trim();
        CategoryFilter = Categories.Contains(category) ? category! : "الكل";
        Documents = (await legalApi.DocumentsAsync(cancellationToken))
            .Where(item => CategoryFilter == "الكل" || item.Category == CategoryFilter)
            .Where(item => string.IsNullOrWhiteSpace(Query)
                || item.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.CaseId.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || item.AddedBy.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.AddedOn)
            .ToArray();
    }
}
