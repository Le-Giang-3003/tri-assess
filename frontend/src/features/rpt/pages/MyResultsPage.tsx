import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { useMe } from '@/features/auth/api/auth-api';
import { useRespondActionItem } from '@/features/tri/api/tri-api';
import { DecisionFiles } from '@/features/tri/components/DecisionFiles';
import {
  ACTION_STATUS_LABEL,
  OUTCOME_LABEL,
  PRIORITY_LABEL,
  TRI_MESSAGES,
} from '@/features/tri/labels';
import { formatDateTime, formatShortDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';

import { useMyResults } from '../api/rpt-api';
import { CLAIM_VERDICT_LABEL, RPT_MESSAGES } from '../labels';
import type { MyActionItem, MyResult } from '../types';

/** SCR-58: trả lời một mục cần xử lý. Chỉ nhóm trưởng thấy form (BR-05); server vẫn trả 403 cho người khác. */
function RespondForm({ item }: { item: MyActionItem }) {
  const respond = useRespondActionItem();
  const [text, setText] = useState('');
  return (
    <form
      className="space-y-2"
      onSubmit={(e) => {
        e.preventDefault();
        respond.mutate({ id: item.id, response: text });
      }}
    >
      <Field label="Phản hồi của nhóm">
        {(p) => <Textarea {...p} value={text} onChange={(e) => setText(e.target.value)} />}
      </Field>
      <Button type="submit" disabled={respond.isPending || !text.trim()}>
        Gửi phản hồi
      </Button>
      {respond.error && <ProblemNotice flash error={respond.error} messages={TRI_MESSAGES} />}
    </form>
  );
}

type ClaimResult = MyResult['claimResults'][number];

function ClaimLines({ list, label }: { list: ClaimResult[]; label: string }) {
  return (
    <ul className="divide-border divide-y" aria-label={label}>
      {list.map((c) => (
        <li
          key={`${c.claimCode}-${c.isPersonal}`}
          className="flex flex-wrap items-center gap-2 py-2"
        >
          <b className="figures w-14 whitespace-nowrap">{c.claimCode}</b>
          <span className="min-w-0 flex-1">{c.claimName}</span>
          {c.isPersonal && <StatusTag>Cá nhân</StatusTag>}
          {c.insufficientEvidence ? (
            <StatusTag tone="alert">Thiếu bằng chứng</StatusTag>
          ) : (
            c.verdict && (
              <StatusTag
                tone={
                  c.verdict === 'Met' ? 'success' : c.verdict === 'NotMet' ? 'alert' : 'warning'
                }
              >
                {CLAIM_VERDICT_LABEL[c.verdict]}
              </StatusTag>
            )
          )}
        </li>
      ))}
    </ul>
  );
}

/** Thứ chưa đạt hiện ngay; phần đã đạt và phần không chấm đạt/trượt thu lại một dòng. */
function ClaimResults({ list }: { list: ClaimResult[] }) {
  // Mốc Review không kết luận đạt hay chưa: verdict rỗng KHÔNG phải là "chưa đạt".
  const failed = list.filter((c) => c.insufficientEvidence || (c.verdict && c.verdict !== 'Met'));
  const met = list.filter((c) => !c.insufficientEvidence && c.verdict === 'Met');
  const unjudged = list.filter((c) => !c.insufficientEvidence && !c.verdict);
  return (
    <div className="space-y-3">
      {failed.length > 0 && (
        <div className="border-status-warning/60 rounded-lg border px-3 py-1">
          <ClaimLines list={failed} label="Nhận định chưa đạt" />
        </div>
      )}
      {(
        [
          [met, `${met.length} nhận định đã đạt`],
          [unjudged, `${unjudged.length} nhận định không có kết luận đạt / chưa đạt`],
        ] as const
      ).map(
        ([group, label]) =>
          group.length > 0 && (
            <details key={label} className="border-border rounded-lg border px-3 py-2">
              <summary className="cursor-pointer font-medium">{label}</summary>
              <ClaimLines list={group} label={label} />
            </details>
          ),
      )}
    </div>
  );
}

function Result({ r, isLeader }: { r: MyResult; isLeader: boolean }) {
  // Hiện effectiveOutcome: đó là thứ có hiệu lực sau khi theo dõi hạn sửa.
  const mine = r.myOutcome?.effectiveOutcome ?? r.myOutcome?.outcome ?? null;
  return (
    <Section
      id={`round-${r.roundId}`}
      title={r.roundName}
      aside={`Công bố ${formatDateTime(r.publishedAt)} · khung ${r.frameworkCode} v${r.frameworkVersion}`}
    >
      <div className="space-y-5 text-sm">
        <div className="flex flex-wrap gap-x-8 gap-y-2">
          <div>
            Nhóm {r.projectCode}:{' '}
            <StatusTag tone={statusTone(r.teamOutcome)}>
              {r.teamOutcome ? OUTCOME_LABEL[r.teamOutcome] : 'Không có kết luận'}
            </StatusTag>
          </div>
          {r.myOutcome && (
            <div>
              Của bạn:{' '}
              <StatusTag tone={statusTone(mine)}>
                {mine ? OUTCOME_LABEL[mine] : 'Chưa có'}
              </StatusTag>
            </div>
          )}
          {r.myTotalScore !== null && (
            <div>
              Điểm tổng của bạn: <b className="figures">{r.myTotalScore}</b>
            </div>
          )}
        </div>
        {r.teamOutcomeNote && <p>{r.teamOutcomeNote}</p>}
        {r.myOutcome?.outcomeNote && <p>{r.myOutcome.outcomeNote}</p>}
        {r.revisionDueAt && <Note>Hạn chỉnh sửa: {formatDateTime(r.revisionDueAt)}</Note>}
        {r.followUpResult === 'Failed' && (
          <Note>Chỉnh sửa không hoàn tất đúng hạn — kết luận đã bị hạ.</Note>
        )}

        {r.claimResults.length > 0 && <ClaimResults list={r.claimResults} />}

        {r.scoreComponents.length > 0 && (
          <ul
            className="record-scroll divide-border divide-y"
            aria-label="Thành phần điểm"
            tabIndex={0}
          >
            {r.scoreComponents.map((s) => (
              <li key={s.code} className="flex flex-wrap items-center gap-2 py-2">
                <span>{s.name}</span>
                <span className="figures">
                  {s.averageScore}/{s.maxScore}
                </span>
                {s.belowFloor && <StatusTag tone="alert">Dưới ngưỡng</StatusTag>}
              </li>
            ))}
          </ul>
        )}

        {r.actionItems.length > 0 && (
          <div className="space-y-3">
            <h3 className="font-medium">Mục cần xử lý</h3>
            {r.actionItems.map((a) => (
              <div key={a.id} className="border-border space-y-2 rounded-md border p-3">
                <div className="flex flex-wrap items-center gap-2">
                  <b>{a.code}</b>
                  <StatusTag tone={a.priority === 'Mandatory' ? 'strong' : 'neutral'}>
                    {PRIORITY_LABEL[a.priority]}
                  </StatusTag>
                  <StatusTag tone={statusTone(a.status)}>{ACTION_STATUS_LABEL[a.status]}</StatusTag>
                  {a.dueAt && (
                    <span className="text-muted-foreground">
                      hạn {formatShortDateTime(a.dueAt)}
                    </span>
                  )}
                </div>
                <div>{a.title}</div>
                {a.verificationNote && (
                  <p className="text-muted-foreground">Nhận xét: {a.verificationNote}</p>
                )}
                {/* BR-05: chỉ nhóm trưởng trả lời; thành viên chỉ xem. */}
                {isLeader && (a.status === 'Open' || a.status === 'Rejected') && (
                  <RespondForm item={a} />
                )}
              </div>
            ))}
          </div>
        )}

        <DecisionFiles decisionId={r.decisionId} hasScores={r.outcomeMode === 'ScoreMatrix'} />
      </div>
    </Section>
  );
}

/** SCR-57/58 — kết quả đã công bố của chính sinh viên và việc cần xử lý (FR-RPT-03, FR-TRI-11). */
export function MyResultsPage() {
  const query = useMyResults();
  const teams = useMe().data?.assignments.teams ?? [];
  return (
    <Page title="Kết quả của tôi">
      <Loaded query={query} messages={RPT_MESSAGES}>
        {(rows) =>
          rows.length === 0 ? (
            <Note>
              Chưa có kết quả nào được công bố. Kết quả hiện ra khi hội đồng công bố quyết định.
            </Note>
          ) : (
            <div className="space-y-10">
              {rows.map((r) => (
                <Result
                  key={r.roundId}
                  r={r}
                  isLeader={teams.some((t) => t.teamId === r.teamId && t.isLeader)}
                />
              ))}
            </div>
          )
        }
      </Loaded>
    </Page>
  );
}
