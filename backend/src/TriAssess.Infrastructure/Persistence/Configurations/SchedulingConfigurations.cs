using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Infrastructure.Persistence.Configurations;

/// <summary>Bảng <c>DailySlotTemplates</c> — Database Design §6.1. Lookup, seed bằng <c>HasData</c>.</summary>
internal sealed class DailySlotTemplateConfiguration : IEntityTypeConfiguration<DailySlotTemplate>
{
    public void Configure(EntityTypeBuilder<DailySlotTemplate> builder)
    {
        builder.ToTable("DailySlotTemplates", t =>
            t.HasCheckConstraint("CK_DailySlotTemplates_EndAfterStart", "[EndTime] > [StartTime]"));

        // Khoá chính TỰ NHIÊN (Database Design §0 — ngoại lệ dành cho lookup được seed).
        builder.HasKey(x => x.SlotNumber);
        builder.Property(x => x.SlotNumber).ValueGeneratedNever();

        builder.Property(x => x.StartTime).HasColumnType("time(0)");
        builder.Property(x => x.EndTime).HasColumnType("time(0)");
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        builder.HasData(SlotTemplateSeed.Slots.Select(s => new DailySlotTemplate
        {
            SlotNumber = s.SlotNumber,
            StartTime = s.Start,
            EndTime = s.End,
            IsActive = true,
        }));
    }
}

/// <summary>Bảng <c>TimeSlots</c> — Database Design §6.2.</summary>
internal sealed class TimeSlotConfiguration : IEntityTypeConfiguration<TimeSlot>
{
    public void Configure(EntityTypeBuilder<TimeSlot> builder)
    {
        builder.ToTable("TimeSlots", t =>
        {
            t.HasCheckConstraint("CK_TimeSlots_EndAfterStart", "[EndAt] > [StartAt]");
            t.HasCheckConstraint(
                "CK_TimeSlots_SlotNumber",
                $"[SlotNumber] BETWEEN 1 AND {SlotTemplateSeed.SlotsPerDay}");
        });

        builder.HasKey(x => x.Id);

        // Khoá nghiệp vụ — và cũng là thứ chặn FR-SCH-02 sinh trùng slot cho một ngày hai lần.
        builder.HasIndex(x => new { x.RoundId, x.StartAt })
            .IsUnique()
            .HasDatabaseName("UX_TimeSlots_RoundId_StartAt");

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>Rooms</c> — Database Design §6.3.</summary>
internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Building).HasMaxLength(50);
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Rooms_Code");
    }
}

/// <summary>Bảng <c>LecturerAvailabilities</c> — Database Design §6.4.</summary>
internal sealed class LecturerAvailabilityConfiguration : IEntityTypeConfiguration<LecturerAvailability>
{
    public void Configure(EntityTypeBuilder<LecturerAvailability> builder)
    {
        builder.ToTable("LecturerAvailabilities");

        // Khoá kép LÀ khoá nghiệp vụ (Database Design §0 — bảng nối dùng khoá kép).
        builder.HasKey(x => new { x.LecturerId, x.TimeSlotId });

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Cascade: xoá slot (mốc quay lui về Draft) thì khai báo rảnh của slot đó không còn nghĩa.
        builder.HasOne(x => x.TimeSlot)
            .WithMany()
            .HasForeignKey(x => x.TimeSlotId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Bảng <c>TeamAvailabilities</c> — Database Design §6.5.</summary>
internal sealed class TeamAvailabilityConfiguration : IEntityTypeConfiguration<TeamAvailability>
{
    public void Configure(EntityTypeBuilder<TeamAvailability> builder)
    {
        builder.ToTable("TeamAvailabilities");

        builder.HasKey(x => new { x.TeamId, x.TimeSlotId });

        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TimeSlot)
            .WithMany()
            .HasForeignKey(x => x.TimeSlotId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: ai đã khai là dữ liệu truy vết (BR-05), không bị xoá kéo theo.
        builder.HasOne(x => x.RegisteredByStudent)
            .WithMany()
            .HasForeignKey(x => x.RegisteredByStudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>ScheduleRuns</c> — Database Design §6.6.</summary>
internal sealed class ScheduleRunConfiguration : IEntityTypeConfiguration<ScheduleRun>
{
    public void Configure(EntityTypeBuilder<ScheduleRun> builder)
    {
        builder.ToTable("ScheduleRuns", t =>
        {
            t.HasCheckConstraint("CK_ScheduleRuns_RunType", EnumCheck.In("RunType", ScheduleRunTypes.All));
            t.HasCheckConstraint("CK_ScheduleRuns_Algorithm", EnumCheck.In("Algorithm", ScheduleAlgorithms.All));
            t.HasCheckConstraint("CK_ScheduleRuns_Status", EnumCheck.In("Status", ScheduleRunStatuses.All));

            // Chỉ lần chạy đã áp dụng mới có thời điểm áp dụng, và ngược lại.
            t.HasCheckConstraint(
                "CK_ScheduleRuns_AppliedAt",
                "([IsApplied] = 0 AND [AppliedAt] IS NULL) OR ([IsApplied] = 1 AND [AppliedAt] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RunType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Algorithm).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Parameters).IsRequired();
        builder.Property(x => x.ObjectiveValue).HasPrecision(18, 4);
        builder.Property(x => x.IsApplied).HasDefaultValue(false);

        // MỖI PHA MỘT lần chạy được áp dụng — ép ở database chứ không bằng `if` trong handler:
        // hai lần áp dụng song song đều vượt qua phép kiểm trong code (CLAUDE.md §2.5).
        builder.HasIndex(x => new { x.RoundId, x.RunType })
            .IsUnique()
            .HasFilter("[IsApplied] = 1")
            .HasDatabaseName("UX_ScheduleRuns_RoundId_RunType_Applied");

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TriggeredByUser)
            .WithMany()
            .HasForeignKey(x => x.TriggeredByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>Councils</c> — Database Design §6.7.</summary>
internal sealed class CouncilConfiguration : IEntityTypeConfiguration<Council>
{
    public void Configure(EntityTypeBuilder<Council> builder)
    {
        builder.ToTable("Councils");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.RoundId, x.Code })
            .IsUnique()
            .HasDatabaseName("UX_Councils_RoundId_Code");

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);

        // Không Cascade: xoá một lần chạy KHÔNG được xoá hội đồng đã áp dụng —
        // lượt review, quan sát và quyết định treo vào đó.
        // ClientSetNull chứ không SetNull: SQL Server từ chối SET NULL ở đây vì Councils đã có đường
        // cascade tới AssessmentRounds qua RoundId, và ScheduleRuns cũng cascade từ AssessmentRounds
        // (lỗi 1785 "multiple cascade paths"). DB để NO ACTION; hiện chưa có code nào xoá ScheduleRuns.
        builder.HasOne(x => x.ScheduleRun)
            .WithMany()
            .HasForeignKey(x => x.ScheduleRunId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}

/// <summary>Bảng <c>CouncilMembers</c> — Database Design §6.8.</summary>
internal sealed class CouncilMemberConfiguration : IEntityTypeConfiguration<CouncilMember>
{
    public void Configure(EntityTypeBuilder<CouncilMember> builder)
    {
        builder.ToTable("CouncilMembers", t =>
            t.HasCheckConstraint("CK_CouncilMembers_CouncilRole", EnumCheck.In("CouncilRole", CouncilRoles.All)));

        // Khoá kép LÀ khoá nghiệp vụ: một người không giữ hai vai trong cùng một hội đồng.
        builder.HasKey(x => new { x.CouncilId, x.LecturerId });

        builder.Property(x => x.CouncilRole).HasMaxLength(30).IsRequired();

        builder.HasOne(x => x.Council)
            .WithMany(c => c.Members)
            .HasForeignKey(x => x.CouncilId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dùng bởi IAssignmentGuard ở MỌI endpoint của OBS và TRI (lớp 2 của NFR-05), nên nó là
        // index nóng nhất của module này.
        builder.HasIndex(x => x.LecturerId).HasDatabaseName("IX_CouncilMembers_LecturerId");
    }
}

/// <summary>Bảng <c>CouncilSlots</c> — Database Design §6.9.</summary>
internal sealed class CouncilSlotConfiguration : IEntityTypeConfiguration<CouncilSlot>
{
    public void Configure(EntityTypeBuilder<CouncilSlot> builder)
    {
        builder.ToTable("CouncilSlots");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MeetingUrl).HasMaxLength(500);

        // Khoá nghiệp vụ.
        builder.HasIndex(x => new { x.CouncilId, x.TimeSlotId })
            .IsUnique()
            .HasDatabaseName("UX_CouncilSlots_CouncilId_TimeSlotId");

        // Một phòng chỉ phục vụ MỘT hội đồng trong một slot (pha 2). Ép ở database vì hai lần gán
        // phòng song song đều vượt qua phép kiểm trong code.
        builder.HasIndex(x => new { x.TimeSlotId, x.RoomId })
            .IsUnique()
            .HasFilter("[RoomId] IS NOT NULL")
            .HasDatabaseName("UX_CouncilSlots_TimeSlotId_RoomId");

        builder.HasOne(x => x.Council)
            .WithMany(c => c.Slots)
            .HasForeignKey(x => x.CouncilId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TimeSlot)
            .WithMany()
            .HasForeignKey(x => x.TimeSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict: phòng chỉ VÔ HIỆU HOÁ, không xoá (FR-SCH-08) — nên không có đường xoá kéo theo.
        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Bảng <c>ReviewSessions</c> — Database Design §6.10.</summary>
internal sealed class ReviewSessionConfiguration : IEntityTypeConfiguration<ReviewSession>
{
    public void Configure(EntityTypeBuilder<ReviewSession> builder)
    {
        builder.ToTable("ReviewSessions", t =>
        {
            t.HasCheckConstraint("CK_ReviewSessions_Status", EnumCheck.In("Status", ReviewSessionStatuses.All));
            t.HasCheckConstraint("CK_ReviewSessions_Position", "[Position] >= 1");

            // FR-SCH-12: huỷ BẮT BUỘC có lý do. Ở database vì đây là bất biến của một dòng.
            t.HasCheckConstraint(
                "CK_ReviewSessions_CancellationReason",
                $"[Status] <> '{ReviewSessionStatuses.Cancelled}' OR [CancellationReason] IS NOT NULL");

            // FR-OBS-10: đóng lượt đòi đã khoá đánh giá, nên lượt Completed luôn có mốc khoá.
            t.HasCheckConstraint(
                "CK_ReviewSessions_CompletedRequiresJudgmentLock",
                $"[Status] <> '{ReviewSessionStatuses.Completed}' OR [JudgmentLockedAt] IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DemoBuildSha).HasMaxLength(40);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);

        // Khoá nghiệp vụ, và là cách ràng buộc cứng H1 được ép ở database.
        builder.HasIndex(x => new { x.RoundId, x.TeamId })
            .IsUnique()
            .HasDatabaseName("UX_ReviewSessions_RoundId_TeamId");

        // Ràng buộc cứng H5 ở mức "không hai nhóm cùng một vị trí"; trần số nhóm mỗi slot là
        // quy tắc (app) vì nó đọc TeamsPerCouncilSlot của mốc.
        //
        // LỌC BỎ lượt đã huỷ — khác Database Design v3.8 §6.10 (ghi ở §15). Lý do: một lượt
        // Cancelled không còn chiếm chỗ (BR-11 đếm theo lượt còn hiệu lực), nên nếu nó vẫn giữ
        // Position thì vị trí trống không bao giờ lấp lại được và quy tắc (app) "Position ≤
        // TeamsPerCouncilSlot" bị phá ngay ở lần huỷ đầu tiên.
        builder.HasIndex(x => new { x.CouncilSlotId, x.Position })
            .IsUnique()
            .HasFilter($"[Status] <> '{ReviewSessionStatuses.Cancelled}'")
            .HasDatabaseName("UX_ReviewSessions_CouncilSlotId_Position");

        builder.HasOne(x => x.Round)
            .WithMany()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CouncilSlot)
            .WithMany(s => s.Sessions)
            .HasForeignKey(x => x.CouncilSlotId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: lượt review là DỮ LIỆU ĐÁNH GIÁ (Database Design §0 — không xoá cứng).
        builder.HasOne(x => x.Team)
            .WithMany()
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
