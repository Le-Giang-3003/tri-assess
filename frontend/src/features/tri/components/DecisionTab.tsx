import { useState } from 'react';
import { Link } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useMe } from '@/features/auth/api/auth-api';
import { formatDateTime, formatShortDateTime, fromVnInput, toVnInput } from '@/lib/format';
import { toApiError } from '@/lib/problem-details';
import { statusTone } from '@/lib/status-tone';

import {
  useClaimResults,
  useCreateDecision,
  useDecision,
  useDecisionDocument,
  useDecisionStep,
  useEditDecision,
  useRejectDecision,
  useScoreSheet,
  useSuggestedOutcome,
} from '../api/tri-api';
import { DECISION_STATUS_LABEL, OUTCOME_LABEL, OUTCOME_ORDER, TRI_MESSAGES } from '../labels';
import type { Decision, DecisionStudentOutcome, MilestoneOutcome, OutcomeMode } from '../types';
import { ActionItems } from './ActionItems';
import { DecisionFiles } from './DecisionFiles';
import { AggregateView } from './ScoresTab';

/** Kết luận chỉ chọn được bằng hoặc xấu hơn gợi ý (BR-28) — nút tốt hơn không được vẽ ra để rồi bị 409. */
function allowedOutcomes(suggested: MilestoneOutcome | null) {
  const from = suggested ? OUTCOME_ORDER.indexOf(suggested) : 0;
  return OUTCOME_ORDER.slice(from);
}

/** Kết luận XẤU nhất trong các mức đã cho; trống = `Pass`, đúng cách server hiểu. */
function worst(...outcomes: (MilestoneOutcome | '' | null)[]): MilestoneOutcome {
  return outcomes.reduce<MilestoneOutcome>(
    (acc, o) => (o && OUTCOME_ORDER.indexOf(o) > OUTCOME_ORDER.indexOf(acc) ? o : acc),
    'Pass',
  );
}

interface StudentDraft {
  outcome: MilestoneOutcome | '';
  note: string;
}

/**
 * FR-TRI-06 + BR-35: kết luận của TỪNG sinh viên — server không nhận gửi duyệt khi còn người trống.
 * Danh sách chọn đã bỏ sẵn các mức tốt hơn kết luận của nhóm hoặc tốt hơn gợi ý của chính sinh viên.
 */
function StudentOutcomeFields({
  students,
  team,
  drafts,
  onChange,
}: {
  students: DecisionStudentOutcome[];
  team: MilestoneOutcome | '';
  drafts: Record<number, StudentDraft>;
  onChange: (studentId: number, draft: StudentDraft) => void;
}) {
  return (
    <fieldset className="space-y-3">
      <legend className="text-sm font-medium">Kết luận của từng sinh viên</legend>
      <ul className="divide-border divide-y border-y">
        {students.map((s) => {
          const draft = drafts[s.studentId] ?? { outcome: '', note: '' };
          const suggested = s.suggestedOutcome ?? 'Pass';
          const worse = draft.outcome !== '' && draft.outcome !== suggested;
          return (
            <li key={s.studentId} className="space-y-3 py-3">
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm">
                <span className="font-medium">{s.fullName}</span>
                {s.studentCode && <span className="figures">{s.studentCode}</span>}
                <span className="text-muted-foreground">
                  Gợi ý: {OUTCOME_LABEL[suggested]}
                  {s.reasonClaimCodes.length > 0 && ` (do ${s.reasonClaimCodes.join(', ')})`}
                </span>
              </div>
              <div className="flex flex-wrap items-start gap-3">
                <Field label={`Kết luận của ${s.fullName}`} className="w-full sm:w-72">
                  {(p) => (
                    <Select
                      {...p}
                      value={draft.outcome}
                      onChange={(e) =>
                        onChange(s.studentId, {
                          ...draft,
                          outcome: e.target.value as MilestoneOutcome | '',
                        })
                      }
                    >
                      <option value="">Chưa chọn</option>
                      {allowedOutcomes(worst(team, suggested)).map((o) => (
                        <option key={o} value={o}>
                          {OUTCOME_LABEL[o]}
                        </option>
                      ))}
                    </Select>
                  )}
                </Field>
                {worse && (
                  <Field
                    label={`Lý do của ${s.fullName}`}
                    hint={
                      draft.outcome === team
                        ? 'Để trống thì dùng lý do đã ghi cho nhóm.'
                        : 'Bắt buộc khi chọn xấu hơn gợi ý.'
                    }
                    className="min-w-64 flex-1"
                  >
                    {(p) => (
                      <Input
                        {...p}
                        required={draft.outcome !== team}
                        value={draft.note}
                        onChange={(e) => onChange(s.studentId, { ...draft, note: e.target.value })}
                      />
                    )}
                  </Field>
                )}
              </div>
            </li>
          );
        })}
      </ul>
    </fieldset>
  );
}

/** Biên bản do hệ thống ghép lúc soạn nháp; PATCH không nhận `minutes` nên chỉ hiện, không cho sửa. */
function Minutes({ text }: { text: string | null }) {
  return text ? <div className="text-sm whitespace-pre-wrap">{text}</div> : null;
}

function DraftSection({ decision, outcomeMode }: { decision: Decision; outcomeMode: OutcomeMode }) {
  // Lưu xong form gắn lại theo `key`: giữ mutation ở đây để báo "đã lưu" không mất theo.
  const edit = useEditDecision(decision.id);
  return (
    <DraftEditor
      key={decision.rowVersion}
      decision={decision}
      outcomeMode={outcomeMode}
      edit={edit}
    />
  );
}

function DraftEditor({
  decision,
  outcomeMode,
  edit,
}: {
  decision: Decision;
  outcomeMode: OutcomeMode;
  edit: ReturnType<typeof useEditDecision>;
}) {
  const [outcome, setOutcome] = useState<MilestoneOutcome | ''>(decision.finalOutcome ?? '');
  const [note, setNote] = useState(decision.outcomeNote ?? '');
  const [revisionDue, setRevisionDue] = useState(toVnInput(decision.revisionDueAt));
  const [students, setStudents] = useState<Record<number, StudentDraft>>(() =>
    Object.fromEntries(
      decision.studentOutcomes.map((s) => [
        s.studentId,
        { outcome: s.finalOutcome ?? '', note: s.outcomeNote ?? '' },
      ]),
    ),
  );
  const worse = outcome !== '' && outcome !== decision.suggestedOutcome;
  const needsRevisionPlan = outcome === 'PassWithRevisions';
  // Ở mốc ma trận điểm, kết quả từng người do FR-TRI-13 tính lúc công bố — không ai chọn tay.
  const picksStudents = outcomeMode === 'ClaimCeiling' && decision.studentOutcomes.length > 0;

  /** Sinh viên đang theo mức mặc định thì đi theo kết luận mới của nhóm; người đã chọn riêng thì giữ. */
  const changeTeamOutcome = (next: MilestoneOutcome | '') => {
    setStudents((current) =>
      Object.fromEntries(
        decision.studentOutcomes.map((s) => {
          const draft = current[s.studentId] ?? { outcome: '' as const, note: '' };
          const ceiling = worst(next, s.suggestedOutcome);
          const follows =
            draft.outcome === '' ||
            draft.outcome === worst(outcome, s.suggestedOutcome) ||
            worst(draft.outcome, ceiling) !== draft.outcome;
          return [s.studentId, follows && next ? { ...draft, outcome: ceiling } : draft];
        }),
      ),
    );
    setOutcome(next);
  };

  // BR-27: mốc không ra kết luận (Review 1/2) — server trả 409 nếu gửi kết luận, nên không có gì để lưu.
  if (outcomeMode === 'None') return <Minutes text={decision.minutes} />;

  return (
    <form
      className="space-y-3"
      onSubmit={(e) => {
        e.preventDefault();
        edit.mutate({
          finalOutcome: outcome || null,
          outcomeNote: note || null,
          revisionDueAt: needsRevisionPlan ? (fromVnInput(revisionDue) ?? null) : null,
          ...(picksStudents && {
            studentOutcomes: decision.studentOutcomes.map((s) => {
              const draft = students[s.studentId];
              const chosen = draft?.outcome || null;
              const lowered = chosen !== null && chosen !== (s.suggestedOutcome ?? 'Pass');
              const teamReason = lowered && chosen === outcome ? note.trim() : '';
              return {
                studentId: s.studentId,
                finalOutcome: chosen,
                outcomeNote: (lowered && (draft?.note.trim() || teamReason)) || null,
              };
            }),
          }),
        });
      }}
    >
      <Field label="Kết luận" hint="Chỉ chọn được bằng hoặc xấu hơn gợi ý của hệ thống.">
        {(p) => (
          <Select
            {...p}
            className="max-w-72"
            value={outcome}
            onChange={(e) => changeTeamOutcome(e.target.value as MilestoneOutcome | '')}
          >
            <option value="">Chưa chọn</option>
            {allowedOutcomes(decision.suggestedOutcome).map((o) => (
              <option key={o} value={o}>
                {OUTCOME_LABEL[o]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      {worse && (
        <Field label="Lý do chọn xấu hơn gợi ý">
          {(p) => <Textarea {...p} value={note} onChange={(e) => setNote(e.target.value)} />}
        </Field>
      )}
      {needsRevisionPlan && (
        <>
          <Field
            label="Hạn sửa (giờ Việt Nam)"
            hint="Quá hạn mà còn mục bắt buộc chưa xác minh thì kết luận chuyển thành Làm lại."
          >
            {(p) => (
              <Input
                {...p}
                type="datetime-local"
                required
                className="figures h-9 max-w-72"
                value={revisionDue}
                onChange={(e) => setRevisionDue(e.target.value)}
              />
            )}
          </Field>
          {!decision.actionItems.some((i) => i.priority === 'Mandatory') && (
            <Note>
              Thêm ít nhất một mục bắt buộc ở phần Mục cần xử lý bên dưới rồi mới lưu được.
            </Note>
          )}
        </>
      )}
      {picksStudents && (
        <StudentOutcomeFields
          students={decision.studentOutcomes}
          team={outcome}
          drafts={students}
          onChange={(id, draft) => setStudents((current) => ({ ...current, [id]: draft }))}
        />
      )}
      <Minutes text={decision.minutes} />
      {edit.isSuccess && (
        <ActionSuccess onClose={edit.reset}>Đã lưu bản nháp quyết định.</ActionSuccess>
      )}
      <Button type="submit" disabled={edit.isPending}>
        Lưu nháp
      </Button>
      {edit.error && <ProblemNotice flash error={edit.error} messages={TRI_MESSAGES} />}
    </form>
  );
}

function Workflow({ decision, sessionId }: { decision: Decision; sessionId: number }) {
  const step = useDecisionStep(decision.id);
  const conflicts = useClaimResults(sessionId, 'Conflict', decision.status === 'Draft');
  const conflictCount = decision.status === 'Draft' ? (conflicts.data?.length ?? 0) : 0;
  const reject = useRejectDecision(decision.id);
  const [comment, setComment] = useState('');
  const s = decision.status;
  const error = step.error ?? reject.error;
  // lecturerId dùng chung khoá với user.id (Lecturer.UserId).
  const myId = useMe().data?.user.id;
  const signed = decision.approvals.some((a) => a.lecturerId === myId && a.decision === 'Approved');

  return (
    <div className="space-y-3">
      {conflictCount > 0 && (
        <Note>Còn {conflictCount} nhận định xung đột chưa chốt ở ma trận tam giác.</Note>
      )}
      <div className="flex flex-wrap gap-2">
        {s === 'Draft' && (
          <InlineConfirm
            variant="default"
            label="Gửi ký duyệt"
            confirmLabel="Gửi"
            consequence="Sau khi gửi, quyết định khoá chỉnh sửa tới khi có thành viên từ chối."
            pending={step.isPending}
            onConfirm={() => step.mutateAsync('submit-for-approval')}
          />
        )}
        {s === 'PendingApproval' && (
          <>
            {signed ? (
              <span className="text-muted-foreground self-center text-sm">Bạn đã ký duyệt.</span>
            ) : (
              <InlineConfirm
                variant="default"
                label="Ký duyệt"
                confirmLabel="Ký"
                consequence={`Bạn đồng ý với kết luận. Đủ chữ ký của ${decision.councilMemberCount} thành viên thì quyết định thành Đã duyệt.`}
                pending={step.isPending}
                onConfirm={() => step.mutateAsync('approve')}
              />
            )}
            <InlineConfirm
              variant="destructive"
              label="Từ chối"
              confirmLabel="Từ chối"
              consequence="Quyết định quay về bản nháp, mọi chữ ký bị huỷ."
              pending={reject.isPending}
              canConfirm={!!comment.trim()}
              onConfirm={() => reject.mutateAsync(comment)}
            >
              <Field label="Nhận xét (bắt buộc)">
                {(p) => (
                  <Textarea {...p} value={comment} onChange={(e) => setComment(e.target.value)} />
                )}
              </Field>
            </InlineConfirm>
          </>
        )}
        {s === 'Approved' && (
          <InlineConfirm
            variant="default"
            label="Công bố"
            hold
            confirmLabel="Giữ để công bố"
            consequence="Công bố một chiều: sinh viên thấy kết quả của mình ngay."
            pending={step.isPending}
            onConfirm={() => step.mutateAsync('publish')}
          />
        )}
      </div>
      {error && <ProblemNotice flash error={error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/** FR-TRI-09 + FR-TRI-13: bản đã công bố — biên bản, bảng yêu cầu sửa, và bảng điểm đã chụp. */
function PublishedDocuments({
  decision,
  outcomeMode,
}: {
  decision: Decision;
  outcomeMode: OutcomeMode;
}) {
  const doc = useDecisionDocument(decision.id, true);
  const sheet = useScoreSheet(decision.id, outcomeMode === 'ScoreMatrix');
  return (
    <div className="space-y-4">
      <Loaded query={doc} messages={TRI_MESSAGES}>
        {(x) =>
          x.revisionSheet ? (
            <div className="space-y-1 text-sm">
              <h3 className="font-medium">Bảng yêu cầu sửa</h3>
              <p className="whitespace-pre-wrap">{x.revisionSheet}</p>
            </div>
          ) : null
        }
      </Loaded>
      {outcomeMode === 'ScoreMatrix' && (
        <Loaded query={sheet} messages={TRI_MESSAGES}>
          {(a) => <AggregateView a={a} title="Bảng điểm đã chụp lúc công bố" />}
        </Loaded>
      )}
      <DecisionFiles decisionId={decision.id} hasScores={outcomeMode === 'ScoreMatrix'} />
    </div>
  );
}

/**
 * Tab Quyết định của SCR-42 (FR-TRI-05…08). Chỉ mốc có kết luận (ClaimCeiling / ScoreMatrix) mới có
 * gợi ý; Review 1/2 vẫn soạn biên bản và mục cần xử lý nhưng không có ô kết luận.
 */
export function DecisionTab({
  sessionId,
  outcomeMode,
}: {
  sessionId: number;
  outcomeMode: OutcomeMode;
}) {
  const decision = useDecision(sessionId);
  const create = useCreateDecision(sessionId);
  const suggested = useSuggestedOutcome(sessionId, outcomeMode === 'ClaimCeiling');

  // 404 là "chưa soạn", không phải lỗi hệ thống.
  const notStarted = !!decision.error && toApiError(decision.error).problem.status === 404;
  if (notStarted) {
    return (
      <div className="space-y-3">
        <p className="text-muted-foreground text-sm">Chưa có quyết định cho lượt này.</p>
        <Button variant="create" disabled={create.isPending} onClick={() => create.mutate()}>
          Soạn quyết định
        </Button>
        {create.error && <ProblemNotice flash error={create.error} messages={TRI_MESSAGES} />}
      </div>
    );
  }

  return (
    <Loaded query={decision} messages={TRI_MESSAGES}>
      {(d) => (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-3">
            <StatusTag
              tone={d.status === 'Published' || d.status === 'Approved' ? 'success' : 'info'}
            >
              {DECISION_STATUS_LABEL[d.status]}
            </StatusTag>
            {d.suggestedOutcome && (
              <span className="text-sm">
                Gợi ý của hệ thống:{' '}
                <StatusTag tone={statusTone(d.suggestedOutcome)}>
                  {OUTCOME_LABEL[d.suggestedOutcome]}
                </StatusTag>
                {d.suggestedOutcomeClaimCodes.length > 0 &&
                  ` (do ${d.suggestedOutcomeClaimCodes.join(', ')})`}
              </span>
            )}
            <Link to={ROUTES.frameworkHistory(d.frameworkId)} className="text-sm underline">
              Bộ tiêu chí phiên bản {d.frameworkVersion}
            </Link>
            {d.publishedAt && (
              <span className="text-muted-foreground text-sm">
                Công bố {formatShortDateTime(d.publishedAt)}
              </span>
            )}
          </div>
          {suggested.data?.unsettledMandatoryClaimCodes.length ? (
            <Note>
              Còn nhận định chưa chốt: {suggested.data.unsettledMandatoryClaimCodes.join(', ')}.
              {suggested.data.unsettledBlocksApproval && ' Chặn gửi ký duyệt.'}
            </Note>
          ) : null}
          {d.status === 'Draft' ? (
            <DraftSection decision={d} outcomeMode={outcomeMode} />
          ) : (
            <dl className="space-y-1 text-sm">
              <div>
                Kết luận:{' '}
                <StatusTag tone={statusTone(d.finalOutcome)}>
                  {d.finalOutcome
                    ? OUTCOME_LABEL[d.finalOutcome]
                    : 'Không có (mốc không ra kết luận)'}
                </StatusTag>
              </div>
              {d.outcomeNote && <div>Lý do: {d.outcomeNote}</div>}
              {d.revisionDueAt && <div>Hạn sửa: {formatDateTime(d.revisionDueAt)}</div>}
              {d.studentOutcomes.some((s) => s.finalOutcome) && (
                <ul aria-label="Kết luận của từng sinh viên" className="space-y-1 py-1">
                  {d.studentOutcomes.map((s) => {
                    const own = s.effectiveOutcome ?? s.finalOutcome;
                    return (
                      <li key={s.studentId} className="flex flex-wrap items-center gap-2">
                        <span>{s.fullName}</span>
                        {own && <StatusTag tone={statusTone(own)}>{OUTCOME_LABEL[own]}</StatusTag>}
                        {s.outcomeNote && (
                          <span className="text-muted-foreground">{s.outcomeNote}</span>
                        )}
                      </li>
                    );
                  })}
                </ul>
              )}
              <Minutes text={d.minutes} />
            </dl>
          )}
          {d.approvals.length > 0 && (
            <p className="text-muted-foreground text-sm">
              Chữ ký: {d.approvals.filter((a) => a.decision === 'Approved').length}/
              {d.councilMemberCount}
              {d.approvals.some((a) => a.decision === 'Rejected') && ' · có thành viên từ chối'}
            </p>
          )}
          {d.approvals
            .filter((a) => a.decision === 'Rejected' && a.comment)
            .map((a) => (
              <Note key={a.lecturerId}>
                {a.fullName} từ chối ({formatShortDateTime(a.signedAt)}): {a.comment}
              </Note>
            ))}
          {d.status === 'Published' && (
            <PublishedDocuments decision={d} outcomeMode={outcomeMode} />
          )}
          <ActionItems decision={d} sessionId={sessionId} />
          <Workflow decision={d} sessionId={sessionId} />
        </div>
      )}
    </Loaded>
  );
}
