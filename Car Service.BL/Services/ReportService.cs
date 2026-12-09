using Car_Service.BL.Common;
using Car_Service.BL.DTOs;
using Car_Service.BL.Interfaces;
using Car_Service.Domain.Entities;

namespace Car_Service.BL.Services;

public class ReportService : IReportService
{
    private readonly ICarRepository _repo;
    private readonly IServiceIntegrationClient _integration;

    public ReportService(ICarRepository repo, IServiceIntegrationClient integration)
    {
        _repo = repo;
        _integration = integration;
    }

    public async Task<ServiceResult> CreateReportAsync(CreateReportDto dto, int reporterId)
    {
        var reporter = await _integration.GetUserAsync(reporterId);
        if (reporter == null) return ServiceResult.Unauthorized("Valid user account required.");
        if (reporter.Role == "Admin") return ServiceResult.Forbidden("Admins moderate reports and do not submit user reports.");

        if (string.IsNullOrWhiteSpace(dto.Reason))
            return ServiceResult.BadRequest("يرجى كتابة سبب البلاغ.");

        var targetType = dto.TargetType.Trim().Equals("User", StringComparison.OrdinalIgnoreCase) ? "User" : "Listing";
        string targetTitle;

        if (targetType == "Listing")
        {
            var car = await _repo.GetCarByIdAsync(dto.TargetId);
            if (car == null) return ServiceResult.NotFound("المركبة غير موجودة.");
            if (car.SellerId == reporterId) return ServiceResult.BadRequest("لا يمكنك الإبلاغ عن إعلانك الخاص.");
            targetTitle = $"Listing: {car.Year} {car.Brand} {car.Model}";
        }
        else
        {
            var targetUser = await _integration.GetUserAsync(dto.TargetId);
            if (targetUser == null) return ServiceResult.NotFound("المستخدم غير موجود.");
            if (targetUser.Id == reporterId) return ServiceResult.BadRequest("لا يمكنك الإبلاغ عن حسابك.");
            targetTitle = $"User: {targetUser.FullName}";
        }

        if (await _repo.HasActiveReportAsync(reporterId, targetType, dto.TargetId))
            return ServiceResult.BadRequest("لقد قمت بإرسال بلاغ مسبقاً وهو قيد المراجعة حالياً.");

        var report = new Report
        {
            ReporterId = reporterId,
            TargetType = targetType,
            TargetId = dto.TargetId,
            TargetTitle = targetTitle,
            Reason = dto.Reason.Trim(),
            Priority = string.IsNullOrWhiteSpace(dto.Priority) ? "Standard" : dto.Priority.Trim(),
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };

        await _repo.AddReportAsync(report);

        await _integration.SendNotificationAsync(
            1,
            "New Report Submitted",
            $"{reporter.FullName} reported {targetTitle}.",
            "General");

        return ServiceResult.Created(new { success = true, reportId = report.Id, message = "تم استلام بلاغك بنجاح وسيتم مراجعته من الإدارة." });
    }

    public async Task<ServiceResult> GetAdminReportsAsync()
    {
        var reports = await _repo.GetAllReportsAsync();
        var users = await _integration.GetUsersMapAsync(reports.Select(r => r.ReporterId));
        foreach (var r in reports)
        {
            if (users.TryGetValue(r.ReporterId, out var rep)) r.Reporter = rep;
        }
        return ServiceResult.Ok(reports);
    }

    public async Task<ServiceResult> ActionReportAsync(int id, ReportActionDto dto)
    {
        var report = await _repo.GetReportByIdAsync(id);
        if (report == null) return ServiceResult.NotFound("Report not found.");

        var act = (dto.Action ?? "dismiss").Trim().ToLower();
        report.Status = act == "dismiss" ? "Dismissed" : "Resolved";

        if (act == "removelisting" && report.TargetType == "Listing")
        {
            var car = await _repo.GetCarByIdAsync(report.TargetId);
            if (car != null) car.Status = "Rejected";
        }
        else if (act == "suspenduser" && report.TargetType == "User")
        {
            await _integration.SuspendUserAsync(report.TargetId);
        }

        await _repo.SaveChangesAsync();

        await _integration.AppendAdminLogAsync(
            $"Report {dto.Action}",
            report.TargetTitle,
            string.IsNullOrWhiteSpace(dto.Note) ? report.Reason : dto.Note);

        return ServiceResult.Ok(new { success = true, message = $"Report action '{dto.Action}' executed successfully." });
    }
}
