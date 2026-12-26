import { Info, Lock, X } from 'lucide-react';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { formatDateTime } from '@/lib/format';

import {
  useAiClaimResults,
  useAiFindings,
  useAiRuns,
  useReviewAiFinding,
  useTriggerAiRun,
} from '../api/ai-api';
import {
  AI_MESSAGES,
  FINDING_STATUS_LABEL,
  FINDING_TYPE_LABEL,
  LEVEL_LABEL,
  RUN_STATUS_LABEL,
  SEVERITY_LABEL,
} from '../labels';
import type { AiClaimResult, AiFinding, AiRun } from '../types';
import { AiProcessCard } from './AiProcessCard';

// NFR-15: nhãn bắt buộc ở mọi nội dung do AI tạo.
const AiTag = () => <StatusTag tone="info">Do AI tạo</StatusTag>;

function claimValue(c: AiClaimResult) {
  if (c.level) return LEVEL_LABEL[c.level];
  if (c.yesNo !== null) return c.yesNo ? 'Có' : 'Không';
  return c.number !== null ? String(c.number) : '—';
}

function FindingRow({ f }: { f: AiFinding }) {
  const review = useReviewAiFinding();
  const [note, setNote] = useState('');
  return (
    <li className="space-y-2 py-3 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <AiTag />
        <StatusTag tone={f.severity === 'High' ? 'alert' : 'neutral'}>
          {SEVERITY_LABEL[f.severity]}
        </StatusTag>
        <StatusTag>{FINDING_TYPE_LABEL[f.findingType]}</StatusTag>
        {f.claimCode && <b>{f.claimCode}</b>}
        <StatusTag tone={f.status === 'Open' ? 'neutral' : 'strong'}>
          {FINDING_STATUS_LABEL[f.status]}
        </StatusTag>
      </div>
      <div className="font-medium">{f.title}</div>
      <p>{f.detail}</p>
      <p className="text-muted-foreground">Bằng chứng: {f.evidenceLocations.join(' · ')}</p>
      {f.reviewNote && <p className="text-muted-foreground">Ghi chú: {f.reviewNote}</p>}
      {f.status === 'Open' && (
        <div className="space-y-2">
          <Field label="Ghi chú (không bắt buộc)">
            {(p) => (
              <Textarea
                {...p}
                value={note}
                maxLength={2000}
                onChange={(e) => setNote(e.target.value)}
              />
            )}
          </Field>
          <div className="flex gap-2">
            <Button
              disabled={review.isPending}
              onClick={() => review.mutate({ id: f.id, action: 'confirm', note })}
            >
              Xác nhận
            </Button>
            <Button
              variant="outline"
              disabled={review.isPending}
              onClick={() => review.mutate({ id: f.id, action: 'dismiss', note })}
            >
              Bỏ qua
            </Button>
          </div>
          {review.error && <ProblemNotice flash error={review.error} messages={AI_MESSAGES} />}
        </div>
      )}
    </li>
  );
}

/** Kết quả một lần chạy đã xong. `visible`: GVHD luôn; hội đồng chỉ sau khi khoá đánh giá (BR-31). */
function RunResults({ run, visible }: { run: AiRun; visible: boolean }) {
  const claims = useAiClaimResults(run.id, visible);
  const findings = useAiFindings(run.id, visible);
  if (!visible) return <Note icon={Lock}>Kết quả AI mở sau khi khoá đánh giá.</Note>;
  return (
    <div className="space-y-6">
      <Loaded query={claims} messages={AI_MESSAGES}>
        {(rows) => (
          <ul
            className="record-scroll divide-border divide-y text-sm"
            aria-label="Kết quả AI theo nhận định"
            tabIndex={0}
          >
            {rows.map((c) => (
              <li key={c.id} className="space-y-1 py-2">
                <div className="flex flex-wrap items-center gap-2">
                  <AiTag />
                  <b>{c.claimCode}</b>
                  <span>{c.claimTitle}</span>
                  <StatusTag tone="strong">{claimValue(c)}</StatusTag>
                  {c.confidence !== null && (
                    <span className="text-muted-foreground">
                      độ tin cậy {Math.round(c.confidence * 100)}%
                    </span>
                  )}
                </div>
                {c.rationale && <p>{c.rationale}</p>}
                <p className="text-muted-foreground">
                  Bằng chứng: {c.evidenceLocations.join(' · ')}
                </p>
              </li>
            ))}
          </ul>
        )}
      </Loaded>
      <Loaded query={findings} messages={AI_MESSAGES}>
        {(rows) => (
          <>
            <h3 className="font-medium">Nhận xét ({rows.length})</h3>
            {rows.length === 0 ? (
              <p className="border-border text-muted-foreground rounded-lg border border-dashed px-4 py-3 text-sm">
                Lần chạy này không có nhận xét nào.
              </p>
            ) : (
              <ul
                className="record-scroll divide-border divide-y"
                aria-label="Nhận xét của AI"
                tabIndex={0}
              >
                {rows.map((f) => (
                  <FindingRow key={f.id} f={f} />
                ))}
              </ul>
            )}
          </>
        )}
      </Loaded>
    </div>
  );
}

/**
 * SCR-37 — AI tư vấn cho một bộ minh chứng (FR-AI-01…04). AI chỉ tư vấn: không có nút nào biến kết quả
 * thành kết luận; người xét từng nhận xét. `resultsVisible` do chỗ gắn quyết định (GVHD: true; hội đồng: đã khoá).
 */
export function AiPanel({
  submissionId,
  resultsVisible,
}: {
  submissionId: number;
  resultsVisible: boolean;
}) {
  const runs = useAiRuns(submissionId);
  const trigger = useTriggerAiRun(submissionId);
  const [noticeClosed, setNoticeClosed] = useState(false);
  const latest = runs.data?.[0];
  const busy = latest?.status === 'Queued' || latest?.status === 'Running';

  return (
    <div className="space-y-5">
      {!noticeClosed && (
        <div
          role="note"
          className="border-status-info/60 bg-status-info-bg text-status-info flex items-start gap-2.5 rounded-lg border px-3.5 py-2.5 text-sm"
        >
          <Info className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <div className="min-w-0">
            AI chỉ tư vấn. Kết quả do AI tạo, không thay quyết định của GVHD hay hội đồng.
          </div>
          <button
            type="button"
            onClick={() => setNoticeClosed(true)}
            aria-label="Đóng thông báo"
            className="-my-0.5 -mr-1 ml-auto shrink-0 self-start rounded p-1 opacity-60 transition-opacity hover:opacity-100"
          >
            <X className="size-4" aria-hidden="true" />
          </button>
        </div>
      )}
      <div className="flex flex-wrap gap-2">
        <Button disabled={trigger.isPending || busy} onClick={() => trigger.mutate({})}>
          Chạy AI
        </Button>
        {latest?.status === 'Succeeded' && (
          <Button
            variant="outline"
            disabled={trigger.isPending || busy}
            onClick={() => trigger.mutate({ forceRerun: true })}
          >
            Chạy lại
          </Button>
        )}
      </div>
      {trigger.error && <ProblemNotice flash error={trigger.error} messages={AI_MESSAGES} />}
      <Loaded query={runs} messages={AI_MESSAGES}>
        {(list) =>
          !latest ? (
            <p className="border-border text-muted-foreground rounded-lg border border-dashed px-4 py-3 text-sm">
              Chưa có lần chạy AI nào{list.length === 0 ? '.' : ''}
            </p>
          ) : (
            <div className="space-y-4">
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <StatusTag tone={latest.status === 'Failed' ? 'alert' : latest.status === 'Succeeded' ? 'success' : 'info'}>
                  {RUN_STATUS_LABEL[latest.status]}
                </StatusTag>
                <span className="text-muted-foreground">
                  {latest.model} · {latest.promptVersion} · {formatDateTime(latest.startedAt)}
                  {latest.reused && ' · dùng lại kết quả cũ'}
                </span>
              </div>
              {latest.status === 'Failed' && (
                <Note>Thiếu bằng chứng: {(latest.error ?? 'AI không đưa ra được kết quả').replace(/\.+$/, '')}.</Note>
              )}
              {(latest.status === 'Succeeded' || latest.status === 'Failed') && (
                <AiProcessCard runId={latest.id} visible={resultsVisible} />
              )}
              {latest.status === 'Succeeded' && (
                <RunResults run={latest} visible={resultsVisible} />
              )}
            </div>
          )
        }
      </Loaded>
    </div>
  );
}
