import { Download, Info } from 'lucide-react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { formatCount, formatDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';

import { useExportTraceability, useTraceability } from '../api/reg-api';
import { DEMO_RESULT_LABEL, PRIORITY_LABEL, TEAM_STATUS_LABEL } from '../labels';
import type { TraceabilityUseCase } from '../types';

function UseCaseVerdict({ uc }: { uc: TraceabilityUseCase }) {
  if (uc.isContradictedByDemo) return <StatusTag tone="alert">Demo mâu thuẫn</StatusTag>;
  if (uc.isCompleted) return <StatusTag tone="success">Hoàn thành</StatusTag>;
  if (uc.isClaimedButNotVerified)
    return <StatusTag tone="warning">Khai xong, chưa chứng minh</StatusTag>;
  return <Missing>Chưa hoàn thành</Missing>;
}

function UseCaseLines({ list }: { list: TraceabilityUseCase[] }) {
  return (
    <ul className="divide-border divide-y">
      {list.map((uc) => (
        <li
          key={uc.useCaseId}
          className="grid gap-x-4 gap-y-1 py-2 text-sm sm:grid-cols-[minmax(0,1fr)_auto]"
        >
          <div className="min-w-0">
            <span className="figures font-medium">{uc.code}</span> {uc.name}
            <span className="text-muted-foreground block text-xs">
              Nhóm khai:{' '}
              <StatusTag tone={statusTone(uc.teamStatus)}>
                {TEAM_STATUS_LABEL[uc.teamStatus]}
              </StatusTag>
              {uc.supervisorConfirmedAt ? ' · GVHD đã xác nhận' : ''} · Demo:{' '}
              <StatusTag tone={statusTone(uc.demoResult)}>
                {DEMO_RESULT_LABEL[uc.demoResult]}
              </StatusTag>
            </span>
            <span className="text-muted-foreground block text-xs">
              Workflow:{' '}
              {uc.workflows.length
                ? uc.workflows.map((w) => `${w.code}${w.frozenAt ? '' : ' (chưa chốt)'}`).join(', ')
                : 'chưa có'}
            </span>
          </div>
          <div>
            <UseCaseVerdict uc={uc} />
          </div>
        </li>
      ))}
    </ul>
  );
}

/**
 * SCR-55 · Ma trận truy vết — FR-REG-10. Tính năng của baseline → use case → workflow. Con số đặt
 * lên đầu là số tính năng trong phạm vi **chưa có use case hoàn thành nào**: đó là phạm vi đã hứa
 * mà chưa chứng minh được.
 */
export function TraceabilityScreen({ teamId }: { teamId: number }) {
  const matrix = useTraceability(teamId);
  const exportFile = useExportTraceability(teamId);

  return (
    <Loaded query={matrix} rows={8}>
      {(m) => {
        const s = m.summary;
        return (
          <div className="space-y-6">
            <div className="flex flex-wrap items-end justify-between gap-6">
              <p className="max-w-[60ch] text-sm">
                <span className="figures text-xl font-semibold">
                  {formatCount(s.featuresWithoutCompletedUseCase)}
                </span>
                <span className="text-muted-foreground figures">
                  {' '}
                  / {formatCount(s.inScopeFeatureCount)}
                </span>{' '}
                tính năng trong phạm vi chưa có use case hoàn thành nào.
              </p>
              <div className="space-y-2">
                <Button
                  type="button"
                  variant="outline"
                  disabled={exportFile.isPending}
                  onClick={() => exportFile.mutate()}
                  className="h-9 px-3 pointer-coarse:h-11"
                >
                  <Download aria-hidden="true" />
                  Xuất Excel
                </Button>
                {exportFile.error && <ProblemNotice flash error={exportFile.error} />}
              </div>
            </div>
            <dl className="figures grid grid-cols-2 gap-x-8 gap-y-3 text-sm sm:grid-cols-4">
              {[
                ['Tính năng chưa có use case', s.featuresWithoutUseCase],
                ['Use case hoàn thành', `${s.completedUseCaseCount} / ${s.useCaseCount}`],
                ['Khai xong, chưa chứng minh', s.claimedButNotVerifiedCount],
                ['Workflow đã chốt', `${s.frozenWorkflowCount} / ${s.workflowCount}`],
              ].map(([label, value]) => (
                <div key={label} className="border-border border-t pt-2">
                  <dt className="text-muted-foreground text-xs">{label}</dt>
                  <dd className="text-sm font-medium">{value}</dd>
                </div>
              ))}
            </dl>
            {m.baselineVersionLabel === null && (
              <Note dismissible icon={Info}>
                Nhóm chưa có baseline — ma trận đang dựng trên{' '}
                {m.sourceVersionLabel ? `phiếu v${m.sourceVersionLabel}` : 'chưa có phiếu nào'},
                phạm vi còn có thể đổi.
              </Note>
            )}

            {/* Hai danh sách đặt cạnh nhau để nối tính năng với use case còn mồ côi. */}
            <div
              className={cn(
                'grid grid-cols-1 items-start gap-6',
                m.unlinkedUseCases.length > 0 && 'xl:grid-cols-2',
              )}
            >
              <Section
                id="features"
                title="Tính năng → use case → workflow"
                aside={
                  <>
                    {m.baselineVersionLabel
                      ? `baseline v${m.baselineVersionLabel}`
                      : 'chưa baseline'}{' '}
                    · tính lúc {formatDateTime(m.generatedAt)}
                  </>
                }
              >
                {m.features.length === 0 ? (
                  <p className="text-muted-foreground text-sm">Phiếu chưa có tính năng nào.</p>
                ) : (
                  <ol
                    className="record-scroll space-y-6"
                    aria-label="Tính năng truy vết"
                    tabIndex={0}
                  >
                    {m.features.map((f) => (
                      <li
                        key={f.featureId}
                        className={cn(
                          'border-border border-t pt-3',
                          f.isOutOfScope && 'text-muted-foreground',
                        )}
                      >
                        <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
                          <p className="text-sm font-medium">
                            <span className="figures">{f.code}</span> {f.title}
                            <span className="text-muted-foreground text-xs font-normal">
                              {' '}
                              · {f.actorName} · {PRIORITY_LABEL[f.priority]}
                            </span>
                          </p>
                          {f.isOutOfScope ? (
                            <StatusTag>Ngoài phạm vi</StatusTag>
                          ) : f.hasCompletedUseCase ? (
                            <StatusTag tone="success">Đã chứng minh</StatusTag>
                          ) : (
                            <StatusTag tone="alert">Chưa chứng minh</StatusTag>
                          )}
                        </div>
                        {f.useCases.length > 0 && (
                          <div className="border-border ml-1 border-l pl-3 sm:ml-0 sm:border-l-0 sm:pl-6">
                            <UseCaseLines list={f.useCases} />
                          </div>
                        )}
                      </li>
                    ))}
                  </ol>
                )}
              </Section>

              {m.unlinkedUseCases.length > 0 && (
                <Section
                  id="unlinked"
                  title="Use case chưa gắn tính năng"
                  aside={formatCount(m.unlinkedUseCases.length)}
                >
                  <p className="text-muted-foreground pb-2 text-sm">
                    Không truy được về phiếu — gắn tính năng ở màn khai báo, hoặc bỏ use case kèm lý
                    do.
                  </p>
                  <div
                    className="record-scroll"
                    role="region"
                    aria-label="Use case chưa liên kết"
                    tabIndex={0}
                  >
                    <UseCaseLines list={m.unlinkedUseCases} />
                  </div>
                </Section>
              )}
            </div>
          </div>
        );
      }}
    </Loaded>
  );
}
