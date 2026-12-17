using ERP.Web.Pages.Legal;
using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal.Cases;

public sealed class DetailsModel(LegalApiClient legalApi) : PageModel
{
    public LegalCaseView Case { get; private set; } = default!;
    public IReadOnlyList<LegalSessionView> Sessions { get; private set; } = [];
    public IReadOnlyList<LegalDocumentView> Documents { get; private set; } = [];
    public int ObjectionCount { get; private set; }
    public int CourtOrderCount { get; private set; }
    public int ExecutionCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken cancellationToken)
    {
        var legalCase = await legalApi.FindCaseAsync(id, cancellationToken);
        if (legalCase is null) return NotFound();
        Case = legalCase;
        Sessions = (await legalApi.SessionsAsync(cancellationToken)).Where(x => x.CaseId == id).OrderByDescending(x => x.SessionOn).ToArray();
        Documents = (await legalApi.DocumentsAsync(cancellationToken)).Where(x => x.CaseId == id).OrderByDescending(x => x.AddedOn).ToArray();
        ObjectionCount = (await legalApi.ObjectionsAsync(cancellationToken)).Count(x => x.CaseId == id);
        CourtOrderCount = (await legalApi.OrdersAsync(cancellationToken)).Count(x => x.CaseId == id);
        ExecutionCount = (await legalApi.ExecutionsAsync(cancellationToken)).Count(x => x.CaseId == id);
        return Page();
    }
}
