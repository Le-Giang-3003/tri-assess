import { Download, FileSpreadsheet } from 'lucide-react';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROLE_LABEL } from '@/constants/roles';
import { useRounds, useTeam, useTerms } from '@/features/acd/api/acd-api';
import type { Term } from '@/features/acd/types';
import { formatDateTime } from '@/lib/format';
import type { AccountRole } from '@/types/auth';

import {
  ACCOUNT_ROLES,
  useDownloadPermissionReport,
  usePermissionReportExport,
  usePermissionReportExports,
  useStartPermissionReport,
} from '../api/usr-api';
import { PermissionConflictList } from '../components/PermissionConflictList';
import { REPORT_STATUS_LABEL } from '../labels';
import type { PermissionReportExport, PermissionReportFormat } from '../types';

const toId = (value: string) => Number(value) || undefined;

/** Một dòng lịch sử xuất; dòng còn chạy tự poll tới khi xong. */
function ExportRow({ report: initial, terms }: { report: PermissionReportExport; terms?: Term[] }) {
  const running = initial.status === 'Queued' || initial.status === 'Running';
  const polled = usePermissionReportExport(running ? initial.id : null);
  const report = polled.data ?? initial;
  const download = useDownloadPermissionReport();
  // Phạm vi lưu bằng id; đọc tên từ cache dùng chung với bộ lọc phía trên.
  const rounds = useRounds(report.roundId ? (report.termId ?? undefined) : undefined);
  const team = useTeam(report.teamId ?? undefined);

  const scope = [
    report.termId && (terms?.find((t) => t.id === report.termId)?.code ?? `kỳ #${report.termId}`),
    report.roundId &&
      (rounds.data?.find((r) => r.id === report.roundId)?.name ?? `mốc #${report.roundId}`),
    report.teamId && (team.data?.projectCode ?? `nhóm #${report.teamId}`),
    report.role && ROLE_LABEL[report.role],
  ].filter(Boolean);

  return (
    <>
      <tr className="border-border border-b align-top">
        <td className="figures">#{report.id}</td>
        <td>
          <StatusTag
            key={report.status}
            className="pop-in"
            tone={report.status === 'Failed' ? 'alert' : report.status === 'Succeeded' ? 'success' : 'info'}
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
        </td>
      </tr>
      {/* Dòng riêng: ô "Tải" quá hẹp cho khung lỗi. */}
      {download.error && (
        <tr className="border-border border-b">
          <td colSpan={7}>
            <ProblemNotice flash error={download.error} />
          </td>
        </tr>
      )}
    </>
  );
}

/**
 * SCR-12 · Báo cáo phân quyền — FR-USR-06. Admin chọn phạm vi, xem mục xung đột ngay trên màn và
 * xuất file Excel / CSV (chạy nền, mỗi lần tải ghi audit log).
 */
export default function PermissionReportPage() {
  const [termId, setTermId] = useState<number>();
  const [roundId, setRoundId] = useState<number>();
  const [role, setRole] = useState<AccountRole>();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const terms = useTerms();
  const rounds = useRounds(termId);
  const exports = usePermissionReportExports(page, pageSize);
  const start = useStartPermissionReport();

  // Không lọc theo nhóm: Admin chưa đọc được danh sách nhóm (GET /terms/{id}/teams chỉ PM), và bắt
  // người dùng gõ id nhóm là đoán mò. Kỳ + mốc đã đủ để kiểm xung đột.
  const scope = { termId, roundId };
  const hasScope = !!termId;

  const exportAs = (format: PermissionReportFormat) =>
    start.mutate({ format, termId, roundId, role }, { onSuccess: () => setPage(1) });

  return (
    <Page
      className="usr-workspace"
      title="Báo cáo phân quyền"
      description="Ai giữ role và phân công nào, ở nhóm và mốc nào — kèm kiểm tra xung đột trước buổi review."
    >
      <div
        role="search"
        aria-label="Phạm vi báo cáo"
        className="usr-filter-panel grid grid-cols-1 items-start gap-4 sm:grid-cols-3"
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

      <Section id="conflicts" title="Kiểm tra xung đột" className="mt-6">
        {hasScope ? (
          <PermissionConflictList params={scope} />
        ) : (
          <Note>
            Chọn kỳ (và mốc nếu cần) để kiểm tra xung đột. Muốn kiểm cả hệ thống thì xuất file.
          </Note>
        )}
      </Section>

      <Section
        id="export"
        title="Xuất file"
        aside="Một dòng cho mỗi cặp người × role hoặc phân công"
        className="mt-6"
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
        {start.error && <ProblemNotice flash error={start.error} className="mt-3" />}

        <Loaded query={exports} rows={3}>
          {({ items, pagination }) =>
            items.length === 0 ? (
              <Note className="mt-6">Chưa xuất lần nào.</Note>
            ) : (
              <>
                <p className="text-muted-foreground mt-4 text-xs sm:hidden">
                  Vuốt ngang bảng để xem đầy đủ thông tin và nút tải.
                </p>
                <div
                  className="usr-table-scroll record-scroll mt-6"
                  role="region"
                  aria-label="Lịch sử xuất báo cáo, cuộn ngang để xem đầy đủ"
                  tabIndex={0}
                >
                  <table className="ledger min-w-[760px]">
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
                        <ExportRow key={r.id} report={r} terms={terms.data} />
                      ))}
                    </tbody>
                  </table>
                </div>
                <Pager
                  pagination={pagination}
                  onPage={setPage}
                  onPageSize={(size) => {
                    setPageSize(size);
                    setPage(1);
                  }}
                />
              </>
            )
          }
        </Loaded>
      </Section>
    </Page>
  );
}
