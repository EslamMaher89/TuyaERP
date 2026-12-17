namespace ERP.Web.Pages.Legal;

public sealed record LegalCaseView(
    string Id, string CaseNumber, string Subject, string CompanyName, string BranchName, string CourtName, string CircleName,
    string Status, string LawyerName, DateOnly OpenedOn, string CaseType, string Opponent,
    string NextAction, bool NeedsFollowUp, string Description, string City, string SampleOracleKey)
{
    public string StatusClass => Status switch
    {
        "جلسة محددة" => "status-blue",
        "قيد المداولة" => "status-violet",
        "مغلقة" => "status-neutral",
        _ => "status-green"
    };
}

public sealed record LegalSessionView(string Id, string CaseId, string CaseNumber, DateTime SessionOn,
    string CourtName, string CircleName, string Agenda, string LawyerName, string Status);
public sealed record LegalLawyerView(string Id, string Name, string Specialty, string City,
    int OpenCases, int UpcomingSessions, string Status);
public sealed record LegalDocumentView(string Id, string Name, string CaseId, string FileType,
    DateOnly AddedOn, string AddedBy, string Category, string CaseNumber = "");
public sealed record LegalObjectionView(int Number, string CaseId, string Name, string Note,
    string Status, string CaseNumber = "");
public sealed record LegalCourtOrderView(int Number, string CaseId, string Name, DateOnly IssuedOn,
    string Note, string Status, string CaseNumber = "");
public sealed record LegalExecutionView(string CaseId, DateOnly RecordedOn, string Description,
    string Status, string CaseNumber = "");
