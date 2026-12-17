using ERP.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ERP.Web.Pages.Legal;

public sealed class IndexModel(LegalApiClient legalApi) : PageModel
{
    public int ActiveCases { get; private set; }
    public int UpcomingThisWeek { get; private set; }
    public int NeedsFollowUp { get; private set; }
    public int LawyerCount { get; private set; }
    public IReadOnlyList<LegalSessionView> UpcomingSessions { get; private set; } = [];
    public IReadOnlyList<LegalCaseView> FollowUpCases { get; private set; } = [];
    public IReadOnlyList<LegalCaseView> RecentCases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var cases = await legalApi.SearchCasesAsync(null, cancellationToken);
        var sessions = await legalApi.SessionsAsync(cancellationToken);
        var lawyers = await legalApi.LawyersAsync(cancellationToken);
        ActiveCases = cases.Count(item => item.Status != "مغلقة");
        NeedsFollowUp = cases.Count(item => item.NeedsFollowUp);
        UpcomingThisWeek = sessions.Count(item => item.SessionOn >= DateTime.Today && item.SessionOn < DateTime.Today.AddDays(8));
        LawyerCount = lawyers.Count;
        UpcomingSessions = sessions.Where(item => item.SessionOn >= DateTime.Today).OrderBy(item => item.SessionOn).Take(4).ToArray();
        FollowUpCases = cases.Where(item => item.NeedsFollowUp).Take(3).ToArray();
        RecentCases = cases.OrderByDescending(item => item.OpenedOn).Take(4).ToArray();
    }
}
