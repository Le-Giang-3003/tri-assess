using Microsoft.EntityFrameworkCore;
using TriAssess.Application.Academic.Commands;
using TriAssess.Application.Common.Errors;
using TriAssess.Application.UnitTests.TestKit;
using TriAssess.Domain.Academic;
using TriAssess.Domain.Framework;

namespace TriAssess.Application.UnitTests.Academic;

public sealed class DeleteTermRoundsTests : IDisposable
{
    private readonly TestDatabase _db = new();

    [Fact]
    public async Task Xoa_mot_moc_nhap_va_slot_cua_no()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var round = _db.AddRound(term.Id, frameworkId: framework.Id);
        _db.AddTimeSlots(round.Id);

        await new DeleteTermRoundsCommandHandler(_db.Context).Handle(
            new DeleteTermRoundsCommand(term.Id, [round.Id]), default);

        (await _db.Context.AssessmentRounds.AnyAsync(r => r.Id == round.Id)).Should().BeFalse();
        (await _db.Context.TimeSlots.AnyAsync(s => s.RoundId == round.Id)).Should().BeFalse();
        (await _db.Context.RoundCouncilRoles.AnyAsync(c => c.RoundId == round.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Xoa_cung_luc_moc_nguon_va_moc_phu_thuoc()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var source = _db.AddRound(term.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);
        var dependent = _db.AddRound(term.Id, MilestoneTypes.SecondDefense, 2, sourceRoundId: source.Id);

        await new DeleteTermRoundsCommandHandler(_db.Context).Handle(
            new DeleteTermRoundsCommand(term.Id, [source.Id, dependent.Id]), default);

        (await _db.Context.AssessmentRounds.AnyAsync(r => r.TermId == term.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Mot_moc_bi_chan_thi_khong_xoa_moc_nao()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework();
        var draft = _db.AddRound(term.Id, sequence: 1, frameworkId: framework.Id);
        var active = _db.AddRound(term.Id, sequence: 2, frameworkId: framework.Id,
            status: RoundStatuses.SlotRegistration);

        var act = () => new DeleteTermRoundsCommandHandler(_db.Context).Handle(
            new DeleteTermRoundsCommand(term.Id, [draft.Id, active.Id]), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code
            .Should().Be(ErrorCodes.RoundDeleteBlocked);
        (await _db.Context.AssessmentRounds.CountAsync(r => r.TermId == term.Id)).Should().Be(2);
    }

    [Fact]
    public async Task Khong_xoa_moc_nguon_khi_moc_phu_thuoc_chua_duoc_chon()
    {
        var term = _db.AddTerm();
        var framework = _db.AddFramework(MilestoneTypes.DefenseCommittee);
        var source = _db.AddRound(term.Id, MilestoneTypes.DefenseCommittee, 1, framework.Id);
        _db.AddRound(term.Id, MilestoneTypes.SecondDefense, 2, sourceRoundId: source.Id);

        var act = () => new DeleteTermRoundsCommandHandler(_db.Context).Handle(
            new DeleteTermRoundsCommand(term.Id, [source.Id]), default);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code
            .Should().Be(ErrorCodes.RoundDeleteBlocked);
    }

    public void Dispose() => _db.Dispose();
}
