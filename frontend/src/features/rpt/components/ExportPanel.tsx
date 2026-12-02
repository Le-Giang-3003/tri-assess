import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { formatShortDateTime } from '@/lib/format';

import {
  downloadReport,
  type RequestReportInput,
  useReportJobs,
  useRequestReport,
} from '../api/rpt-api';
import { REPORT_STATUS_LABEL, RPT_MESSAGES } from '../labels';
import type { ReportFormat, ReportType } from '../types';

/**
 * Xuất bất đồng bộ (FR-RPT-02, 05): yêu cầu → danh sách tự poll → tải khi `Succeeded`.
 * Nút tải chỉ vẽ khi file sẵn sàng nên không bao giờ gặp REPORT_NOT_READY; `Failed` hiện `errorMessage`.
 */
export function ExportPanel({
  type,
  scope,
}: {
  type: ReportType;
  scope: Omit<RequestReportInput, 'format'>;
}) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const jobs = useReportJobs(type, page, pageSize);
  const request = useRequestReport(type);
  const [format, setFormat] = useState<ReportFormat>('Xlsx');
  const [downloadError, setDownloadError] = useState(false);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <Field label="Định dạng">
          {(p) => (
            <Select
              {...p}
              value={format}
              onChange={(e) => setFormat(e.target.value as ReportFormat)}
            >
              <option value="Xlsx">Excel (.xlsx)</option>
              <option value="Csv">CSV</option>
            </Select>
          )}
        </Field>
        <Button
          disabled={request.isPending}
          onClick={() => request.mutate({ ...scope, format }, { onSuccess: () => setPage(1) })}
        >
          Xuất file
        </Button>
      </div>
      {request.error && <ProblemNotice error={request.error} messages={RPT_MESSAGES} />}
      {downloadError && (
        <p role="alert" className="text-sm">
          Không tải được file — thử lại.
        </p>
      )}
      <ul
        className="record-scroll divide-border divide-y text-sm"
        aria-label="Lịch sử xuất file"
        tabIndex={0}
      >
        {(jobs.data?.items ?? []).map((j) => (
          <li key={j.id} className="flex flex-wrap items-center gap-3 py-2.5">
            <span className="figures">#{j.id}</span>
            <StatusTag
              tone={
                j.status === 'Failed' ? 'alert' : j.status === 'Succeeded' ? 'strong' : 'neutral'
              }
            >
              {REPORT_STATUS_LABEL[j.status]}
            </StatusTag>
            <span className="text-muted-foreground">{formatShortDateTime(j.createdAt)}</span>
            {j.status === 'Succeeded' && (
              <Button
                variant="outline"
                className="ml-auto"
                onClick={() => {
                  setDownloadError(false);
                  downloadReport(type, j).catch(() => setDownloadError(true));
                }}
              >
                Tải {j.fileName}
              </Button>
            )}
            {j.status === 'Failed' && <span className="basis-full">{j.errorMessage}</span>}
          </li>
        ))}
      </ul>
      {jobs.data && jobs.data.pagination.totalItems > 0 && (
        <Pager
          pagination={jobs.data.pagination}
          onPage={setPage}
          onPageSize={(size) => {
            setPageSize(size);
            setPage(1);
          }}
        />
      )}
    </div>
  );
}
