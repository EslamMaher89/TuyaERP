using System.Net;
using System.Net.Http.Json;
using ERP.Web.Pages.Legal;

namespace ERP.Web.Services;

public sealed class LegalApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<LegalCaseView>> SearchCasesAsync(string? query, CancellationToken cancellationToken)
    {
        var url = "/api/legal/cases?limit=200";
        if (!string.IsNullOrWhiteSpace(query)) url += $"&q={Uri.EscapeDataString(query)}";
        var rows = await httpClient.GetFromJsonAsync<List<OracleCaseDto>>(url, cancellationToken) ?? [];
        return rows.Select(Map).ToArray();
    }

    public async Task<LegalCaseView?> FindCaseAsync(string id, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/legal/cases/{Uri.EscapeDataString(id)}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var row = await response.Content.ReadFromJsonAsync<OracleCaseDto>(cancellationToken);
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<LegalSessionView>> SessionsAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<SessionDto>>("/api/legal/sessions", ct) ?? [])
        .Select((x, i) => new LegalSessionView($"SE-{i}", x.CaseId, x.CaseNumber, x.SessionOn,
            "غير محدد", x.Circle ?? "غير محدد", x.Agenda ?? "", x.LawyerName ?? "غير محدد", x.Mode == 1 ? "قائمة" : "مسجلة")).ToArray();

    public async Task<IReadOnlyList<LegalObjectionView>> ObjectionsAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<ObjectionDto>>("/api/legal/objections", ct) ?? [])
        .Select(x => new LegalObjectionView(x.Number, x.CaseId, x.Name ?? "بدون عنوان", x.Note ?? "", "مسجل", x.CaseNumber)).ToArray();

    public async Task<IReadOnlyList<LegalCourtOrderView>> OrdersAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<OrderDto>>("/api/legal/orders", ct) ?? [])
        .Select(x => new LegalCourtOrderView(x.Number, x.CaseId, x.Name ?? "بدون عنوان", DateOnly.FromDateTime(x.IssuedOn ?? DateTime.MinValue), x.Note ?? "", "مسجل", x.CaseNumber)).ToArray();

    public async Task<IReadOnlyList<LegalExecutionView>> ExecutionsAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<ExecutionDto>>("/api/legal/executions", ct) ?? [])
        .Select(x => new LegalExecutionView(x.CaseId, DateOnly.FromDateTime(x.RecordedOn ?? DateTime.MinValue), x.Description ?? "", "مسجل", x.CaseNumber)).ToArray();

    public async Task<IReadOnlyList<LegalLawyerView>> LawyersAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<LawyerDto>>("/api/legal/lawyers", ct) ?? [])
        .Select(x => new LegalLawyerView(x.Number.ToString(), x.Name, x.Job ?? "غير محدد", x.Address ?? "", 0, 0, x.StatusCode == 0 ? "غير نشط" : "متاح")).ToArray();

    public async Task<IReadOnlyList<LegalDocumentView>> DocumentsAsync(CancellationToken ct) =>
        (await httpClient.GetFromJsonAsync<List<DocumentDto>>("/api/legal/documents", ct) ?? [])
        .Select(x => new LegalDocumentView(x.Number.ToString(), x.Name ?? "مستند", x.CaseId, "Oracle", DateOnly.FromDateTime(x.AddedOn ?? DateTime.MinValue), "Oracle", "ملف القضية", x.CaseNumber)).ToArray();

    private static LegalCaseView Map(OracleCaseDto row)
    {
        var status = row.IsArchived ? "مغلقة" : row.NextSessionOn >= DateTime.Today ? "جلسة محددة" : "مفتوحة";
        var filedAt = row.FiledAt == DateTime.MinValue ? DateOnly.MinValue : DateOnly.FromDateTime(row.FiledAt);
        return new(row.Id, row.CaseNumber, row.Description ?? "بدون وصف", $"شركة {row.CompanyNumber}",
            $"فرع {row.BranchNumber}", $"نوع القيد {row.KindCode}", row.Circle ?? "غير محدد", status,
            row.LawyerName ?? "غير محدد", filedAt, $"نوع {row.KindCode}", row.OpponentName ?? "غير محدد",
            row.NextSessionOn is null ? "لا توجد جلسة قادمة" : $"الجلسة القادمة {row.NextSessionOn:yyyy-MM-dd}",
            row.NextSessionOn >= DateTime.Today, row.Description ?? string.Empty, string.Empty,
            $"QUIDA_NO={row.CaseNumber} · MSLSL={row.SerialNumber} · KIND_QUID={row.KindCode}");
    }

    private sealed record OracleCaseDto(string Id, string CaseNumber, decimal CompanyNumber, decimal BranchNumber,
        decimal SerialNumber, decimal KindCode, DateTime FiledAt, string? Description, string? OpponentName,
        DateTime? NextSessionOn, string? Circle, string? LawyerName, bool IsArchived);
    private sealed record SessionDto(string CaseId, string CaseNumber, DateTime SessionOn, string? Circle, string? Agenda, string? LawyerName, decimal? Mode);
    private sealed record ObjectionDto(int Number, string CaseId, string CaseNumber, string? Name, string? Note);
    private sealed record OrderDto(int Number, string CaseId, string CaseNumber, string? Name, DateTime? IssuedOn, string? Note);
    private sealed record ExecutionDto(string CaseId, string CaseNumber, DateTime? RecordedOn, string? Description);
    private sealed record LawyerDto(decimal Number, string Name, string? Job, string? Address, decimal? StatusCode);
    private sealed record DocumentDto(decimal Number, string CaseId, string CaseNumber, DateTime? AddedOn, string? Name, decimal? Mode);
}
