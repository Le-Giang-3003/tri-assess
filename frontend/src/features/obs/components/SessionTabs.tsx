import { useState } from 'react';

import { Note } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useAnalyticsSnapshot, useMetricDefinitions } from '@/features/anl/api/anl-api';
import { ANL_MESSAGES } from '@/features/anl/labels';
import { formatShortDateTime } from '@/lib/format';

import {
  useAddMinute,
  useAttendance,
  useCreateDemoIssue,
  useDeleteDemoIssue,
  useDeleteMinute,
  useDemoIssues,
  useDemoResults,
  useEditMinute,
  useExternalJudgments,
  useMinutes,
  useSaveAttendance,
  useSaveDemoResults,
  useSaveExternalJudgments,
  useUpdateDemoIssue,
} from '../api/obs-api';
import { DEMO_RESULT_LABEL, OBS_MESSAGES, SEVERITY_LABEL } from '../labels';
import type {
  AttendanceSet,
  DemoIssueSeverity,
  DemoResult,
  DemoResultSet,
  MinuteEntry,
} from '../types';
import { JudgmentTable } from './JudgmentTable';

// ── 1. Điểm danh (FR-OBS-07) ────────────────────────────────────────────────────────────────────

function AttendanceForm({ data, sessionId }: { data: AttendanceSet; sessionId: number }) {
  const save = useSaveAttendance(sessionId);
  const [rows, setRows] = useState(() =>
    data.rows.map((r) => ({ ...r, isPresent: r.isPresent, absenceReason: r.absenceReason ?? '' })),
  );
  const set = (i: number, patch: object) =>
    setRows((rs) => rs.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  return (
    <div className="space-y-3">
      <ul>
        {rows.map((r, i) => (
          <li key={r.studentId} className="border-border flex flex-wrap items-center gap-3 border-t py-2">
            <span className="min-w-40 text-sm">{r.studentName}</span>
            <Select
              aria-label={`Điểm danh ${r.studentName}`}
              className="w-auto"
              value={r.isPresent === null ? '' : String(r.isPresent)}
              onChange={(e) => set(i, { isPresent: e.target.value === '' ? null : e.target.value === 'true' })}
            >
              <option value="">Chưa điểm danh</option>
              <option value="true">Có mặt</option>
              <option value="false">Vắng</option>
            </Select>
            {r.isPresent === false && (
              <Input
                aria-label={`Lý do vắng của ${r.studentName}`}
                placeholder="Lý do (không bắt buộc)"
                className="min-w-48 flex-1"
                maxLength={500}
                value={r.absenceReason}
                onChange={(e) => set(i, { absenceReason: e.target.value })}
              />
            )}
          </li>
        ))}
      </ul>
      <Button
        disabled={save.isPending}
        onClick={() =>
          save.mutate(
            rows
              .filter((r) => r.isPresent !== null)
              .map((r) => ({
                studentId: r.studentId,
                isPresent: r.isPresent as boolean,
                absenceReason: r.absenceReason || null,
              })),
          )
        }
      >
        Lưu điểm danh
      </Button>
      {save.error && <ProblemNotice error={save.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

export function AttendanceTab({ sessionId }: { sessionId: number }) {
  const query = useAttendance(sessionId);
  return (
    <Loaded query={query} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-3">
          <p className="text-muted-foreground text-sm">
            Điểm danh buổi review — khác với tỉ lệ dự họp cùng GVHD.{' '}
            {data.isComplete ? 'Đã đủ — có thể đóng buổi.' : 'Chưa đủ — cần điểm danh mọi thành viên trước khi đóng buổi.'}
          </p>
          <AttendanceForm key={`${data.isComplete}-${data.rows.map((r) => r.recordedAt).join()}`} data={data} sessionId={sessionId} />
        </div>
      )}
    </Loaded>
  );
}

// ── 2. Demo (FR-OBS-05) và lỗi demo (FR-OBS-06) ─────────────────────────────────────────────────

const RESULTS = Object.keys(DEMO_RESULT_LABEL) as DemoResult[];

function ResultSelect({ label, value, onChange }: { label: string; value: DemoResult; onChange: (v: DemoResult) => void }) {
  return (
    <Select aria-label={label} className="w-auto" value={value} onChange={(e) => onChange(e.target.value as DemoResult)}>
      {RESULTS.map((r) => (
        <option key={r} value={r}>
          {DEMO_RESULT_LABEL[r]}
        </option>
      ))}
    </Select>
  );
}

function DemoForm({ data, sessionId }: { data: DemoResultSet; sessionId: number }) {
  const save = useSaveDemoResults(sessionId);
  const [sha, setSha] = useState(data.demoBuildSha ?? '');
  const [wf, setWf] = useState(() => Object.fromEntries(data.workflows.map((w) => [w.workflowId, w.demoResult])));
  const [uc, setUc] = useState(() => Object.fromEntries(data.useCases.map((u) => [u.useCaseId, u.demoResult])));
  return (
    <div className="space-y-4">
      <Field label="SHA bản demo" hint="40 ký tự hex; bỏ trống thì giữ giá trị cũ.">
        {(a) => <Input {...a} maxLength={40} value={sha} onChange={(e) => setSha(e.target.value)} />}
      </Field>
      {data.isCommitMismatch === true && (
        <Note dismissible>
          Bản demo ({data.demoBuildSha}) lệch với commit đã niêm phong ({data.sealedCommitSha}) — nên hỏi nhóm.
          Không chặn ghi.
        </Note>
      )}
      <h3 className="text-sm font-semibold">Workflow</h3>
      <ul>
        {data.workflows.map((w) => (
          <li key={w.workflowId} className="border-border flex flex-wrap items-center justify-between gap-2 border-t py-2 text-sm">
            <span>
              {w.code} · {w.title}
            </span>
            <ResultSelect label={`Kết quả ${w.code}`} value={wf[w.workflowId] ?? w.demoResult} onChange={(v) => setWf((s) => ({ ...s, [w.workflowId]: v }))} />
          </li>
        ))}
      </ul>
      <h3 className="text-sm font-semibold">Use case</h3>
      <ul>
        {data.useCases.map((u) => (
          <li key={u.useCaseId} className="border-border flex flex-wrap items-center justify-between gap-2 border-t py-2 text-sm">
            <span>
              {u.code} · {u.name}
              {u.isSelectedForTransactionCheck && <span className="text-muted-foreground"> · kiểm giao dịch</span>}
              {u.isContradictedByDemo && <span className="text-destructive"> · demo mâu thuẫn với lời khai</span>}
            </span>
            <ResultSelect label={`Kết quả ${u.code}`} value={uc[u.useCaseId] ?? u.demoResult} onChange={(v) => setUc((s) => ({ ...s, [u.useCaseId]: v }))} />
          </li>
        ))}
      </ul>
      <Button
        disabled={save.isPending}
        onClick={() =>
          save.mutate({
            demoBuildSha: sha || null,
            workflows: data.workflows.map((w) => ({ workflowId: w.workflowId, demoResult: wf[w.workflowId] ?? w.demoResult, demoNote: w.demoNote })),
            useCases: data.useCases.map((u) => ({
              useCaseId: u.useCaseId,
              demoResult: uc[u.useCaseId] ?? u.demoResult,
              demoTransactionsVerified: u.demoTransactionsVerified,
            })),
          })
        }
      >
        Lưu kết quả demo
      </Button>
      {save.error && <ProblemNotice error={save.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

function IssuesBlock({ sessionId }: { sessionId: number }) {
  const query = useDemoIssues(sessionId);
  const create = useCreateDemoIssue(sessionId);
  const remove = useDeleteDemoIssue(sessionId);
  const update = useUpdateDemoIssue(sessionId);
  const [title, setTitle] = useState('');
  const [severity, setSeverity] = useState<DemoIssueSeverity>('Minor');
  return (
    <div className="space-y-3">
      <h3 className="text-sm font-semibold">Lỗi ghi nhận khi demo</h3>
      <Loaded query={query} rows={3} messages={OBS_MESSAGES}>
        {(set) => (
          <>
            <p className="text-muted-foreground text-sm">
              {set.showStopperCount} chặn demo · {set.logicErrorCount} lỗi logic · {set.minorCount} nhẹ
            </p>
            <ul>
              {set.items.map((i) => (
                <li key={i.id} className="border-border flex flex-wrap items-center justify-between gap-2 border-t py-2 text-sm">
                  <span>
                    #{i.sequence} · {i.title}
                    <span className="text-muted-foreground"> — {i.recordedByName}</span>
                  </span>
                  <Select
                    aria-label={`Mức độ lỗi #${i.sequence}`}
                    className="w-auto"
                    value={i.severity}
                    disabled={update.isPending}
                    onChange={(e) =>
                      update.mutate({
                        id: i.id,
                        title: i.title,
                        severity: e.target.value as DemoIssueSeverity,
                        stepsToReproduce: i.stepsToReproduce,
                        workflowId: i.workflowId,
                      })
                    }
                  >
                    {(Object.keys(SEVERITY_LABEL) as DemoIssueSeverity[]).map((v) => (
                      <option key={v} value={v}>
                        {SEVERITY_LABEL[v]}
                      </option>
                    ))}
                  </Select>
                  <Button variant="outline" size="sm" disabled={remove.isPending} onClick={() => remove.mutate(i.id)}>
                    Xoá
                  </Button>
                </li>
              ))}
            </ul>
          </>
        )}
      </Loaded>
      <form
        className="flex flex-wrap items-end gap-2"
        onSubmit={(e) => {
          e.preventDefault();
          create.mutate({ title, severity }, { onSuccess: () => setTitle('') });
        }}
      >
        <Input aria-label="Tiêu đề lỗi" required maxLength={300} placeholder="Mô tả ngắn lỗi" className="min-w-64 flex-1" value={title} onChange={(e) => setTitle(e.target.value)} />
        <Select aria-label="Mức độ" className="w-auto" value={severity} onChange={(e) => setSeverity(e.target.value as DemoIssueSeverity)}>
          {(Object.keys(SEVERITY_LABEL) as DemoIssueSeverity[]).map((s) => (
            <option key={s} value={s}>
              {SEVERITY_LABEL[s]}
            </option>
          ))}
        </Select>
        <Button type="submit" disabled={create.isPending}>
          Thêm lỗi
        </Button>
      </form>
      {(create.error ?? remove.error ?? update.error) && <ProblemNotice error={create.error ?? remove.error ?? update.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

export function DemoTab({ sessionId }: { sessionId: number }) {
  const query = useDemoResults(sessionId);
  return (
    <div className="space-y-10">
      <Loaded query={query} rows={6} messages={OBS_MESSAGES}>
        {(data) => <DemoForm key={data.workflows.map((w) => w.demoResult).join() + data.useCases.map((u) => u.demoResult).join()} data={data} sessionId={sessionId} />}
      </Loaded>
      <IssuesBlock sessionId={sessionId} />
    </div>
  );
}

// ── 3. Nhận định External (FR-OBS-04) ───────────────────────────────────────────────────────────

export function JudgmentsTab({ sessionId }: { sessionId: number }) {
  const query = useExternalJudgments(sessionId);
  const save = useSaveExternalJudgments(sessionId);
  return (
    <Loaded query={query} rows={6} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-6">
          {data.judgmentLockedAt ? (
            <Note dismissible>
              Đã khoá đánh giá lúc {formatShortDateTime(data.judgmentLockedAt)}. Sửa từ đây phải kèm ghi
              chú; giá trị ban đầu được giữ lại.
            </Note>
          ) : (
            <Note dismissible>Chưa khoá — ghi tự do. Bằng chứng Industry mở sau khi khoá.</Note>
          )}
          <JudgmentTable
            slots={data.claims}
            readOnly={data.sessionStatus !== 'InProgress'}
            requireNote={!!data.judgmentLockedAt}
            saving={save.isPending}
            error={save.error}
            onSave={(input) => save.mutate([input])}
          />
          <div>
            <h3 className="mb-2 text-sm font-semibold">Bằng chứng Industry</h3>
            {data.industryEvidence === null ? (
              <Note>Đang được che đến khi hội đồng khoá đánh giá.</Note>
            ) : data.industryEvidence.length === 0 ? (
              <p className="text-muted-foreground text-sm">Công cụ chưa tìm thấy gì.</p>
            ) : (
              <ul className="divide-border divide-y text-sm">
                {data.industryEvidence.map((o, i) => (
                  <li key={i} className="py-2">
                    {o.claimCode}: {o.level ?? o.value ?? o.status}
                    {o.evidenceRefs && <span className="text-muted-foreground"> — {o.evidenceRefs}</span>}
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>
      )}
    </Loaded>
  );
}

// ── 4. Biên bản (FR-OBS-11) ─────────────────────────────────────────────────────────────────────

function MinuteRow({ entry, readOnly }: { entry: MinuteEntry; readOnly: boolean }) {
  const edit = useEditMinute();
  const remove = useDeleteMinute();
  const [content, setContent] = useState<string | null>(null);
  const error = edit.error ?? remove.error;
  return (
    <li className="border-border space-y-2 border-t py-3">
      <p className="text-muted-foreground text-xs">
        #{entry.sequence} · {entry.authorName} · {formatShortDateTime(entry.createdAt)}
        {entry.lastEditedByName && ` · sửa bởi ${entry.lastEditedByName}`}
      </p>
      {content === null ? (
        <p className="text-sm whitespace-pre-line">{entry.content}</p>
      ) : (
        <Textarea aria-label="Nội dung dòng biên bản" maxLength={2000} value={content} onChange={(e) => setContent(e.target.value)} />
      )}
      {!readOnly && entry.canEdit && (
        <div className="flex gap-2">
          {content === null ? (
            <Button variant="outline" size="sm" onClick={() => setContent(entry.content)}>
              Sửa
            </Button>
          ) : (
            <Button
              size="sm"
              disabled={edit.isPending || !content.trim()}
              onClick={() => edit.mutate({ id: entry.id, content, rowVersion: entry.rowVersion }, { onSuccess: () => setContent(null) })}
            >
              Lưu
            </Button>
          )}
          <Button variant="outline" size="sm" disabled={remove.isPending} onClick={() => remove.mutate({ id: entry.id, rowVersion: entry.rowVersion })}>
            Xoá
          </Button>
        </div>
      )}
      {error && <ProblemNotice error={error} messages={OBS_MESSAGES} />}
    </li>
  );
}

export function MinutesTab({ sessionId }: { sessionId: number }) {
  const query = useMinutes(sessionId);
  const add = useAddMinute(sessionId);
  const [text, setText] = useState('');
  return (
    <Loaded query={query} rows={5} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-4">
          <Hint label="Tự nạp lại">
            Tự nạp lại mỗi 5 giây (chưa có kênh realtime). Bạn là {data.myCouncilRole}.
          </Hint>
          {data.isReadOnly && <Note dismissible>{OBS_MESSAGES.MINUTES_READ_ONLY}</Note>}
          {data.entries.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              {data.isReadOnly
                ? 'Phiên này không có dòng biên bản nào.'
                : 'Chưa có dòng biên bản nào — thêm dòng đầu tiên ở ô bên dưới.'}
            </p>
          ) : (
            <ul>
              {data.entries.map((e) => (
                <MinuteRow key={`${e.id}-${e.rowVersion}`} entry={e} readOnly={data.isReadOnly} />
              ))}
            </ul>
          )}
          {!data.isReadOnly && (
            <form
              className="space-y-2"
              onSubmit={(e) => {
                e.preventDefault();
                add.mutate(text, { onSuccess: () => setText('') });
              }}
            >
              <Textarea aria-label="Dòng biên bản mới" required maxLength={2000} value={text} onChange={(e) => setText(e.target.value)} />
              <Button type="submit" disabled={add.isPending || !text.trim()}>
                Thêm dòng
              </Button>
              {add.error && <ProblemNotice error={add.error} messages={OBS_MESSAGES} />}
            </form>
          )}
        </div>
      )}
    </Loaded>
  );
}

// ── 5. Số đo công cụ (FR-ANL-02, FR-ANL-03) ─────────────────────────────────────────────────────

/** Snapshot chụp lúc niêm phong; trước khi khoá server trả 403 `FORBIDDEN_BEFORE_JUDGMENT_LOCK`, hiện như lời chờ. */
export function MetricsTab({ submissionId }: { submissionId: number | undefined }) {
  const query = useAnalyticsSnapshot(submissionId);
  const defs = useMetricDefinitions();
  const name = (key: string) => defs.data?.find((d) => d.key === key)?.name ?? key;
  if (!submissionId) return <Note>Nhóm chưa có bộ minh chứng.</Note>;
  return (
    <Loaded query={query} rows={5} messages={ANL_MESSAGES}>
      {(snap) => (
        <div className="space-y-3">
          <p className="text-muted-foreground text-sm">
            Chụp {formatShortDateTime(snap.collectedAt)} tại commit {snap.commitSha.slice(0, 7)}
            {snap.toolVersions && ` · ${Object.entries(snap.toolVersions).map(([k, v]) => `${k} ${v}`).join(', ')}`}
          </p>
          {snap.status === 'Failed' && <Note>Công cụ lỗi khi chụp: {snap.errorMessage ?? 'không rõ lý do'}.</Note>}
          {snap.status === 'Succeeded' && snap.values.length === 0 && (
            <Note>Snapshot không có số đo nào — repository có thể chưa được đồng bộ trước lúc niêm phong.</Note>
          )}
          <ul className="divide-border divide-y text-sm">
            {snap.values.map((v, i) => (
              <li key={i} className="flex justify-between gap-4 py-2">
                <span>
                  {name(v.metricKey)}
                  {v.studentName && <span className="text-muted-foreground"> — {v.studentName}</span>}
                </span>
                <span className="tabular-nums">
                  {v.value}
                  {v.unit ? ` ${v.unit}` : ''}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </Loaded>
  );
}
