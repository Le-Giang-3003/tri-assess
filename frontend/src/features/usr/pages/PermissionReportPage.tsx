import { Download, FileSpreadsheet } from 'lucide-react';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROLE_LABEL } from '@/constants/roles';
import { useRounds, useTerms } from '@/features/acd/api/acd-api';
import { formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import type { AccountRole } from '@/types/auth';

import {
  ACCOUNT_ROLES,
  useDownloadPermissionReport,
  usePermissionConflicts,
  usePermissionReportExport,
  usePermissionReportExports,
  useStartPermissionReport,
} from '../api/usr-api';
import { PermissionConflictList } from '../components/PermissionConflictList';
import { REPORT_STATUS_LABEL } from '../labels';
import type { PermissionReportExport, PermissionReportFormat } from '../types';

const toId = (value: string) => Number(value) || undefined;

/** Một dòng lịch sử xuất; dòng còn chạy tự poll tới khi xong. */
function ExportRow({ report: initial }: { report: PermissionReportExport }) {
  const running = initial.status === 'Queued' || initial.status === 'Running';
  const polled = usePermissionReportExport(running ? initial.id : null);
  const report = polled.data ?? initial;
  const download = useDownloadPermissionReport();

  const scope = [
    report.termId && `kỳ #${report.termId}`,
    report.roundId && `mốc #${report.roundId}`,
    report.teamId && `nhóm #${report.teamId}`,
    report.role && ROLE_LABEL[report.role],
  ].filter(Boolean);

  return (
    <tr className="border-border border-b align-top">
      <td className="figures">#{report.id}</td>
      <td>
        <StatusTag
          key={report.status}
          className="pop-in"
          tone={
            report.status === 'Failed'
              ? 'alert'
              : report.status === 'Succeeded'
                ? 'strong'
                : 'neutral'
          }
        >
          {REPORT_STATUS_LABEL[report.status]}
        </StatusTag>
        {report.errorMessage && (
          <p className="text-destructive mt-1 text-xs">{report.errorMessage}</p>
        )}
      </td>
      <td>{report.format === 'Csv' ? 'CSV' : 'Excel'}</td>
      <td>{scope.length ? scope.join(' · ') : 'Toàn hệ thống'}</td>
      <td className="figures whitespace-nowrap">{formatDateTime(report.createdAt)}</td>
      <td className="text-muted-foreground">{report.generatedByEmail ?? '—'}</td>
      <td>
        {report.status === 'Succeeded' && (
          <Button
            size="sm"
            variant="outline"
            className="pop-in"
            disabled={download.isPending}
            onClick={() => download.mutate(report)}
          >
            <Download aria-hidden="true" />
            Tải
          </Button>
        )}
        {download.error && <ProblemNotice error={download.error} className="mt-2" />}
      </td>
    </tr>
  );
}

/**
 * SCR-12 · Báo cáo phân quyền — FR-USR-06. Admin chọn phạm vi, xem mục xung đột ngay trên màn và
 * xuất file Excel / CSV (chạy nền, mỗi lần tải ghi audit log).
 */
export default function PermissionReportPage() {
  const [termId, setTermId] = useState<number>();
  const [roundId, setRoundId] = useState<number>();
  const [teamId, setTeamId] = useState<number>();
  const [teamDraft, setTeamDraft] = useState('');
  const [role, setRole] = useState<AccountRole>();
  const [page, setPage] = useState(1);

  const terms = useTerms();
  const rounds = useRounds(termId);
  const exports = usePermissionReportExports(page);
  const start = useStartPermissionReport();

  const scope = { termId, roundId, teamId };
  const hasScope = !!(termId || roundId || teamId);
  // Cùng query key với PermissionConflictList nên không gọi thêm lần nào — chỉ để báo lỗi ngay dưới ô nhập.
  const conflicts = usePermissionConflicts(scope);
  const teamMissing =
    !!teamId && conflicts.error instanceof ApiError && conflicts.error.code === 'NOT_FOUND';
  const applyTeam = () => setTeamId(toId(teamDraft));

  const exportAs = (format: PermissionReportFormat) =>
    start.mutate({ format, termId, roundId, teamId, role }, { onSuccess: () => setPage(1) });

  return (
    <Page
      title="Báo cáo phân quyền"
      description="Ai giữ role và phân công nào, ở nhóm và mốc nào — kèm kiểm tra xung đột trước buổi review."
    >
      <div
        role="search"
        aria-label="Phạm vi báo cáo"
        className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4"
      >
        <Field label="Kỳ">
          {(a) => (
            <Select
              {...a}
              value={termId ?? ''}
              onChange={(e) => {
                setTermId(toId(e.target.value));
                setRoundId(undefined);
              }}
            >
              <option value="">Mọi kỳ</option>
              {terms.data?.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.code} — {t.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Mốc" hint={termId ? undefined : 'Chọn kỳ trước.'}>
          {(a) => (
            <Select
              {...a}
              value={roundId ?? ''}
              disabled={!termId}
              onChange={(e) => setRoundId(toId(e.target.value))}
            >
              <option value="">Mọi mốc</option>
              {rounds.data?.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field
          label="Số nhóm"
          hint="Số cuối trong địa chỉ trang nhóm, ví dụ /pm/teams/12 thì nhập 12."
          error={teamMissing ? `Không có nhóm số ${teamId}.` : undefined}
        >
          {(a) => (
            <Input
              {...a}
              type="number"
              min={1}
              value={teamDraft}
              onChange={(e) => setTeamDraft(e.target.value)}
              onBlur={applyTeam}
              onKeyDown={(e) => e.key === 'Enter' && applyTeam()}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Role" hint="Chỉ áp cho file xuất.">
          {(a) => (
            <Select
              {...a}
              value={role ?? ''}
              onChange={(e) => setRole((e.target.value || undefined) as AccountRole | undefined)}
            >
              <option value="">Mọi role</option>
              {ACCOUNT_ROLES.map((r) => (
                <option key={r} value={r}>
                  {ROLE_LABEL[r]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>

      <Section id="conflicts" title="Kiểm tra xung đột" className="mt-10">
        {hasScope ? (
          <PermissionConflictList params={scope} />
        ) : (
          <Note>
            Chọn kỳ, mốc hoặc nhóm để kiểm tra xung đột. Muốn kiểm cả hệ thống thì xuất file.
          </Note>
        )}
      </Section>

      <Section
        id="export"
        title="Xuất file"
        aside="Một dòng cho mỗi cặp người × role hoặc phân công"
        className="mt-10"
      >
        <div className="flex flex-wrap gap-3">
          <Button disabled={start.isPending} onClick={() => exportAs('Xlsx')}>
            <FileSpreadsheet aria-hidden="true" />
            Xuất Excel
          </Button>
          <Button variant="outline" disabled={start.isPending} onClick={() => exportAs('Csv')}>
            Xuất CSV
          </Button>
        </div>
        {start.error && <ProblemNotice error={start.error} className="mt-3" />}

        <Loaded query={exports} rows={3}>
          {({ items, pagination }) =>
            items.length === 0 ? (
              <Note className="mt-6">Chưa xuất lần nào.</Note>
            ) : (
              <>
                <table className="ledger mt-6">
                  <caption className="sr-only">
                    Các lần xuất báo cáo phân quyền, mới nhất trước
                  </caption>
                  <thead>
                    <tr className="border-border text-muted-foreground border-b text-left text-xs">
                      <th scope="col">Lần</th>
                      <th scope="col">Trạng thái</th>
                      <th scope="col">Định dạng</th>
                      <th scope="col">Phạm vi</th>
                      <th scope="col">Lúc yêu cầu</th>
                      <th scope="col">Người xuất</th>
                      <th scope="col">
                        <span className="sr-only">Tải</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((r) => (
                      <ExportRow key={r.id} report={r} />
                    ))}
                  </tbody>
                </table>
                {pagination.totalPages > 1 && (
                  <div className="mt-3 flex items-center gap-3 text-sm">
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={page <= 1}
                      onClick={() => setPage(page - 1)}
                    >
                      Trước
                    </Button>
                    <span className="figures">
                      {page} / {pagination.totalPages}
                    </span>
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={page >= pagination.totalPages}
                      onClick={() => setPage(page + 1)}
                    >
                      Sau
                    </Button>
                  </div>
                )}
              </>
            )
          }
        </Loaded>
      </Section>
    </Page>
  );
}
