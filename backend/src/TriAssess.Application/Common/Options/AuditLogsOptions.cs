namespace TriAssess.Application.Common.Options;

/// <summary>FR-USR-03 · Ngưỡng tra cứu nhật ký, bind từ section <c>AuditLogs</c> (NFR-21).</summary>
public sealed class AuditLogsOptions
{
    public const string SectionName = "AuditLogs";

    /// <summary>Khoảng thời gian tối đa của một lần tra — bảng lớn nhất hệ thống, không giới hạn thì vượt NFR-01.</summary>
    public int MaxRangeDays { get; set; } = 31;
}
