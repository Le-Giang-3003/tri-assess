import { AlertTriangle, Lock } from 'lucide-react';
import { useParams } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { MILESTONE_TYPE_LABEL } from '@/features/acd/labels';
import { SEVERITY_LABEL } from '@/features/ai/labels';
import type { AiFindingSeverity } from '@/features/ai/types';
import { useSubmission } from '@/features/evd/api/evd-api';
import { PRIORITY_LABEL } from '@/features/reg/labels';
import type { TraceabilityMatrix } from '@/features/reg/types';
import { formatCount, formatDateTime, formatShortDateTime } from '@/lib/format';
import type { MilestoneType } from '@/types/auth';

import { useDossier, useExternalJudgments } from '../api/obs-api';
import { EligibilityTable } from '../components/EligibilityTable';
import { SourceBadge } from '../components/SourceBadge';
import { LEVEL_LABEL, OBS_MESSAGES, OBSERVATION_STATUS_LABEL } from '../labels';
import type { ContributionRow, DossierIndustry, DossierObservation } from '../types';

function formatObsValue(o: DossierObservation): string {
  if (o.status === 'Unavailable') return OBSERVATION_STATUS_LABEL.Unavailable;
  if (o.level) return LEVEL_LABEL[o.level];
  if (o.value !== null) return String(o.value);
  return OBSERVATION_STATUS_LABEL[o.status];
}

function TraceabilitySummaryBlock({ matrix }: { matrix: TraceabilityMatrix }) {
  const s = matrix.summary;
  return (
    <div className="space-y-4">
      <dl className="figures grid grid-cols-2 gap-x-6 gap-y-3 text-sm sm:grid-cols-4">
        {[
          [
            'Tính năng chưa có UC hoàn thành',
            `${s.featuresWithoutCompletedUseCase} / ${s.inScopeFeatureCount}`,
          ],
          ['Use case hoàn thành', `${s.completedUseCaseCount} / ${s.useCaseCount}`],
          ['Khai xong chưa chứng minh', formatCount(s.claimedButNotVerifiedCount)],
          ['Workflow đã chốt', `${s.frozenWorkflowCount} / ${s.workflowCount}`],
        ].map(([label, value]) => (
          <div key={label} className="border-border border-t pt-2">
            <dt className="text-muted-foreground text-xs">{label}</dt>
            <dd className="text-base font-semibold">{value}</dd>
          </div>
        ))}
      </dl>

      {matrix.features.length > 0 && (
        <ul
          className="record-scroll divide-border divide-y text-sm"
          aria-label="Tính năng trong hồ sơ"
          tabIndex={0}
        >
          {matrix.features.map((f) => (
            <li
              key={f.featureId}
              className="flex flex-wrap items-baseline justify-between gap-2 py-2"
            >
              <div className="min-w-0">
                <span className="figures font-medium">{f.code}</span> {f.title}
                <span className="text-muted-foreground text-xs">
                  {' '}
                  · {f.actorName} · {PRIORITY_LABEL[f.priority]} · {f.useCases.length} use case
                </span>
              </div>
              {f.isOutOfScope ? (
                <StatusTag>Ngoài phạm vi</StatusTag>
              ) : f.hasCompletedUseCase ? (
                <StatusTag tone="success">Đã chứng minh</StatusTag>
              ) : (
                <StatusTag tone="alert">Chưa chứng minh</StatusTag>
              )}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function CommitTimelineBars({ weeks }: { weeks: { isoWeek: number; commitCount: number }[] }) {
  const max = Math.max(1, ...weeks.map((w) => w.commitCount));
  const total = weeks.reduce((acc, w) => acc + w.commitCount, 0);
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-baseline justify-between gap-2 text-sm">
        <span className="font-medium">Nhịp độ commit theo tuần ISO (tính tới khi niêm phong)</span>
        <span className="figures text-muted-foreground text-xs">
          Tổng {formatCount(total)} commit qua {weeks.length} tuần
        </span>
      </div>
      <ul
        className="border-border flex h-20 items-end gap-1 border-b pb-1"
        aria-label="Commit theo tuần ISO"
      >
        {weeks.map((w) => (
          <li key={w.isoWeek} className="flex h-full flex-1 flex-col items-center gap-1">
            {/* Khung riêng cho cột: chiều cao % tính trên phần còn lại sau nhãn tuần, nên cột không bị ép lùn. */}
            <span className="flex w-full flex-1 items-end">
              <span
                className="bg-primary block w-full rounded-t-xs"
                style={{ height: `${Math.max(4, (w.commitCount / max) * 100)}%` }}
                title={`Tuần ${w.isoWeek}: ${w.commitCount} commit`}
              />
            </span>
            <span className="figures text-muted-foreground text-xs">W{w.isoWeek}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

function CommitSharesTable({
  shares,
  contributions,
}: {
  shares: NonNullable<DossierIndustry['commitShares']>;
  contributions: ContributionRow[];
}) {
  const nameOf = (studentId: number) =>
    contributions.find((c) => c.studentId === studentId)?.studentName ?? `Sinh viên #${studentId}`;

  return (
    <div className="space-y-2">
      <h3 className="text-sm font-medium">Đối chiếu tỉ lệ khai báo và tỉ lệ commit</h3>
      <div
        className="usr-table-scroll record-scroll"
        role="region"
        aria-label="Bảng đối chiếu tỉ lệ commit"
        tabIndex={0}
      >
        <table className="ledger min-w-[32rem]">
          <caption className="sr-only">
            So sánh tỉ lệ đóng góp nhóm khai báo với tỉ lệ commit thực tế
          </caption>
          <thead>
            <tr>
              <th scope="col">Sinh viên</th>
              <th scope="col" className="num">
                Khai báo
              </th>
              <th scope="col" className="num">
                Commit thực tế
              </th>
              <th scope="col" className="num">
                Chênh lệch
              </th>
            </tr>
          </thead>
          <tbody>
            {shares.map((s) => (
              <tr key={s.studentId}>
                <td className="font-medium">{nameOf(s.studentId)}</td>
                <td className="num">{s.declaredSharePercent.toFixed(1)}%</td>
                <td className="num">
                  {s.commitSharePercent !== null
                    ? `${s.commitSharePercent.toFixed(1)}%`
                    : 'Chưa có dữ liệu'}
                </td>
                <td className="num">
                  {s.deltaPercent !== null
                    ? `${s.deltaPercent > 0 ? '+' : ''}${s.deltaPercent.toFixed(1)}%`
                    : '—'}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

/**
 * SCR-41 — hồ sơ minh chứng đọc trước buổi (FR-OBS-08), chỉ bản đã niêm phong. Phần Industry chưa khoá
 * thì server trả `null`: hiện lời chờ, không có gì để che (BR-31).
 */
export function DossierPage() {
  const sessionId = Number(useParams().sessionId);
  const session = useExternalJudgments(sessionId);
  const submission = useSubmission(session.data?.roundId, session.data?.teamId);
  const dossier = useDossier(submission.data?.id);
  const upstreamError = session.error ?? submission.error;

  return (
    <Page
      className="obs-workspace"
      title="Hồ sơ minh chứng"
      back={{ to: ROUTES.cncSession(sessionId), label: 'Phiên hội đồng' }}
      description="Sinh ra một lần sau niêm phong để mọi thành viên hội đồng đọc cùng một bản."
    >
      {upstreamError ? (
        <ProblemNotice
          error={upstreamError}
          messages={OBS_MESSAGES}
          action={
            <RetryButton
              what={session.error ? 'phiên hội đồng' : 'bộ minh chứng'}
              onRetry={() => void (session.error ? session.refetch() : submission.refetch())}
            />
          }
        />
      ) : (
        <Loaded
          query={dossier}
          rows={8}
          messages={OBS_MESSAGES}
          waiting={['DOSSIER_NOT_AVAILABLE']}
        >
          {(d) => (
            <div className="space-y-10">
              <div className="border-border flex flex-wrap items-center justify-between gap-3 border-b pb-4">
                <div className="space-y-1 text-sm">
                  <p className="font-medium">
                    Nhóm <span className="figures">{d.projectCode}</span> ·{' '}
                    {MILESTONE_TYPE_LABEL[d.milestoneType as MilestoneType]}
                  </p>
                  <p className="text-muted-foreground text-xs">
                    Niêm phong {formatDateTime(d.sealedAt)}
                    {d.commitSha && (
                      <>
                        {' '}
                        · commit <span className="font-mono">{d.commitSha.slice(0, 7)}</span>
                      </>
                    )}
                    {' · '}sinh lúc {formatShortDateTime(d.generatedAt)}
                  </p>
                </div>
                {d.isIncomplete && (
                  <StatusTag tone="alert">
                    <AlertTriangle className="size-3" aria-hidden="true" />
                    Thiếu tài liệu bắt buộc khi niêm phong
                  </StatusTag>
                )}
              </div>

              <Section id="use-cases" title="Tóm tắt Use case">
                <dl className="figures grid grid-cols-2 gap-x-6 gap-y-3 text-sm sm:grid-cols-4">
                  <div className="border-border border-t pt-2">
                    <dt className="text-muted-foreground text-xs">Đã đăng ký (Report 3)</dt>
                    <dd className="text-lg font-semibold">
                      {formatCount(d.useCases.registeredCount)}
                    </dd>
                  </div>
                  <div className="border-border border-t pt-2">
                    <dt className="text-muted-foreground text-xs">Hoàn thành (demo đạt)</dt>
                    <dd className="text-lg font-semibold">
                      {formatCount(d.useCases.completedCount)}
                      <span className="text-muted-foreground block text-xs font-normal">
                        {d.useCases.completionRate !== null
                          ? `${d.useCases.completionRate}%`
                          : 'Chưa có dữ liệu tính tỷ lệ'}
                      </span>
                    </dd>
                  </div>
                  <div className="border-border border-t pt-2">
                    <dt className="text-muted-foreground text-xs">Độ phức tạp TB trở lên</dt>
                    <dd className="text-lg font-semibold">
                      {formatCount(d.useCases.mediumCompletedCount)}
                    </dd>
                  </div>
                  <div className="border-border border-t pt-2">
                    <dt className="text-muted-foreground text-xs">Khai xong chưa kiểm chứng</dt>
                    <dd className="text-lg font-semibold">
                      {formatCount(d.useCases.claimedButNotVerifiedCount)}
                    </dd>
                  </div>
                </dl>
              </Section>

              {d.traceability && (
                <Section id="traceability" title="Ma trận truy vết">
                  <TraceabilitySummaryBlock matrix={d.traceability} />
                </Section>
              )}

              <Section id="contributions" title="Bảng đóng góp">
                {d.contributions.length === 0 ? (
                  <p className="text-muted-foreground text-sm">Nhóm chưa khai bảng đóng góp.</p>
                ) : (
                  <div
                    className="usr-table-scroll record-scroll"
                    role="region"
                    aria-label="Bảng đóng góp trong hồ sơ"
                    tabIndex={0}
                  >
                    <table className="ledger min-w-[34rem]">
                      <caption className="sr-only">
                        Bảng đóng góp của nhóm trong hồ sơ minh chứng
                      </caption>
                      <thead>
                        <tr>
                          <th scope="col">Sinh viên</th>
                          <th scope="col">Vai trò</th>
                          <th scope="col">Đường dẫn phụ trách</th>
                          <th scope="col" className="num">
                            Giờ công
                          </th>
                          <th scope="col" className="num">
                            Tỉ lệ
                          </th>
                        </tr>
                      </thead>
                      <tbody>
                        {d.contributions.map((r) => (
                          <tr key={r.studentId}>
                            <td>
                              <div className="font-medium">{r.studentName}</div>
                              {r.note && (
                                <div className="text-muted-foreground text-xs">{r.note}</div>
                              )}
                            </td>
                            <td>{r.roleTitle}</td>
                            <td className="font-mono text-xs whitespace-pre-line">
                              {r.ownedPaths.join('\n') || '—'}
                            </td>
                            <td className="num">{r.manHours}</td>
                            <td className="num font-medium">{r.sharePercent}%</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </Section>

              <Section id="observations" title="Nhận định đã ghi (Internal & External)">
                {d.observations.length === 0 ? (
                  <p className="text-muted-foreground text-sm">Chưa có nhận định nào được ghi.</p>
                ) : (
                  <ul
                    className="record-scroll divide-border divide-y text-sm"
                    aria-label="Nhận định trong hồ sơ"
                    tabIndex={0}
                  >
                    {d.observations.map((o, i) => (
                      <li
                        key={i}
                        className="flex flex-wrap items-start justify-between gap-2 py-2.5"
                      >
                        <div className="min-w-0 space-y-1">
                          <div className="flex flex-wrap items-center gap-2">
                            <SourceBadge source={o.source} />
                            <span className="figures font-medium">{o.claimCode}</span>
                            <span>{o.title}</span>
                          </div>
                          {o.note && <p className="text-muted-foreground text-xs">{o.note}</p>}
                        </div>
                        <StatusTag tone={o.status === 'Unavailable' ? 'neutral' : 'strong'}>
                          {formatObsValue(o)}
                        </StatusTag>
                      </li>
                    ))}
                  </ul>
                )}
              </Section>

              <Section id="eligibility" title="Điều kiện cá nhân">
                <EligibilityTable list={d.individualEligibility} />
              </Section>

              <Section
                id="industry"
                title="Bằng chứng Industry"
                aside={<SourceBadge source="Industry" note="Công cụ + AI" />}
              >
                {d.industry === null ? (
                  <Note icon={Lock}>
                    Được mở sau khi hội đồng khoá đánh giá (BR-31). Trước lúc khoá, số liệu công cụ
                    và AI được che để bảo đảm phán định độc lập.
                  </Note>
                ) : (
                  <div className="reveal block space-y-6">
                    {/* Ghi chú, không phải lỗi: chỉ nói phần nào trống, phần còn lại vẫn hiện. */}
                    {d.industry.unavailableReason && <Note>{d.industry.unavailableReason}</Note>}

                    {d.industry.commitTimeline && d.industry.commitTimeline.length > 0 && (
                      <CommitTimelineBars weeks={d.industry.commitTimeline} />
                    )}

                    {d.industry.commitShares && d.industry.commitShares.length > 0 && (
                      <CommitSharesTable
                        shares={d.industry.commitShares}
                        contributions={d.contributions}
                      />
                    )}

                    {d.industry.observations.length > 0 && (
                      <div className="space-y-2">
                        <h3 className="text-sm font-medium">Nhận định dẫn xuất từ công cụ</h3>
                        <ul
                          className="record-scroll divide-border divide-y text-sm"
                          aria-label="Nhận định từ công cụ"
                          tabIndex={0}
                        >
                          {d.industry.observations.map((o, i) => (
                            <li
                              key={i}
                              className="flex flex-wrap items-baseline justify-between gap-2 py-2"
                            >
                              <span>
                                <span className="figures font-medium">{o.claimCode}</span> ·{' '}
                                {o.title}
                              </span>
                              <StatusTag tone={o.status === 'Unavailable' ? 'neutral' : 'strong'}>
                                {formatObsValue(o)}
                              </StatusTag>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}

                    <AiFindings findings={d.industry.aiFindings} />
                  </div>
                )}
              </Section>
            </div>
          )}
        </Loaded>
      )}
    </Page>
  );
}

/**
 * FR-AI-03 qua FR-OBS-08: `[]` = AI đã chạy và không nêu gì; `null` = chưa có lần chạy thành công
 * (lý do ở `unavailableReason`). Gộp hai thứ là nói với hội đồng điều AI chưa từng kiểm (BR-34).
 */
function AiFindings({ findings }: { findings: DossierIndustry['aiFindings'] }) {
  if (findings === null) return null;
  return (
    <div className="space-y-2">
      <p className="text-sm font-medium">
        Phát hiện của AI{' '}
        <span className="text-muted-foreground text-xs font-normal">
          · do AI sinh, lần chạy thành công gần nhất
        </span>
      </p>
      {findings.length === 0 ? (
        <p className="text-muted-foreground text-sm">AI đã chạy và không nêu vấn đề nào.</p>
      ) : (
        <ul
          className="record-scroll divide-border divide-y text-sm"
          aria-label="Vấn đề AI phát hiện"
          tabIndex={0}
        >
          {findings.map((f, i) => (
            <li key={i} className="flex gap-3 py-2">
              <StatusTag tone={f.severity === 'High' ? 'alert' : 'neutral'}>
                {SEVERITY_LABEL[f.severity as AiFindingSeverity] ?? f.severity}
              </StatusTag>
              <span className="min-w-0">
                <span className="figures text-muted-foreground">{f.checkKey}</span> · {f.summary}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
