import { AlertTriangle, Check, Lock } from 'lucide-react';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useSubmission } from '@/features/evd/api/evd-api';
import { formatDateTime } from '@/lib/format';

import { useConfirmContributions, useContributions, useSaveContributions } from '../api/obs-api';
import { OBS_MESSAGES } from '../labels';
import type { ContributionRow, ContributionSet } from '../types';

interface Draft {
  studentId: number;
  roleTitle: string;
  developmentWork: string;
  documentationWork: string;
  ownedPaths: string;
  manHours: string;
  sharePercent: string;
  note: string;
}

const toDraft = (r: ContributionRow): Draft => ({
  studentId: r.studentId,
  roleTitle: r.roleTitle,
  developmentWork: r.developmentWork ?? '',
  documentationWork: r.documentationWork ?? '',
  ownedPaths: r.ownedPaths.join('\n'),
  manHours: String(r.manHours),
  sharePercent: String(r.sharePercent),
  note: r.note ?? '',
});

function ShareAllocationBar({ total }: { total: number }) {
  const clamped = Math.max(0, Math.min(100, total));
  const valid = total === 100;
  return (
    <div className="space-y-1.5">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <span className="figures font-medium">Tổng phân bổ: {total}% / 100%</span>
        <StatusTag tone={valid ? 'strong' : 'alert'}>
          {valid ? (
            <>
              <Check className="size-3" aria-hidden="true" />
              Tổng hợp lệ (100%)
            </>
          ) : (
            <>
              <AlertTriangle className="size-3" aria-hidden="true" />
              {total < 100 ? `Còn thiếu ${100 - total}%` : `Vượt ${total - 100}%`}
            </>
          )}
        </StatusTag>
      </div>
      <div
        className="bg-surface-subtle h-2 w-full overflow-hidden rounded-full"
        role="progressbar"
        aria-label="Tổng tỉ lệ đóng góp"
        aria-valuenow={clamped}
        aria-valuemin={0}
        aria-valuemax={100}
      >
        <div className="bg-primary h-full transition-all" style={{ width: `${clamped}%` }} />
      </div>
    </div>
  );
}

function Editor({ data, roundId, teamId }: { data: ContributionSet; roundId: number; teamId: number }) {
  const save = useSaveContributions(roundId, teamId);
  const [rows, setRows] = useState(() => data.rows.map(toDraft));
  const set = (i: number, patch: Partial<Draft>) =>
    setRows((rs) => rs.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  const total = rows.reduce((sum, r) => sum + (Number(r.sharePercent) || 0), 0);
  const totalHours = rows.reduce((sum, r) => sum + (Number(r.manHours) || 0), 0);

  return (
    <form
      className="space-y-4"
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate(
          rows.map((r) => ({
            studentId: r.studentId,
            roleTitle: r.roleTitle,
            developmentWork: r.developmentWork || null,
            documentationWork: r.documentationWork || null,
            ownedPaths: r.ownedPaths || null,
            manHours: Number(r.manHours) || 0,
            sharePercent: Number(r.sharePercent) || 0,
            note: r.note || null,
          })),
        );
      }}
    >
      <ShareAllocationBar total={total} />

      {rows.map((r, i) => {
        const meta = data.rows[i];
        return (
          <fieldset
            key={r.studentId}
            className="border-border bg-surface space-y-3 rounded-md border p-3.5"
          >
            <div className="flex flex-wrap items-center justify-between gap-2">
              <legend className="text-sm font-semibold">
                {meta?.studentName}
                {meta?.studentCode && (
                  <span className="figures text-muted-foreground font-normal">
                    {' '}
                    · {meta.studentCode}
                  </span>
                )}
              </legend>
              <span className="figures bg-surface-subtle text-muted-foreground rounded px-2 py-0.5 text-xs">
                {Number(r.sharePercent) || 0}% · {Number(r.manHours) || 0} giờ
              </span>
            </div>

            <div className="grid gap-3 sm:grid-cols-3">
              <Field label="Vai trò">
                {(a) => (
                  <Input
                    {...a}
                    required
                    maxLength={100}
                    value={r.roleTitle}
                    onChange={(e) => set(i, { roleTitle: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Giờ công">
                {(a) => (
                  <Input
                    {...a}
                    type="number"
                    min={0}
                    className="figures"
                    value={r.manHours}
                    onChange={(e) => set(i, { manHours: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Tỉ lệ đóng góp (%)">
                {(a) => (
                  <Input
                    {...a}
                    type="number"
                    min={0}
                    max={100}
                    className="figures"
                    value={r.sharePercent}
                    onChange={(e) => set(i, { sharePercent: e.target.value })}
                  />
                )}
              </Field>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Phần lập trình">
                {(a) => (
                  <Textarea
                    {...a}
                    rows={2}
                    maxLength={1000}
                    value={r.developmentWork}
                    onChange={(e) => set(i, { developmentWork: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Phần tài liệu">
                {(a) => (
                  <Textarea
                    {...a}
                    rows={2}
                    maxLength={1000}
                    value={r.documentationWork}
                    onChange={(e) => set(i, { documentationWork: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Đường dẫn phụ trách" hint="Mẫu glob cho C4/A1, mỗi dòng một mẫu.">
                {(a) => (
                  <Textarea
                    {...a}
                    rows={2}
                    className="font-mono text-xs"
                    maxLength={2000}
                    value={r.ownedPaths}
                    onChange={(e) => set(i, { ownedPaths: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Ghi chú" hint="Giải thích nếu có chênh lệch lớn giữa các thành viên.">
                {(a) => (
                  <Textarea
                    {...a}
                    rows={2}
                    maxLength={1000}
                    value={r.note}
                    onChange={(e) => set(i, { note: e.target.value })}
                  />
                )}
              </Field>
            </div>
          </fieldset>
        );
      })}

      <div className="flex flex-wrap items-center gap-4">
        <Button type="submit" disabled={save.isPending || total !== 100}>
          Lưu bảng đóng góp
        </Button>
        <span className="figures text-muted-foreground text-sm">
          Tổng giờ công: {totalHours} giờ · Tổng tỉ lệ: {total}%
        </span>
      </div>
      <Hint label="Lưu ý khi lưu">
        Lưu bảng mới sẽ xoá dấu xác nhận của GVHD — lời xác nhận cũ không còn nói về bảng này.
      </Hint>
      {save.error && <ProblemNotice error={save.error} messages={OBS_MESSAGES} />}
    </form>
  );
}

/**
 * Bảng đóng góp (FR-OBS-01, FR-OBS-02). Leader sửa cả bảng (BR-05), GVHD xác nhận; mọi người khác chỉ đọc.
 * Sau niêm phong bộ minh chứng trở thành chỉ đọc (423 `OBSERVATION_SEALED`).
 */
export function ContributionsSection({
  teamId,
  roundId,
  canEdit,
  canConfirm,
}: {
  teamId: number;
  roundId: number;
  canEdit: boolean;
  canConfirm: boolean;
}) {
  const query = useContributions(roundId, teamId);
  const confirm = useConfirmContributions(roundId, teamId);
  const submission = useSubmission(roundId, teamId);
  const isSealed = submission.data?.status === 'Sealed';

  return (
    <Loaded query={query} rows={5} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-2 text-sm">
            <StatusTag tone={data.isConfirmed ? 'strong' : 'neutral'}>
              {data.isConfirmed && <Check className="size-3" aria-hidden="true" />}
              {data.isConfirmed && data.supervisorConfirmedAt
                ? `GVHD đã xác nhận ${formatDateTime(data.supervisorConfirmedAt)}`
                : 'GVHD chưa xác nhận'}
            </StatusTag>
            <span className="figures text-muted-foreground">Tổng khai: {data.totalSharePercent}%</span>
          </div>

          {isSealed && (
            <Note icon={Lock}>
              Bộ minh chứng đã niêm phong ({submission.data?.sealedAt ? formatDateTime(submission.data.sealedAt) : 'Sealed'}) nên bảng đóng góp chỉ đọc (BR-40).
            </Note>
          )}

          {canEdit && !isSealed ? (
            // key theo xác nhận: lưu xong server xoá dấu, form khởi tạo lại từ bảng mới.
            <Editor
              key={`${data.supervisorConfirmedAt}-${data.totalSharePercent}`}
              data={data}
              roundId={roundId}
              teamId={teamId}
            />
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full min-w-[48rem] text-left text-sm">
                <caption className="sr-only">
                  Bảng đóng góp của nhóm: vai trò, công việc, đường dẫn phụ trách, giờ công và tỉ lệ
                </caption>
                <thead className="text-muted-foreground border-border border-b">
                  <tr>
                    <th scope="col" className="py-2 pr-4 font-medium">
                      Sinh viên
                    </th>
                    <th scope="col" className="py-2 pr-4 font-medium">
                      Vai trò
                    </th>
                    <th scope="col" className="py-2 pr-4 font-medium">
                      Công việc & ghi chú
                    </th>
                    <th scope="col" className="py-2 pr-4 font-medium">
                      Đường dẫn phụ trách
                    </th>
                    <th scope="col" className="py-2 pr-4 text-right font-medium">
                      Giờ công
                    </th>
                    <th scope="col" className="py-2 text-right font-medium">
                      Tỉ lệ
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {data.rows.map((r) => (
                    <tr key={r.studentId} className="border-border border-t align-top">
                      <td className="py-2.5 pr-4">
                        <div className="font-medium">{r.studentName}</div>
                        {r.studentCode && (
                          <div className="figures text-muted-foreground text-xs">{r.studentCode}</div>
                        )}
                      </td>
                      <td className="py-2.5 pr-4">{r.roleTitle}</td>
                      <td className="max-w-xs space-y-1 py-2.5 pr-4 text-xs">
                        {r.developmentWork && (
                          <p>
                            <span className="text-muted-foreground">Lập trình:</span> {r.developmentWork}
                          </p>
                        )}
                        {r.documentationWork && (
                          <p>
                            <span className="text-muted-foreground">Tài liệu:</span> {r.documentationWork}
                          </p>
                        )}
                        {r.note && (
                          <p className="text-muted-foreground italic">Ghi chú: {r.note}</p>
                        )}
                        {!r.developmentWork && !r.documentationWork && !r.note && (
                          <span className="text-muted-foreground">—</span>
                        )}
                      </td>
                      <td className="py-2.5 pr-4 font-mono text-xs whitespace-pre-line">
                        {r.ownedPaths.join('\n') || '—'}
                      </td>
                      <td className="figures py-2.5 pr-4 text-right">{r.manHours}</td>
                      <td className="figures py-2.5 text-right font-medium">{r.sharePercent}%</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {canConfirm && !isSealed && (
            <div className="space-y-2">
              <Button
                variant="outline"
                disabled={confirm.isPending || data.isConfirmed || data.totalSharePercent !== 100}
                onClick={() => confirm.mutate()}
              >
                <Lock className="size-4" aria-hidden="true" />
                {data.isConfirmed ? 'Đã xác nhận bảng đóng góp' : 'Xác nhận bảng đóng góp'}
              </Button>
              {!data.isConfirmed && data.totalSharePercent !== 100 && (
                <p className="text-muted-foreground text-xs">
                  Chỉ xác nhận được khi tổng tỉ lệ đóng góp của nhóm bằng 100%.
                </p>
              )}
              {confirm.error && <ProblemNotice error={confirm.error} messages={OBS_MESSAGES} />}
            </div>
          )}

          {!canEdit && !canConfirm && data.rows.length === 0 && (
            <Note>Nhóm chưa khai bảng đóng góp cho mốc này.</Note>
          )}
        </div>
      )}
    </Loaded>
  );
}
