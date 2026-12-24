using Microsoft.Extensions.Options;
using TriAssess.Application.AuditLogs.Queries;
using TriAssess.Application.Common.Options;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.SystemConfig;

namespace TriAssess.Application.UnitTests.AuditLogs;

/// <summary>FR-USR-03 · Tra cứu audit log: khoảng thời gian bắt buộc ≤ 31 ngày, giá trị trả dạng object.</summary>
public sealed class ListAuditLogsTests : IDisposable
{
    private static readonly DateTime From = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    private static ListAuditLogsQueryValidator Validator(int maxDays = 31) =>
        new(Options.Create(new AuditLogsOptions { MaxRangeDays = maxDays }));

    private static ListAuditLogsQuery Query(DateTime? from, DateTime? to, string? entityType = null, string? entityId = null) =>
        new(from, to, null, entityType, entityId, null);

    [Fact]
    public void Doi_cau_hinh_thi_doi_tran_khoang_tra()
    {
        Validator(7).Validate(Query(From, From.AddDays(8))).IsValid.Should().BeFalse();
        Validator(7).Validate(Query(From, From.AddDays(7))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Thieu_khoang_thoi_gian_thi_khong_hop_le()
    {
        var result = Validator().Validate(Query(null, null));

        result.Errors.Select(e => e.PropertyName).Should().Contain(["FromAt", "ToAt"]);
    }

    [Fact]
    public void Khoang_qua_31_ngay_thi_khong_hop_le()
    {
        Validator().Validate(Query(From, From.AddDays(32))).IsValid.Should().BeFalse();
        Validator().Validate(Query(From, From.AddDays(31))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EntityId_can_di_kem_EntityType()
    {
        Validator().Validate(Query(From, From.AddDays(1), entityId: "17")).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Loc_duoc_theo_khoa_kep_dai_nhat_cua_RepoCommitFiles()
    {
        var entityId = $"17|{new string('a', 40)}|{new string('p', 400)}";

        Validator().Validate(Query(From, From.AddDays(1), "RepoCommitFile", entityId)).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Tra_gia_tri_cu_moi_dang_object_kem_nguoi_thuc_hien_va_moi_nhat_truoc()
    {
        var admin = _db.AddUser("admin-audit@fpt.edu.vn", fullName: "Quản trị");
        _db.Context.AuditLogs.AddRange(
            new AuditLog
            {
                UserId = admin.Id, Action = AuditActions.Update, EntityType = "User", EntityId = "17",
                OldValues = """{"IsActive":true}""", NewValues = """{"IsActive":false}""", CreatedAt = From.AddHours(2),
            },
            new AuditLog
            {
                UserId = null, Action = AuditActions.Create, EntityType = "User", EntityId = "18",
                NewValues = """{"Email":"x@fpt.edu.vn"}""", CreatedAt = From.AddHours(1),
            },
            new AuditLog
            {
                UserId = admin.Id, Action = AuditActions.Update, EntityType = "User", EntityId = "19",
                CreatedAt = From.AddDays(40),
            });
        await _db.Context.SaveChangesAsync();

        var page = await new ListAuditLogsQueryHandler(_db.Context).Handle(Query(From, From.AddDays(1)), default);

        page.TotalItems.Should().Be(2, "dòng ngoài khoảng thời gian không được trả");
        page.Items[0].EntityId.Should().Be("17");
        page.Items[0].User!.FullName.Should().Be("Quản trị");
        page.Items[0].OldValues!.Value.GetProperty("IsActive").GetBoolean().Should().BeTrue();
        page.Items[1].User.Should().BeNull("UserId null = hệ thống");
        page.Items[1].OldValues.Should().BeNull();
    }

    public void Dispose() => _db.Dispose();
}
