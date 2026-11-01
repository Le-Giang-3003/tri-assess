using Microsoft.EntityFrameworkCore;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Identity;
using TriAssess.Domain.Scheduling;

namespace TriAssess.Application.UnitTests.Scheduling;

/// <summary>
/// Dữ liệu dựng sẵn cho các test từ FR-SCH-05 tới FR-SCH-13: một mốc ở <c>Scheduling</c>, slot,
/// giảng viên, nhóm và lịch rảnh.
/// </summary>
/// <remarks>
/// Tách ra một lớp riêng vì bốn test class dùng CHUNG đúng bộ tiền đề này, và nó không nhỏ: thiếu
/// một mảnh (một giảng viên không khai rảnh, một nhóm thiếu slot) là test đỏ vì lý do không liên
/// quan tới thứ đang kiểm.
/// </remarks>
public sealed class SchedulingFixture : IDisposable
{
    public SchedulingFixture(
        string milestoneType = MilestoneTypes.EligibilityCommittee,
        int teamCount = 3,
        int lecturerCount = 6,
        int dayCount = 2,
        string reviewerPolicy = ReviewerPolicies.Free)
    {
        Term = Db.AddTerm();
        var framework = Db.AddFramework(milestoneType);

        Round = Db.AddRound(
            Term.Id,
            milestoneType,
            sequence: 5,
            frameworkId: framework.Id,
            status: RoundStatuses.Scheduling);

        Round.ReviewerPolicy = reviewerPolicy;
        Db.Context.SaveChanges();

        Slots = Db.AddTimeSlots(Round.Id, dayCount);

        ProgramManager = Db.AddUser("pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager);

        for (var i = 0; i < lecturerCount; i++)
        {
            Lecturers.Add(Db.AddLecturer($"lec{i}@fpt.edu.vn", fullName: $"Giảng viên {i}"));
        }

        for (var i = 0; i < teamCount; i++)
        {
            var leader = Db.AddStudent($"leader{i}@fpt.edu.vn");
            var member = Db.AddStudent($"member{i}@fpt.edu.vn");

            var team = Db.AddTeam(Term.Id, $"FA26SE{i:D3}", leaderStudentId: leader.UserId);

            Db.Context.TeamMembers.Add(new TeamMember
            {
                TeamId = team.Id,
                StudentId = member.UserId,
                IsLeader = false,
                JoinedAt = TestDatabase.Now,
            });

            Db.Context.SaveChanges();

            Teams.Add(team);
            Leaders.Add(leader);
        }
    }

    public TestDatabase Db { get; } = new();
    public Term Term { get; }
    public AssessmentRound Round { get; }
    public List<TimeSlot> Slots { get; }
    public User ProgramManager { get; }
    public List<Lecturer> Lecturers { get; } = [];
    public List<Team> Teams { get; } = [];
    public List<Student> Leaders { get; } = [];

    public int[] SlotIds => Slots.Select(s => s.Id).ToArray();

    /// <summary>Mọi giảng viên rảnh ở mọi slot; mọi nhóm rảnh ở mọi slot. Kịch bản DỄ nhất.</summary>
    public SchedulingFixture WithFullAvailability()
    {
        foreach (var lecturer in Lecturers)
        {
            Db.AddLecturerAvailability(lecturer.UserId, SlotIds);
        }

        for (var i = 0; i < Teams.Count; i++)
        {
            Db.AddTeamAvailability(Teams[i].Id, Leaders[i].UserId, SlotIds);
        }

        return this;
    }

    /// <summary>Gán một GVHD cho một nhóm — đầu vào của BR-02 (ràng buộc H6).</summary>
    public SchedulingFixture WithSupervisor(int teamIndex, int lecturerIndex)
    {
        Db.Context.TeamSupervisors.Add(new TeamSupervisor
        {
            TeamId = Teams[teamIndex].Id,
            LecturerId = Lecturers[lecturerIndex].UserId,
            IsPrimary = true,
        });

        Db.Context.SaveChanges();
        return this;
    }

    /// <summary>Mốc kèm vai hội đồng, nạp sẵn navigation — thứ mà <c>SchedulingData</c> cần.</summary>
    public AssessmentRound TrackedRound() =>
        Db.Context.AssessmentRounds.Include(r => r.CouncilRoles).First(r => r.Id == Round.Id);

    public void Dispose() => Db.Dispose();
}
