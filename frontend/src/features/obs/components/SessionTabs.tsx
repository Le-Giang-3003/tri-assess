import {
  AlertTriangle,
  Check,
  ChevronDown,
  ChevronUp,
  Pencil,
  RefreshCw,
  Trash2,
  UserCheck,
  UserX,
} from 'lucide-react';
import { useEffect, useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useAnalyticsSnapshot, useMetricDefinitions } from '@/features/anl/api/anl-api';
import { ANL_MESSAGES } from '@/features/anl/labels';
import { TEAM_STATUS_LABEL } from '@/features/reg/labels';
import type { UseCaseTeamStatus } from '@/features/reg/types';
import { formatClock, formatShortDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { statusTone } from '@/lib/status-tone';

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
import {
  DEMO_RESULT_LABEL,
  LEVEL_LABEL,
  OBS_MESSAGES,
  OBSERVATION_STATUS_LABEL,
  SEVERITY_LABEL,
} from '../labels';
import type {
  AttendanceSet,
  DemoIssueSet,
  DemoIssueSeverity,
  DemoResult,
  DemoResultSet,
  MinuteEntry,
} from '../types';
import { JudgmentTable } from './JudgmentTable';
import { SourceBadge } from './SourceBadge';

// ── 1. Điểm danh (FR-OBS-07) ────────────────────────────────────────────────────────────────────

function AttendanceForm({
  data,
  save,
  readOnly,
}: {
  data: AttendanceSet;
  save: ReturnType<typeof useSaveAttendance>;
  readOnly: boolean;
}) {
  const [rows, setRows] = useState(() =>
    data.rows.map((r) => ({ ...r, isPresent: r.isPresent, absenceReason: r.absenceReason ?? '' })),
  );
  const set = (i: number, patch: object) =>
    setRows((rs) => rs.map((r, j) => (j === i ? { ...r, ...patch } : r)));

  const markedCount = rows.filter((r) => r.isPresent !== null).length;
  const dirty = rows.some((r, i) => {
    const orig = data.rows[i];
    return r.isPresent !== orig?.isPresent || r.absenceReason !== (orig?.absenceReason ?? '');
  });

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <p className="figures text-muted-foreground text-sm">
            Đã điểm danh {markedCount} / {rows.length} thành viên
          </p>
          {dirty && !readOnly && <StatusTag tone="warning">Có thay đổi chưa lưu</StatusTag>}
        </div>
        {!readOnly && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={() =>
              setRows((rs) => rs.map((r) => ({ ...r, isPresent: true, absenceReason: '' })))
            }
          >
            Đánh dấu tất cả có mặt
          </Button>
        )}
      </div>

      <ul
        className="record-scroll border-border divide-border divide-y rounded-lg border"
        aria-label="Danh sách sinh viên"
        tabIndex={0}
      >
        {rows.map((r, i) => (
          <li
            key={r.studentId}
            className="hover:bg-surface-subtle/40 flex flex-wrap items-center gap-3 px-3 py-2.5 transition-colors"
          >
            <div className="min-w-44">
              <div className="text-sm font-medium">{r.studentName}</div>
              <div className="figures text-muted-foreground text-xs">
                {r.studentCode ?? ''}
                {r.recordedAt && ` · ghi ${formatShortDateTime(r.recordedAt)}`}
              </div>
            </div>
            <div
              className="flex items-center gap-1.5"
              role="group"
              aria-label={`Điểm danh ${r.studentName}`}
            >
              <Button
                type="button"
                size="sm"
                variant={r.isPresent === true ? 'default' : 'outline'}
                aria-pressed={r.isPresent === true}
                disabled={readOnly}
                onClick={() => set(i, { isPresent: r.isPresent === true ? null : true })}
              >
                <UserCheck className="size-3.5" aria-hidden="true" />
                Có mặt
              </Button>
              <Button
                type="button"
                size="sm"
                variant={r.isPresent === false ? 'destructive' : 'outline'}
                className={
                  r.isPresent === false
                    ? 'border-destructive/60 font-semibold'
                    : 'text-muted-foreground'
                }
                aria-pressed={r.isPresent === false}
                disabled={readOnly}
                onClick={() => set(i, { isPresent: r.isPresent === false ? null : false })}
              >
                <UserX className="size-3.5" aria-hidden="true" />
                Vắng
              </Button>
            </div>
            {r.isPresent === false && (
              <Input
                aria-label={`Lý do vắng của ${r.studentName}`}
                placeholder="Lý do vắng (không bắt buộc)"
                className="min-w-48 flex-1"
                disabled={readOnly}
                maxLength={500}
                value={r.absenceReason}
                onChange={(e) => set(i, { absenceReason: e.target.value })}
              />
            )}
          </li>
        ))}
      </ul>

      {save.isSuccess && <ActionSuccess onClose={save.reset}>Đã lưu điểm danh.</ActionSuccess>}
      {!readOnly && (
        <Button
          disabled={save.isPending || markedCount === 0}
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
      )}
      {save.error && <ProblemNotice flash error={save.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

export function AttendanceTab({
  sessionId,
  readOnly = false,
}: {
  sessionId: number;
  readOnly?: boolean;
}) {
  const query = useAttendance(sessionId);
  // Lưu xong form gắn lại theo `key`: giữ mutation ở đây để báo "đã lưu" không mất theo.
  const save = useSaveAttendance(sessionId);
  return (
    <Loaded query={query} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-2 text-sm">
            <StatusTag tone={data.isComplete ? 'success' : 'warning'}>
              {data.isComplete && <Check className="size-3" aria-hidden="true" />}
              {data.isComplete ? 'Đã điểm danh đủ' : 'Chưa điểm danh đủ'}
            </StatusTag>
            <span className="text-muted-foreground">
              Điểm danh buổi review (nuôi nhận định C5) — khác với tỉ lệ dự họp cùng GVHD (S2).
            </span>
          </div>
          {readOnly && (
            <Note>Phiên không ở trạng thái Đang diễn ra — bảng điểm danh đang chỉ đọc.</Note>
          )}
          <AttendanceForm
            key={`${data.isComplete}-${data.rows.map((r) => `${r.isPresent}-${r.recordedAt}`).join()}`}
            data={data}
            save={save}
            readOnly={readOnly}
          />
        </div>
      )}
    </Loaded>
  );
}

// ── 2. Demo (FR-OBS-05) và lỗi demo (FR-OBS-06) ─────────────────────────────────────────────────

const RESULTS = Object.keys(DEMO_RESULT_LABEL) as DemoResult[];

function ResultSelect({
  label,
  value,
  disabled,
  onChange,
}: {
  label: string;
  value: DemoResult;
  disabled?: boolean;
  onChange: (v: DemoResult) => void;
}) {
  return (
    <Select
      aria-label={label}
      className="w-auto min-w-32"
      disabled={disabled}
      value={value}
      onChange={(e) => onChange(e.target.value as DemoResult)}
    >
      {RESULTS.map((r) => (
        <option key={r} value={r}>
          {DEMO_RESULT_LABEL[r]}
        </option>
      ))}
    </Select>
  );
}

function DemoForm({
  data,
  save,
  readOnly,
}: {
  data: DemoResultSet;
  save: ReturnType<typeof useSaveDemoResults>;
  readOnly: boolean;
}) {
  const [sha, setSha] = useState(data.demoBuildSha ?? '');
  const [wf, setWf] = useState(() =>
    Object.fromEntries(data.workflows.map((w) => [w.workflowId, w.demoResult])),
  );
  const [wfNotes, setWfNotes] = useState(() =>
    Object.fromEntries(data.workflows.map((w) => [w.workflowId, w.demoNote ?? ''])),
  );
  const [uc, setUc] = useState(() =>
    Object.fromEntries(data.useCases.map((u) => [u.useCaseId, u.demoResult])),
  );
  const [ucTx, setUcTx] = useState<Record<number, boolean | null>>(() =>
    Object.fromEntries(data.useCases.map((u) => [u.useCaseId, u.demoTransactionsVerified])),
  );
  const [ucFilter, setUcFilter] = useState<'all' | 'notDemoed' | 'contradicted' | 'tx'>('all');

  const wfPassed = data.workflows.filter(
    (w) => (wf[w.workflowId] ?? w.demoResult) === 'Passed',
  ).length;
  const ucPassed = data.useCases.filter(
    (u) => (uc[u.useCaseId] ?? u.demoResult) === 'Passed',
  ).length;
  const contradictedCount = data.useCases.filter((u) => u.isContradictedByDemo).length;
  const notDemoedUcCount = data.useCases.filter(
    (u) => (uc[u.useCaseId] ?? u.demoResult) === 'NotDemoed',
  ).length;
  const txCheckCount = data.useCases.filter((u) => u.isSelectedForTransactionCheck).length;

  const dirty =
    sha !== (data.demoBuildSha ?? '') ||
    data.workflows.some(
      (w) =>
        (wf[w.workflowId] ?? w.demoResult) !== w.demoResult ||
        (wfNotes[w.workflowId] ?? '') !== (w.demoNote ?? ''),
    ) ||
    data.useCases.some(
      (u) =>
        (uc[u.useCaseId] ?? u.demoResult) !== u.demoResult ||
        (ucTx[u.useCaseId] ?? null) !== u.demoTransactionsVerified,
    );

  const visibleUseCases = data.useCases.filter((u) => {
    if (ucFilter === 'notDemoed') return (uc[u.useCaseId] ?? u.demoResult) === 'NotDemoed';
    if (ucFilter === 'contradicted') return u.isContradictedByDemo;
    if (ucFilter === 'tx') return u.isSelectedForTransactionCheck;
    return true;
  });

  return (
    <div className="space-y-6">
      <div className="border-border bg-surface-subtle/50 flex flex-wrap items-center justify-between gap-2 rounded-md border px-3 py-2 text-xs">
        <div className="figures flex flex-wrap items-center gap-x-3 gap-y-1">
          <span>
            Workflow đạt:{' '}
            <strong>
              {wfPassed}/{data.workflows.length}
            </strong>
          </span>
          <span>
            Use case đạt:{' '}
            <strong>
              {ucPassed}/{data.useCases.length}
            </strong>
          </span>
          {contradictedCount > 0 && (
            <span className="text-status-error font-medium">
              Mâu thuẫn lời khai: {contradictedCount}
            </span>
          )}
        </div>
        {dirty && !readOnly && <StatusTag tone="warning">Có thay đổi chưa lưu</StatusTag>}
      </div>
      <div className="space-y-2">
        <Field label="SHA bản demo" hint="40 ký tự hex; bỏ trống thì giữ giá trị cũ.">
          {(a) => (
            <Input
              {...a}
              className="max-w-lg font-mono text-xs"
              disabled={readOnly}
              maxLength={40}
              value={sha}
              onChange={(e) => setSha(e.target.value)}
            />
          )}
        </Field>
        {data.isCommitMismatch === true && (
          <div
            role="status"
            className="border-status-warning/60 bg-status-warning-bg text-status-warning flex items-start gap-2 rounded-md border px-3 py-2.5 text-sm"
          >
            <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
            <div className="min-w-0 space-y-0.5">
              <p className="font-medium">Bản demo lệch với commit đã niêm phong (BR-42)</p>
              <p className="text-xs break-all">
                Demo: <span className="font-mono">{data.demoBuildSha}</span> · Niêm phong:{' '}
                <span className="font-mono">{data.sealedCommitSha}</span> — Hội đồng nên hỏi nhóm;
                vẫn ghi nhận kết quả demo bình thường.
              </p>
            </div>
          </div>
        )}
      </div>

      <div className="space-y-2">
        <h3 className="text-sm font-semibold">Workflow ({data.workflows.length})</h3>
        {data.workflows.length === 0 ? (
          <p className="text-muted-foreground text-sm">
            Chưa có workflow nào được chốt cho mốc này.
          </p>
        ) : (
          <ul className="record-scroll" aria-label="Workflow đã chốt" tabIndex={0}>
            {data.workflows.map((w) => (
              <li key={w.workflowId} className="border-border space-y-2 border-t py-2.5 text-sm">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="font-medium">
                    <span className="figures text-muted-foreground">{w.code}</span> · {w.title}
                  </span>
                  <ResultSelect
                    label={`Kết quả ${w.code}`}
                    disabled={readOnly}
                    value={wf[w.workflowId] ?? w.demoResult}
                    onChange={(v) => setWf((s) => ({ ...s, [w.workflowId]: v }))}
                  />
                </div>
                <Input
                  aria-label={`Ghi chú demo ${w.code}`}
                  placeholder="Ghi chú khi demo workflow (không bắt buộc)"
                  className="text-xs"
                  disabled={readOnly}
                  maxLength={500}
                  value={wfNotes[w.workflowId] ?? ''}
                  onChange={(e) => setWfNotes((s) => ({ ...s, [w.workflowId]: e.target.value }))}
                />
              </li>
            ))}
          </ul>
        )}
      </div>

      <div className="space-y-2">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-semibold">Use case ({data.useCases.length})</h3>
          {data.useCases.length > 0 && (
            <div className="pill-glide border-border before:bg-selected-bg inline-flex flex-wrap rounded-md border p-0.5 text-xs before:rounded">
              {(
                [
                  ['all', `Tất cả (${data.useCases.length})`],
                  ['notDemoed', `Chưa demo (${notDemoedUcCount})`],
                  ['contradicted', `Mâu thuẫn (${contradictedCount})`],
                  ['tx', `Kiểm giao dịch (${txCheckCount})`],
                ] as const
              ).map(([key, label]) => (
                <button
                  key={key}
                  type="button"
                  aria-pressed={ucFilter === key}
                  onClick={() => setUcFilter(key)}
                  className={`rounded px-2 py-1 ${
                    ucFilter === key
                      ? 'bg-selected-bg text-selected-fg font-medium'
                      : 'text-muted-foreground'
                  }`}
                >
                  {label}
                </button>
              ))}
            </div>
          )}
        </div>
        {data.useCases.length === 0 ? (
          <p className="text-muted-foreground text-sm">Nhóm chưa đăng ký use case nào.</p>
        ) : visibleUseCases.length === 0 ? (
          <p className="text-muted-foreground text-sm">
            Không có use case nào khớp bộ lọc đang chọn.
          </p>
        ) : (
          <ul className="record-scroll" aria-label="Use case đánh giá" tabIndex={0}>
            {visibleUseCases.map((u) => (
              <li
                key={u.useCaseId}
                className="border-border flex flex-wrap items-start justify-between gap-3 border-t py-2.5 text-sm"
              >
                <div className="min-w-0 space-y-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-medium">
                      <span className="figures text-muted-foreground">{u.code}</span> · {u.name}
                    </span>
                    {u.isSelectedForTransactionCheck && (
                      <StatusTag tone="strong">Kiểm giao dịch ngẫu nhiên</StatusTag>
                    )}
                    {u.isContradictedByDemo && (
                      <StatusTag tone="alert">
                        <AlertTriangle className="size-3" aria-hidden="true" />
                        Demo mâu thuẫn lời khai
                      </StatusTag>
                    )}
                  </div>
                  <p className="text-muted-foreground text-xs">
                    Nhóm khai:{' '}
                    <StatusTag tone={statusTone(u.teamStatus)}>
                      {TEAM_STATUS_LABEL[u.teamStatus as UseCaseTeamStatus] ?? u.teamStatus}
                    </StatusTag>
                    {' · '}
                    <span className="figures">{u.transactionCount} giao dịch</span>
                    {u.isCompleted && ' · Đã chứng minh hoàn thành (BR-33)'}
                  </p>
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  {u.isSelectedForTransactionCheck && (
                    <Select
                      aria-label={`Kiểm tra giao dịch ${u.code}`}
                      className="w-auto min-w-36"
                      disabled={readOnly}
                      value={
                        ucTx[u.useCaseId] === null || ucTx[u.useCaseId] === undefined
                          ? ''
                          : String(ucTx[u.useCaseId])
                      }
                      onChange={(e) =>
                        setUcTx((s) => ({
                          ...s,
                          [u.useCaseId]: e.target.value === '' ? null : e.target.value === 'true',
                        }))
                      }
                    >
                      <option value="">Giao dịch: Chưa kiểm</option>
                      <option value="true">Giao dịch: Đạt</option>
                      <option value="false">Giao dịch: Chưa đạt</option>
                    </Select>
                  )}
                  <ResultSelect
                    label={`Kết quả ${u.code}`}
                    disabled={readOnly}
                    value={uc[u.useCaseId] ?? u.demoResult}
                    onChange={(v) => setUc((s) => ({ ...s, [u.useCaseId]: v }))}
                  />
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>

      {save.isSuccess && <ActionSuccess onClose={save.reset}>Đã lưu kết quả demo.</ActionSuccess>}
      {!readOnly && (
        <Button
          disabled={save.isPending}
          onClick={() =>
            save.mutate({
              demoBuildSha: sha || null,
              workflows: data.workflows.map((w) => ({
                workflowId: w.workflowId,
                demoResult: wf[w.workflowId] ?? w.demoResult,
                demoNote: (wfNotes[w.workflowId] ?? '').trim() || null,
              })),
              useCases: data.useCases.map((u) => ({
                useCaseId: u.useCaseId,
                demoResult: uc[u.useCaseId] ?? u.demoResult,
                demoTransactionsVerified: ucTx[u.useCaseId] ?? null,
              })),
            })
          }
        >
          Lưu kết quả demo
        </Button>
      )}
      {save.error && <ProblemNotice flash error={save.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

type IssueItem = DemoIssueSet['items'][number];

function IssueRow({
  item,
  workflows,
  readOnly,
  onUpdate,
  onDelete,
  updating,
  deleting,
}: {
  item: IssueItem;
  workflows: DemoResultSet['workflows'];
  readOnly: boolean;
  onUpdate: (patch: {
    id: number;
    title: string;
    severity: DemoIssueSeverity;
    stepsToReproduce: string | null;
    screenshotStorageKey: string | null;
    workflowId: number | null;
  }) => Promise<unknown>;
  onDelete: (id: number) => Promise<unknown>;
  updating: boolean;
  deleting: boolean;
}) {
  const [editing, setEditing] = useState(false);
  const [title, setTitle] = useState(item.title);
  const [severity, setSeverity] = useState<DemoIssueSeverity>(item.severity);
  const [workflowId, setWorkflowId] = useState<string>(
    item.workflowId ? String(item.workflowId) : '',
  );
  const [steps, setSteps] = useState(item.stepsToReproduce ?? '');
  const [screenshotKey, setScreenshotKey] = useState(item.screenshotStorageKey ?? '');

  const linkedWf = workflows.find((w) => w.workflowId === item.workflowId);
  const severityTone =
    item.severity === 'ShowStopper'
      ? 'alert'
      : item.severity === 'LogicError'
        ? 'strong'
        : 'neutral';

  if (editing) {
    return (
      <li className="border-border bg-surface-subtle/50 space-y-3 rounded-md border p-3 text-sm">
        <div className="flex flex-wrap gap-2">
          <Input
            aria-label={`Sửa tiêu đề lỗi #${item.sequence}`}
            className="min-w-56 flex-1"
            maxLength={300}
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
          <Select
            aria-label={`Sửa mức độ lỗi #${item.sequence}`}
            className="w-auto"
            value={severity}
            onChange={(e) => setSeverity(e.target.value as DemoIssueSeverity)}
          >
            {(Object.keys(SEVERITY_LABEL) as DemoIssueSeverity[]).map((v) => (
              <option key={v} value={v}>
                {SEVERITY_LABEL[v]}
              </option>
            ))}
          </Select>
          {workflows.length > 0 && (
            <Select
              aria-label={`Workflow của lỗi #${item.sequence}`}
              className="w-auto"
              value={workflowId}
              onChange={(e) => setWorkflowId(e.target.value)}
            >
              <option value="">Không gắn workflow</option>
              {workflows.map((w) => (
                <option key={w.workflowId} value={w.workflowId}>
                  {w.code} · {w.title}
                </option>
              ))}
            </Select>
          )}
        </div>
        <Textarea
          aria-label={`Bước tái hiện lỗi #${item.sequence}`}
          placeholder="Bước tái hiện (không bắt buộc)"
          maxLength={2000}
          rows={2}
          value={steps}
          onChange={(e) => setSteps(e.target.value)}
        />
        <Input
          aria-label={`Mã ảnh chụp lỗi #${item.sequence}`}
          placeholder="Key ảnh chụp màn hình (không bắt buộc)"
          className="font-mono text-xs"
          maxLength={500}
          value={screenshotKey}
          onChange={(e) => setScreenshotKey(e.target.value)}
        />
        <div className="flex gap-2">
          <Button
            type="button"
            size="sm"
            disabled={updating || !title.trim()}
            onClick={() => {
              void onUpdate({
                id: item.id,
                title: title.trim(),
                severity,
                stepsToReproduce: steps.trim() || null,
                screenshotStorageKey: screenshotKey.trim() || null,
                workflowId: workflowId ? Number(workflowId) : null,
              }).then(() => setEditing(false));
            }}
          >
            Lưu
          </Button>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            disabled={updating}
            onClick={() => {
              setTitle(item.title);
              setSeverity(item.severity);
              setWorkflowId(item.workflowId ? String(item.workflowId) : '');
              setSteps(item.stepsToReproduce ?? '');
              setScreenshotKey(item.screenshotStorageKey ?? '');
              setEditing(false);
            }}
          >
            Huỷ
          </Button>
        </div>
      </li>
    );
  }

  return (
    <li className="border-border flex flex-wrap items-start justify-between gap-3 border-t py-2.5 text-sm">
      <div className="min-w-0 flex-1 space-y-1">
        <div className="flex flex-wrap items-center gap-2">
          <span className="figures text-muted-foreground">#{item.sequence}</span>
          <StatusTag tone={severityTone}>{SEVERITY_LABEL[item.severity]}</StatusTag>
          <span className="font-medium">{item.title}</span>
          {linkedWf && (
            <span className="figures bg-surface-subtle text-muted-foreground rounded px-1.5 py-0.5 text-xs">
              {linkedWf.code}
            </span>
          )}
        </div>
        {item.stepsToReproduce && (
          <p className="text-muted-foreground text-xs whitespace-pre-line">
            {item.stepsToReproduce}
          </p>
        )}
        <p className="text-muted-foreground text-xs">
          {item.recordedByName} · {formatShortDateTime(item.updatedAt)}
          {item.screenshotStorageKey && (
            <span className="font-mono"> · ảnh: {item.screenshotStorageKey}</span>
          )}
        </p>
      </div>
      {!readOnly && (
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => setEditing(true)}>
            <Pencil className="size-3.5" aria-hidden="true" />
            Sửa
          </Button>
          <InlineConfirm
            variant="destructive"
            label={
              <>
                <Trash2 className="size-3.5" aria-hidden="true" />
                Xoá
              </>
            }
            confirmLabel="Xoá lỗi"
            consequence="Lỗi bị xoá cứng khỏi danh sách (nội dung vẫn lưu trong nhật ký hệ thống)."
            pending={deleting}
            onConfirm={() => onDelete(item.id)}
          />
        </div>
      )}
    </li>
  );
}

function IssuesBlock({
  sessionId,
  workflows,
  readOnly,
}: {
  sessionId: number;
  workflows: DemoResultSet['workflows'];
  readOnly: boolean;
}) {
  const query = useDemoIssues(sessionId);
  const create = useCreateDemoIssue(sessionId);
  const remove = useDeleteDemoIssue(sessionId);
  const update = useUpdateDemoIssue(sessionId);
  const [title, setTitle] = useState('');
  const [severity, setSeverity] = useState<DemoIssueSeverity>('Minor');
  const [workflowId, setWorkflowId] = useState('');
  const [steps, setSteps] = useState('');
  const [screenshotKey, setScreenshotKey] = useState('');
  const [showDetails, setShowDetails] = useState(false);

  return (
    <div className="space-y-4">
      <h3 className="text-sm font-semibold">Lỗi ghi nhận khi demo</h3>
      <Loaded query={query} rows={3} messages={OBS_MESSAGES}>
        {(set) => (
          <>
            <div className="flex flex-wrap items-center gap-2 text-sm">
              <StatusTag tone={set.showStopperCount > 0 ? 'alert' : 'neutral'}>
                <span className="figures">{set.showStopperCount}</span> chặn demo
              </StatusTag>
              <StatusTag tone={set.logicErrorCount > 0 ? 'warning' : 'neutral'}>
                <span className="figures">{set.logicErrorCount}</span> lỗi logic
              </StatusTag>
              <StatusTag tone="neutral">
                <span className="figures">{set.minorCount}</span> nhẹ
              </StatusTag>
            </div>
            {set.items.length === 0 ? (
              <p className="text-muted-foreground text-sm">Chưa ghi nhận lỗi demo nào.</p>
            ) : (
              <ul className="record-scroll" aria-label="Lỗi demo" tabIndex={0}>
                {set.items.map((i) => (
                  <IssueRow
                    key={`${i.id}-${i.updatedAt}`}
                    item={i}
                    workflows={workflows}
                    readOnly={readOnly}
                    updating={update.isPending}
                    deleting={remove.isPending}
                    onUpdate={(patch) => update.mutateAsync(patch)}
                    onDelete={(id) => remove.mutateAsync(id)}
                  />
                ))}
              </ul>
            )}
          </>
        )}
      </Loaded>
      {!readOnly && (
        <form
          className="border-border space-y-3 rounded-md border p-3"
          onSubmit={(e) => {
            e.preventDefault();
            create.mutate(
              {
                title: title.trim(),
                severity,
                workflowId: workflowId ? Number(workflowId) : null,
                stepsToReproduce: steps.trim() || null,
                screenshotStorageKey: screenshotKey.trim() || null,
              },
              {
                onSuccess: () => {
                  setTitle('');
                  setSteps('');
                  setScreenshotKey('');
                  setWorkflowId('');
                },
              },
            );
          }}
        >
          <div className="flex flex-wrap items-end gap-2">
            <Input
              aria-label="Tiêu đề lỗi"
              required
              maxLength={300}
              placeholder="Mô tả ngắn lỗi phát hiện khi demo"
              className="min-w-64 flex-1"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
            />
            <Select
              aria-label="Mức độ"
              className="w-auto"
              value={severity}
              onChange={(e) => setSeverity(e.target.value as DemoIssueSeverity)}
            >
              {(Object.keys(SEVERITY_LABEL) as DemoIssueSeverity[]).map((s) => (
                <option key={s} value={s}>
                  {SEVERITY_LABEL[s]}
                </option>
              ))}
            </Select>
            <Button
              type="button"
              variant="ghost"
              size="sm"
              aria-expanded={showDetails}
              onClick={() => setShowDetails((v) => !v)}
            >
              Chi tiết
              {showDetails ? (
                <ChevronUp className="size-3.5" aria-hidden="true" />
              ) : (
                <ChevronDown className="size-3.5" aria-hidden="true" />
              )}
            </Button>
            <Button variant="create" type="submit" disabled={create.isPending}>
              Thêm lỗi
            </Button>
          </div>
          {showDetails && (
            <div className="grid gap-3 pt-1 sm:grid-cols-2">
              {workflows.length > 0 && (
                <Field label="Workflow liên quan">
                  {(a) => (
                    <Select
                      {...a}
                      value={workflowId}
                      onChange={(e) => setWorkflowId(e.target.value)}
                    >
                      <option value="">Không chọn</option>
                      {workflows.map((w) => (
                        <option key={w.workflowId} value={w.workflowId}>
                          {w.code} · {w.title}
                        </option>
                      ))}
                    </Select>
                  )}
                </Field>
              )}
              <Field label="Key ảnh chụp màn hình">
                {(a) => (
                  <Input
                    {...a}
                    className="font-mono text-xs"
                    maxLength={500}
                    placeholder="Ví dụ: screenshots/issue-1.png"
                    value={screenshotKey}
                    onChange={(e) => setScreenshotKey(e.target.value)}
                  />
                )}
              </Field>
              <div className="sm:col-span-2">
                <Field label="Bước tái hiện">
                  {(a) => (
                    <Textarea
                      {...a}
                      maxLength={2000}
                      rows={2}
                      value={steps}
                      onChange={(e) => setSteps(e.target.value)}
                    />
                  )}
                </Field>
              </div>
            </div>
          )}
        </form>
      )}
      {(create.error ?? remove.error ?? update.error) && (
        <ProblemNotice
          flash
          error={create.error ?? remove.error ?? update.error}
          messages={OBS_MESSAGES}
        />
      )}
    </div>
  );
}

export function DemoTab({
  sessionId,
  readOnly = false,
}: {
  sessionId: number;
  readOnly?: boolean;
}) {
  const query = useDemoResults(sessionId);
  const save = useSaveDemoResults(sessionId);
  return (
    <div className="space-y-10">
      {readOnly && (
        <Note>Phiên không ở trạng thái Đang diễn ra — kết quả demo và lỗi đang chỉ đọc.</Note>
      )}
      <Loaded query={query} rows={6} messages={OBS_MESSAGES}>
        {(data) => (
          <DemoForm
            key={
              data.workflows.map((w) => `${w.demoResult}-${w.demoNote ?? ''}`).join() +
              data.useCases.map((u) => `${u.demoResult}-${u.demoTransactionsVerified}`).join()
            }
            data={data}
            save={save}
            readOnly={readOnly}
          />
        )}
      </Loaded>
      <IssuesBlock
        sessionId={sessionId}
        workflows={query.data?.workflows ?? []}
        readOnly={readOnly}
      />
    </div>
  );
}

// ── 3. Nhận định External (FR-OBS-04) ───────────────────────────────────────────────────────────

export function JudgmentsTab({ sessionId }: { sessionId: number }) {
  const query = useExternalJudgments(sessionId);
  const save = useSaveExternalJudgments(sessionId);
  return (
    <Loaded query={query} rows={6} messages={OBS_MESSAGES}>
      {(data) => {
        const slotMap = new Map(
          data.claims.map((c) => [`${c.claimDefinitionId}-${c.studentId ?? 'team'}`, c]),
        );
        return (
          <div className="space-y-6">
            <div className="flex flex-wrap items-center gap-2">
              <SourceBadge source="External" note="Hội đồng" />
              {data.judgmentLockedAt ? (
                <span className="text-muted-foreground text-xs">
                  Đã khoá đánh giá lúc {formatShortDateTime(data.judgmentLockedAt)}
                </span>
              ) : (
                <span className="text-muted-foreground text-xs">
                  Chưa khoá — ghi tự do; bằng chứng Industry mở sau khi khoá
                </span>
              )}
            </div>

            {data.judgmentLockedAt ? (
              <Note dismissible>
                Đã khoá đánh giá lúc {formatShortDateTime(data.judgmentLockedAt)}. Sửa từ đây phải
                kèm ghi chú; giá trị ban đầu được giữ lại.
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

            <div className="border-border space-y-3 border-t pt-6">
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="text-sm font-semibold">Bằng chứng đối chiếu</h3>
                <SourceBadge source="Industry" note="Công cụ + AI" />
              </div>
              {data.industryEvidence === null ? (
                <Note>Đang được che đến khi hội đồng khoá đánh giá (BR-31).</Note>
              ) : data.industryEvidence.length === 0 ? (
                <p className="text-muted-foreground text-sm">Công cụ chưa tìm thấy gì.</p>
              ) : (
                <ul
                  className="record-scroll divide-border divide-y text-sm"
                  aria-label="Minh chứng từ công cụ"
                  tabIndex={0}
                >
                  {data.industryEvidence.map((o, i) => {
                    const matched = slotMap.get(`${o.claimDefinitionId}-${o.studentId ?? 'team'}`);
                    const displayValue =
                      o.status === 'Unavailable'
                        ? OBSERVATION_STATUS_LABEL.Unavailable
                        : o.level
                          ? LEVEL_LABEL[o.level]
                          : o.value !== null
                            ? String(o.value)
                            : OBSERVATION_STATUS_LABEL[o.status];
                    return (
                      <li
                        key={i}
                        className="flex flex-wrap items-baseline justify-between gap-2 py-2.5"
                      >
                        <div className="min-w-0">
                          <span className="figures font-medium">{o.claimCode}</span>
                          {matched && <span> · {matched.title}</span>}
                          {matched?.studentName && (
                            <span className="text-muted-foreground"> — {matched.studentName}</span>
                          )}
                          {o.evidenceRefs && (
                            <p className="text-muted-foreground font-mono text-xs break-all">
                              {o.evidenceRefs}
                            </p>
                          )}
                        </div>
                        <StatusTag tone={o.status === 'Unavailable' ? 'neutral' : 'strong'}>
                          {displayValue}
                        </StatusTag>
                      </li>
                    );
                  })}
                </ul>
              )}
            </div>
          </div>
        );
      }}
    </Loaded>
  );
}

// ── 4. Biên bản (FR-OBS-11) ─────────────────────────────────────────────────────────────────────

interface ConflictInfo {
  currentContent: string;
  currentRowVersion: number;
}

function readMinuteConflict(error: unknown): ConflictInfo | null {
  if (!(error instanceof ApiError) || error.code !== 'MINUTE_ENTRY_CONFLICT') return null;
  const p = error.problem as Record<string, unknown>;
  const ext = (
    typeof p.extensions === 'object' && p.extensions !== null ? p.extensions : p
  ) as Record<string, unknown>;
  const currentContent = ext.currentContent;
  const currentRowVersion = ext.currentRowVersion;
  if (typeof currentContent === 'string' && typeof currentRowVersion === 'number') {
    return { currentContent, currentRowVersion };
  }
  return null;
}

function MinuteRow({ entry, readOnly }: { entry: MinuteEntry; readOnly: boolean }) {
  const edit = useEditMinute();
  const remove = useDeleteMinute();
  const [content, setContent] = useState<string | null>(null);
  const error = edit.error ?? remove.error;
  const conflict = readMinuteConflict(edit.error);

  return (
    <li className="border-border space-y-2 border-t py-3">
      <p className="text-muted-foreground text-xs">
        <span className="figures">#{entry.sequence}</span> · {entry.authorName} ·{' '}
        {formatShortDateTime(entry.createdAt)}
        {entry.lastEditedByName &&
          ` · sửa bởi ${entry.lastEditedByName} (${formatShortDateTime(entry.updatedAt)})`}
      </p>
      {content === null ? (
        <p className="text-sm whitespace-pre-line">{entry.content}</p>
      ) : (
        <Textarea
          aria-label="Nội dung dòng biên bản"
          maxLength={2000}
          rows={3}
          value={content}
          onChange={(e) => setContent(e.target.value)}
        />
      )}

      {conflict && content !== null && (
        <div
          role="alert"
          className="border-status-warning/60 bg-status-warning-bg space-y-2 rounded-md border p-3 text-sm"
        >
          <p className="text-status-warning flex items-center gap-1.5 font-medium">
            <AlertTriangle className="size-4 shrink-0" aria-hidden="true" />
            Dòng này vừa được người khác cập nhật trên máy chủ. Đối chiếu trước khi gửi lại:
          </p>
          <div className="bg-surface border-border rounded border p-2 text-xs whitespace-pre-line">
            <span className="text-muted-foreground mb-1 block font-medium">
              Nội dung hiện hành trên máy chủ (v{conflict.currentRowVersion}):
            </span>
            {conflict.currentContent}
          </div>
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              size="sm"
              variant="outline"
              onClick={() => {
                setContent(conflict.currentContent);
                edit.reset();
              }}
            >
              Nạp bản máy chủ
            </Button>
            <Button variant="destructive"
              type="button"
              size="sm"
              disabled={edit.isPending || !content.trim()}
              onClick={() =>
                edit.mutate(
                  { id: entry.id, content, rowVersion: conflict.currentRowVersion },
                  { onSuccess: () => setContent(null) },
                )
              }
            >
              Gửi đè bằng bản của tôi
            </Button>
          </div>
        </div>
      )}

      {!readOnly && entry.canEdit && (
        <div className="flex flex-wrap items-center gap-2">
          {content === null ? (
            <Button variant="outline" size="sm" onClick={() => setContent(entry.content)}>
              Sửa
            </Button>
          ) : (
            <>
              <Button
                size="sm"
                disabled={edit.isPending || !content.trim()}
                onClick={() =>
                  edit.mutate(
                    { id: entry.id, content, rowVersion: entry.rowVersion },
                    { onSuccess: () => setContent(null) },
                  )
                }
              >
                Lưu
              </Button>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                disabled={edit.isPending}
                onClick={() => {
                  setContent(null);
                  edit.reset();
                }}
              >
                Huỷ
              </Button>
            </>
          )}
          <InlineConfirm
            variant="destructive"
            label="Xoá"
            confirmLabel="Xoá dòng"
            consequence="Dòng sẽ biến mất khỏi biên bản (vẫn được giữ trong nhật ký kiểm toán)."
            pending={remove.isPending}
            onConfirm={() => remove.mutateAsync({ id: entry.id, rowVersion: entry.rowVersion })}
          />
        </div>
      )}
      {error && !conflict && <ProblemNotice flash error={error} messages={OBS_MESSAGES} />}
    </li>
  );
}

const minuteDraftKey = (sessionId: number) => `triassess.minutes.draft.${sessionId}`;

export function MinutesTab({ sessionId }: { sessionId: number }) {
  const query = useMinutes(sessionId);
  const add = useAddMinute(sessionId);
  const [text, setText] = useState(() => {
    try {
      return window.sessionStorage.getItem(minuteDraftKey(sessionId)) ?? '';
    } catch {
      return '';
    }
  });

  useEffect(() => {
    try {
      const k = minuteDraftKey(sessionId);
      if (text) window.sessionStorage.setItem(k, text);
      else window.sessionStorage.removeItem(k);
    } catch {
      // sessionStorage có thể bị chặn trong một số ngữ cảnh sandbox
    }
  }, [sessionId, text]);

  return (
    <Loaded query={query} rows={5} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <Hint label="Tự nạp lại & nháp cục bộ">
              Tự nạp lại mỗi 5 giây (chưa có kênh realtime). Bản nháp đang gõ được giữ cục bộ trên
              trình duyệt khi mất mạng. Vai trò của bạn: {data.myCouncilRole}.
            </Hint>
            <div className="flex items-center gap-2 text-xs">
              {query.dataUpdatedAt > 0 && (
                <span className="figures text-muted-foreground">
                  Cập nhật {formatClock(query.dataUpdatedAt)}
                </span>
              )}
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={query.isFetching}
                onClick={() => void query.refetch()}
              >
                <RefreshCw
                  className={`size-3.5 ${query.isFetching ? 'animate-spin' : ''}`}
                  aria-hidden="true"
                />
                Làm mới
              </Button>
            </div>
          </div>
          {data.isReadOnly && <Note dismissible>{OBS_MESSAGES.MINUTES_READ_ONLY}</Note>}
          {data.entries.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              {data.isReadOnly
                ? 'Phiên này không có dòng biên bản nào.'
                : 'Chưa có dòng biên bản nào — thêm dòng đầu tiên ở ô bên dưới.'}
            </p>
          ) : (
            <ul className="record-scroll" aria-label="Dòng biên bản" tabIndex={0}>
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
              <Textarea
                aria-label="Dòng biên bản mới"
                placeholder="Ghi nhận ý kiến, câu hỏi, hoặc kết luận trao đổi trong buổi..."
                required
                maxLength={2000}
                rows={3}
                value={text}
                onChange={(e) => setText(e.target.value)}
              />
              <div className="flex flex-wrap items-center justify-between gap-2">
                <Button variant="create" type="submit" disabled={add.isPending || !text.trim()}>
                  Thêm dòng
                </Button>
                <span className="figures text-muted-foreground text-xs">{text.length} / 2000</span>
              </div>
              {add.error && <ProblemNotice flash error={add.error} messages={OBS_MESSAGES} />}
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
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-2">
            <SourceBadge source="Industry" note="Analytics Engine" />
            <p className="text-muted-foreground text-sm">
              Chụp {formatShortDateTime(snap.collectedAt)} tại commit{' '}
              <span className="font-mono">{snap.commitSha.slice(0, 7)}</span>
              {snap.toolVersions &&
                ` · ${Object.entries(snap.toolVersions)
                  .map(([k, v]) => `${k} ${v}`)
                  .join(', ')}`}
            </p>
          </div>
          {snap.status === 'Failed' && (
            <Note>Công cụ lỗi khi chụp: {snap.errorMessage ?? 'không rõ lý do'}.</Note>
          )}
          {snap.status === 'Succeeded' && snap.values.length === 0 && (
            <Note>
              Snapshot không có số đo nào — repository có thể chưa được đồng bộ trước lúc niêm
              phong.
            </Note>
          )}
          <ul
            className="record-scroll divide-border divide-y text-sm"
            aria-label="Kết quả chụp trạng thái"
            tabIndex={0}
          >
            {snap.values.map((v, i) => (
              <li key={i} className="flex justify-between gap-4 py-2">
                <span>
                  {name(v.metricKey)}
                  {v.studentName && (
                    <span className="text-muted-foreground"> — {v.studentName}</span>
                  )}
                </span>
                <span className="figures font-medium">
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
