import { Lock } from 'lucide-react';
import { useState } from 'react';

import { Note } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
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

function Editor({ data, roundId, teamId }: { data: ContributionSet; roundId: number; teamId: number }) {
  const save = useSaveContributions(roundId, teamId);
  const [rows, setRows] = useState(() => data.rows.map(toDraft));
  const set = (i: number, patch: Partial<Draft>) =>
    setRows((rs) => rs.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  const total = rows.reduce((sum, r) => sum + (Number(r.sharePercent) || 0), 0);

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
      {rows.map((r, i) => (
        <fieldset key={r.studentId} className="border-border space-y-3 border-t pt-3">
          <legend className="text-sm font-medium">{data.rows[i]?.studentName}</legend>
          <div className="grid gap-3 sm:grid-cols-3">
            <Field label="Vai trò">
              {(a) => (
                <Input {...a} required maxLength={100} value={r.roleTitle} onChange={(e) => set(i, { roleTitle: e.target.value })} />
              )}
            </Field>
            <Field label="Giờ công">
              {(a) => (
                <Input {...a} type="number" min={0} value={r.manHours} onChange={(e) => set(i, { manHours: e.target.value })} />
              )}
            </Field>
            <Field label="Tỉ lệ đóng góp (%)">
              {(a) => (
                <Input {...a} type="number" min={0} max={100} value={r.sharePercent} onChange={(e) => set(i, { sharePercent: e.target.value })} />
              )}
            </Field>
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Phần lập trình">
              {(a) => <Textarea {...a} maxLength={1000} value={r.developmentWork} onChange={(e) => set(i, { developmentWork: e.target.value })} />}
            </Field>
            <Field label="Phần tài liệu">
              {(a) => <Textarea {...a} maxLength={1000} value={r.documentationWork} onChange={(e) => set(i, { documentationWork: e.target.value })} />}
            </Field>
            <Field label="Đường dẫn phụ trách" hint="Mẫu glob, mỗi dòng một mẫu.">
              {(a) => <Textarea {...a} maxLength={2000} value={r.ownedPaths} onChange={(e) => set(i, { ownedPaths: e.target.value })} />}
            </Field>
            <Field label="Ghi chú">
              {(a) => <Textarea {...a} maxLength={1000} value={r.note} onChange={(e) => set(i, { note: e.target.value })} />}
            </Field>
          </div>
        </fieldset>
      ))}
      <div className="flex flex-wrap items-center gap-4">
        <Button type="submit" disabled={save.isPending}>
          Lưu bảng đóng góp
        </Button>
        <span className={total === 100 ? 'text-sm' : 'text-destructive text-sm'}>Tổng: {total}% (phải bằng 100)</span>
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
 * Sau niêm phong server trả 423 `OBSERVATION_SEALED`, hiện nguyên văn lý do.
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
  return (
    <Loaded query={query} rows={5} messages={OBS_MESSAGES}>
      {(data) => (
        <div className="space-y-4">
          <p className="text-sm">
            Tổng {data.totalSharePercent}% ·{' '}
            {data.isConfirmed && data.supervisorConfirmedAt
              ? `GVHD đã xác nhận ${formatDateTime(data.supervisorConfirmedAt)}`
              : 'GVHD chưa xác nhận'}
          </p>
          {canEdit ? (
            // key theo xác nhận: lưu xong server xoá dấu, form khởi tạo lại từ bảng mới.
            <Editor key={`${data.supervisorConfirmedAt}-${data.totalSharePercent}`} data={data} roundId={roundId} teamId={teamId} />
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <caption className="sr-only">
                  Bảng đóng góp của nhóm: vai trò, đường dẫn phụ trách, giờ công và tỉ lệ
                </caption>
                <thead className="text-muted-foreground">
                  <tr>
                    <th scope="col" className="py-2 pr-4 font-normal">
                      Sinh viên
                    </th>
                    <th scope="col" className="py-2 pr-4 font-normal">
                      Vai trò
                    </th>
                    <th scope="col" className="py-2 pr-4 font-normal">
                      Đường dẫn phụ trách
                    </th>
                    <th scope="col" className="py-2 pr-4 text-right font-normal">
                      Giờ công
                    </th>
                    <th scope="col" className="py-2 text-right font-normal">
                      Tỉ lệ
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {data.rows.map((r) => (
                    <tr key={r.studentId} className="border-border border-t align-top">
                      <td className="py-2 pr-4">{r.studentName}</td>
                      <td className="py-2 pr-4">{r.roleTitle}</td>
                      <td className="py-2 pr-4 whitespace-pre-line">{r.ownedPaths.join('\n') || '—'}</td>
                      <td className="py-2 pr-4 text-right tabular-nums">{r.manHours}</td>
                      <td className="py-2 text-right tabular-nums">{r.sharePercent}%</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
          {canConfirm && (
            <div className="space-y-2">
              <Button variant="outline" disabled={confirm.isPending || data.isConfirmed} onClick={() => confirm.mutate()}>
                <Lock aria-hidden="true" /> Xác nhận bảng đóng góp
              </Button>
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
