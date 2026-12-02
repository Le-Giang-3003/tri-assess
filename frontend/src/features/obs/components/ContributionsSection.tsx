import { AlertTriangle, Check, Lock, Pencil, X } from 'lucide-react';
import { Dialog } from 'radix-ui';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { Loaded, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useTeam } from '@/features/acd/api/acd-api';
import { useSubmission } from '@/features/evd/api/evd-api';
import { formatDateTime } from '@/lib/format';

import { useConfirmContributions, useContributions, useSaveContributions } from '../api/obs-api';
import { OBS_MESSAGES } from '../labels';
import type { ContributionRow } from '../types';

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

function MemberEditDialog({
  open,
  meta,
  draft,
  otherShareTotal,
  onClose,
  onApply,
}: {
  open: boolean;
  meta: ContributionRow | undefined;
  draft: Draft | undefined;
  otherShareTotal: number;
  onClose: () => void;
  onApply: (next: Draft) => void;
}) {
  const [local, setLocal] = useState<Draft | undefined>(draft);
  const remaining = Math.max(0, 100 - otherShareTotal);

  if (!draft || !local) return null;

  const set = (patch: Partial<Draft>) => setLocal((prev) => (prev ? { ...prev, ...patch } : prev));
  const shareNum = local.sharePercent === '' ? 0 : Number(local.sharePercent);
  const exceedsRemaining = !Number.isNaN(shareNum) && shareNum > remaining;
  const shareInvalid = Number.isNaN(shareNum) || shareNum < 0 || exceedsRemaining;

  return (
    <Dialog.Root open={open} onOpenChange={(next) => !next && onClose()}>
      <Dialog.Portal>
        <Dialog.Overlay className="bg-foreground/40 data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200" />
        <Dialog.Content
          aria-describedby={undefined}
          className="border-border bg-surface-raised fixed top-1/2 left-1/2 z-50 flex max-h-[90svh] w-[min(42rem,calc(100vw-2rem))] -translate-x-1/2 -translate-y-1/2 flex-col rounded-xl border shadow-xl"
        >
          <header className="border-border flex items-start justify-between gap-3 border-b px-5 py-4">
            <div className="min-w-0 space-y-0.5">
              <Dialog.Title className="text-base font-semibold">
                {meta?.studentName ?? 'Thành viên'}
              </Dialog.Title>
              {meta?.studentCode && (
                <p className="figures text-muted-foreground text-xs">{meta.studentCode}</p>
              )}
            </div>
            <Dialog.Close
              aria-label="Đóng hộp thoại"
              className="text-muted-foreground hover:bg-accent hover:text-foreground inline-flex size-8 shrink-0 items-center justify-center rounded-md transition-colors"
            >
              <X className="size-4" aria-hidden="true" />
            </Dialog.Close>
          </header>

          <form
            className="flex flex-1 flex-col overflow-hidden"
            onSubmit={(e) => {
              e.preventDefault();
              if (shareInvalid) return;
              onApply(local);
              onClose();
            }}
          >
            <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4">
              <div className="grid gap-3 sm:grid-cols-3">
                <Field label="Vai trò">
                  {(a) => (
                    <Input
                      {...a}
                      required
                      maxLength={100}
                      placeholder="Ví dụ: Backend, Frontend, BA/Tester"
                      value={local.roleTitle}
                      onChange={(e) => set({ roleTitle: e.target.value })}
                    />
                  )}
                </Field>
                <Field label="Giờ công">
                  {(a) => (
                    <Input
                      {...a}
                      type="number"
                      min={0}
                      step="0.1"
                      className="figures"
                      value={local.manHours}
                      onChange={(e) => set({ manHours: e.target.value })}
                    />
                  )}
                </Field>
                <Field
                  label="Tỉ lệ đóng góp (%)"
                  hint={`Tối đa ${remaining}% (đã chia ${otherShareTotal}%)`}
                >
                  {(a) => (
                    <div className="space-y-1.5">
                      <Input
                        {...a}
                        type="number"
                        min={0}
                        max={remaining}
                        aria-invalid={shareInvalid || undefined}
                        className={`figures ${shareInvalid ? 'border-status-error' : ''}`}
                        value={local.sharePercent}
                        onChange={(e) => set({ sharePercent: e.target.value })}
                      />
                      {remaining > 0 && shareNum !== remaining && (
                        <button
                          type="button"
                          onClick={() => set({ sharePercent: String(remaining) })}
                          className="text-primary text-xs underline underline-offset-2"
                        >
                          Dùng tối đa ({remaining}%)
                        </button>
                      )}
                    </div>
                  )}
                </Field>
              </div>

              {exceedsRemaining && (
                <p role="alert" className="text-status-error flex items-center gap-1.5 text-xs">
                  <AlertTriangle className="size-3.5 shrink-0" aria-hidden="true" />
                  Tỉ lệ tối đa có thể nhập là {remaining}% (các thành viên khác đã chiếm{' '}
                  {otherShareTotal}%).
                </p>
              )}

              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Phần lập trình">
                  {(a) => (
                    <Textarea
                      {...a}
                      rows={3}
                      maxLength={1000}
                      value={local.developmentWork}
                      onChange={(e) => set({ developmentWork: e.target.value })}
                    />
                  )}
                </Field>
                <Field label="Phần tài liệu">
                  {(a) => (
                    <Textarea
                      {...a}
                      rows={3}
                      maxLength={1000}
                      value={local.documentationWork}
                      onChange={(e) => set({ documentationWork: e.target.value })}
                    />
                  )}
                </Field>
                <Field label="Đường dẫn phụ trách" hint="Mẫu glob cho C4/A1, mỗi dòng một mẫu.">
                  {(a) => (
                    <Textarea
                      {...a}
                      rows={3}
                      className="font-mono text-xs"
                      maxLength={2000}
                      placeholder="frontend/src/features/obs/**"
                      value={local.ownedPaths}
                      onChange={(e) => set({ ownedPaths: e.target.value })}
                    />
                  )}
                </Field>
                <Field label="Ghi chú" hint="Giải thích nếu có chênh lệch lớn giữa các thành viên.">
                  {(a) => (
                    <Textarea
                      {...a}
                      rows={3}
                      maxLength={1000}
                      value={local.note}
                      onChange={(e) => set({ note: e.target.value })}
                    />
                  )}
                </Field>
              </div>
            </div>

            <footer className="border-border flex flex-wrap items-center justify-end gap-2 border-t px-5 py-3">
              <Button type="button" variant="outline" onClick={onClose}>
                Huỷ
              </Button>
              <Button type="submit" disabled={shareInvalid || !local.roleTitle.trim()}>
                Xong
              </Button>
            </footer>
          </form>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

function Editor({
  initialRows,
  roundId,
  teamId,
  isInitialDraft,
}: {
  initialRows: ContributionRow[];
  roundId: number;
  teamId: number;
  isInitialDraft: boolean;
}) {
  const save = useSaveContributions(roundId, teamId);
  const [rows, setRows] = useState(() => initialRows.map(toDraft));
  const [editingIndex, setEditingIndex] = useState<number | null>(null);

  const total = rows.reduce((sum, r) => sum + (Number(r.sharePercent) || 0), 0);
  const totalHours = rows.reduce((sum, r) => sum + (Number(r.manHours) || 0), 0);
  const missingRoles = rows
    .map((r, i) => (!r.roleTitle.trim() ? initialRows[i]?.studentName : null))
    .filter((n): n is string => Boolean(n));

  const dirty =
    isInitialDraft ||
    rows.some((r, i) => {
      const orig = initialRows[i];
      if (!orig) return true;
      const base = toDraft(orig);
      return (
        r.roleTitle !== base.roleTitle ||
        r.developmentWork !== base.developmentWork ||
        r.documentationWork !== base.documentationWork ||
        r.ownedPaths !== base.ownedPaths ||
        r.manHours !== base.manHours ||
        r.sharePercent !== base.sharePercent ||
        r.note !== base.note
      );
    });

  const editingDraft = editingIndex !== null ? rows[editingIndex] : undefined;
  const editingMeta = editingIndex !== null ? initialRows[editingIndex] : undefined;
  const otherShareTotal =
    editingIndex !== null
      ? rows.reduce(
          (sum, r, i) => (i === editingIndex ? sum : sum + (Number(r.sharePercent) || 0)),
          0,
        )
      : 0;

  return (
    <div className="space-y-4">
      {isInitialDraft && (
        <Note>
          Mốc này chưa có bảng đóng góp — bấm vào từng thành viên để nhập vai trò, giờ công, đường
          dẫn và tỉ lệ % (tổng phải bằng 100%).
        </Note>
      )}

      <ShareAllocationBar total={total} />

      <div className="usr-table-scroll">
        <table className="w-full min-w-[34rem] text-left text-sm">
          <caption className="sr-only">Danh sách thành viên để khai báo bảng đóng góp</caption>
          <thead className="bg-surface-subtle/70 text-muted-foreground border-border border-b">
            <tr>
              <th scope="col" className="px-4 py-2.5 font-medium">
                Thành viên
              </th>
              <th scope="col" className="px-4 py-2.5 font-medium">
                Vai trò
              </th>
              <th scope="col" className="px-4 py-2.5 font-medium">
                Đường dẫn & công việc
              </th>
              <th scope="col" className="px-4 py-2.5 text-right font-medium whitespace-nowrap">
                Giờ công
              </th>
              <th scope="col" className="px-4 py-2.5 text-right font-medium whitespace-nowrap">
                Tỉ lệ
              </th>
              <th scope="col" className="px-4 py-2.5 text-right font-medium whitespace-nowrap">
                Thao tác
              </th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => {
              const meta = initialRows[i];
              const pathsCount = r.ownedPaths
                .split('\n')
                .map((p) => p.trim())
                .filter(Boolean).length;
              const summary = r.developmentWork || r.documentationWork || r.note;

              return (
                <tr key={r.studentId} className="border-border border-t align-middle">
                  <td className="px-4 py-3">
                    <div className="font-medium">{meta?.studentName}</div>
                    {meta?.studentCode && (
                      <div className="figures text-muted-foreground text-xs">
                        {meta.studentCode}
                      </div>
                    )}
                  </td>
                  <td className="px-4 py-3">
                    {r.roleTitle.trim() ? (
                      <span>{r.roleTitle}</span>
                    ) : (
                      <span className="text-status-warning text-xs">Chưa nhập vai trò</span>
                    )}
                  </td>
                  <td className="max-w-xs px-4 py-3 text-xs">
                    {pathsCount > 0 ? (
                      <span className="figures text-foreground font-medium">
                        {pathsCount} mẫu đường dẫn
                      </span>
                    ) : (
                      <span className="text-muted-foreground">Chưa có đường dẫn</span>
                    )}
                    {summary && <p className="text-muted-foreground truncate">{summary}</p>}
                  </td>
                  <td className="figures px-4 py-3 text-right">{Number(r.manHours) || 0}</td>
                  <td className="figures px-4 py-3 text-right font-medium">
                    {Number(r.sharePercent) || 0}%
                  </td>
                  <td className="px-4 py-3 text-right">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      aria-label={`Chỉnh sửa ${meta?.studentName ?? 'thành viên'}`}
                      onClick={() => setEditingIndex(i)}
                    >
                      <Pencil className="size-3.5" aria-hidden="true" />
                      Chỉnh sửa
                    </Button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      {missingRoles.length > 0 && (
        <p className="text-status-warning flex items-center gap-1.5 text-xs">
          <AlertTriangle className="size-3.5 shrink-0" aria-hidden="true" />
          Cần nhập vai trò cho: {missingRoles.join(', ')}.
        </p>
      )}

      <div className="flex flex-wrap items-center gap-4">
        <Button
          type="button"
          disabled={save.isPending || total !== 100 || missingRoles.length > 0}
          onClick={() =>
            save.mutate(
              rows.map((r) => ({
                studentId: r.studentId,
                roleTitle: r.roleTitle.trim(),
                developmentWork: r.developmentWork || null,
                documentationWork: r.documentationWork || null,
                ownedPaths: r.ownedPaths || null,
                manHours: Number(r.manHours) || 0,
                sharePercent: Number(r.sharePercent) || 0,
                note: r.note || null,
              })),
            )
          }
        >
          Lưu bảng đóng góp
        </Button>
        {dirty && <StatusTag tone="strong">Có thay đổi chưa lưu</StatusTag>}
        <span className="figures text-muted-foreground text-sm">
          Tổng giờ công: {totalHours} giờ · Tổng tỉ lệ: {total}%
        </span>
      </div>

      <Hint label="Lưu ý khi lưu">
        Lưu bảng mới sẽ xoá dấu xác nhận của GVHD — lời xác nhận cũ không còn nói về bảng này.
      </Hint>
      {save.error && <ProblemNotice error={save.error} messages={OBS_MESSAGES} />}

      {editingIndex !== null && (
        <MemberEditDialog
          key={editingIndex}
          open={editingIndex !== null}
          meta={editingMeta}
          draft={editingDraft}
          otherShareTotal={otherShareTotal}
          onClose={() => setEditingIndex(null)}
          onApply={(next) => setRows((rs) => rs.map((r, j) => (j === editingIndex ? next : r)))}
        />
      )}
    </div>
  );
}

/**
 * Bảng đóng góp (FR-OBS-01, FR-OBS-02). Leader sửa cả bảng (BR-05), GVHD xác nhận; mọi người khác chỉ đọc.
 * Khi mốc chưa có bảng đóng góp (`data.rows = []`), tự khởi tạo sẵn theo danh sách thành viên nhóm.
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
  const team = useTeam(teamId);
  const isSealed = submission.data?.status === 'Sealed';

  return (
    <Loaded query={query} rows={5} messages={OBS_MESSAGES}>
      {(data) => {
        const isInitialDraft = data.rows.length === 0;
        const initialRows: ContributionRow[] =
          data.rows.length > 0
            ? data.rows
            : (team.data?.members ?? []).map((m) => ({
                studentId: m.studentId,
                studentName: m.fullName,
                studentCode: m.studentCode,
                roleTitle: m.isLeader ? 'Team Leader' : '',
                developmentWork: null,
                documentationWork: null,
                ownedPaths: [],
                manHours: 0,
                sharePercent: 0,
                note: null,
              }));

        return (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center gap-2 text-sm">
              <StatusTag tone={data.isConfirmed ? 'strong' : 'neutral'}>
                {data.isConfirmed && <Check className="size-3" aria-hidden="true" />}
                {data.isConfirmed && data.supervisorConfirmedAt
                  ? `GVHD đã xác nhận ${formatDateTime(data.supervisorConfirmedAt)}`
                  : 'GVHD chưa xác nhận'}
              </StatusTag>
              <span className="figures text-muted-foreground">
                Tổng khai: {data.totalSharePercent}%
              </span>
            </div>

            {isSealed && (
              <Note icon={Lock}>
                Bộ minh chứng đã niêm phong (
                {submission.data?.sealedAt ? formatDateTime(submission.data.sealedAt) : 'Sealed'})
                nên bảng đóng góp chỉ đọc (BR-40).
              </Note>
            )}

            {canEdit && !isSealed ? (
              initialRows.length === 0 && team.isPending ? (
                <Skeleton rows={4} />
              ) : initialRows.length === 0 ? (
                <Note>Nhóm chưa có thành viên nào để khai báo bảng đóng góp.</Note>
              ) : (
                // key theo xác nhận và số dòng khởi tạo để form đồng bộ khi server hoặc team.members tải xong.
                <Editor
                  key={`${data.supervisorConfirmedAt}-${data.totalSharePercent}-${initialRows.length}`}
                  initialRows={initialRows}
                  roundId={roundId}
                  teamId={teamId}
                  isInitialDraft={isInitialDraft}
                />
              )
            ) : data.rows.length === 0 ? (
              <Note>Nhóm chưa khai bảng đóng góp cho mốc này.</Note>
            ) : (
              <div className="usr-table-scroll">
                <table className="w-full min-w-[34rem] text-left text-sm">
                  <caption className="sr-only">
                    Bảng đóng góp của nhóm: vai trò, công việc, đường dẫn phụ trách, giờ công và tỉ
                    lệ
                  </caption>
                  <thead className="bg-surface-subtle/70 text-muted-foreground border-border border-b">
                    <tr>
                      <th scope="col" className="px-4 py-2.5 font-medium">
                        Sinh viên
                      </th>
                      <th scope="col" className="px-4 py-2.5 font-medium">
                        Vai trò
                      </th>
                      <th scope="col" className="px-4 py-2.5 font-medium">
                        Công việc & ghi chú
                      </th>
                      <th scope="col" className="px-4 py-2.5 font-medium">
                        Đường dẫn phụ trách
                      </th>
                      <th
                        scope="col"
                        className="px-4 py-2.5 text-right font-medium whitespace-nowrap"
                      >
                        Giờ công
                      </th>
                      <th
                        scope="col"
                        className="px-4 py-2.5 text-right font-medium whitespace-nowrap"
                      >
                        Tỉ lệ
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.rows.map((r) => (
                      <tr key={r.studentId} className="border-border border-t align-top">
                        <td className="px-4 py-3">
                          <div className="font-medium">{r.studentName}</div>
                          {r.studentCode && (
                            <div className="figures text-muted-foreground text-xs">
                              {r.studentCode}
                            </div>
                          )}
                        </td>
                        <td className="px-4 py-3">{r.roleTitle}</td>
                        <td className="max-w-xs space-y-1 px-4 py-3 text-xs break-words">
                          {r.developmentWork && (
                            <p>
                              <span className="text-muted-foreground">Lập trình:</span>{' '}
                              {r.developmentWork}
                            </p>
                          )}
                          {r.documentationWork && (
                            <p>
                              <span className="text-muted-foreground">Tài liệu:</span>{' '}
                              {r.documentationWork}
                            </p>
                          )}
                          {r.note && (
                            <p className="text-muted-foreground italic">Ghi chú: {r.note}</p>
                          )}
                          {!r.developmentWork && !r.documentationWork && !r.note && (
                            <span className="text-muted-foreground">—</span>
                          )}
                        </td>
                        <td className="px-4 py-3 font-mono text-xs break-all whitespace-pre-line">
                          {r.ownedPaths.join('\n') || '—'}
                        </td>
                        <td className="figures px-4 py-3 text-right whitespace-nowrap">
                          {r.manHours}
                        </td>
                        <td className="figures px-4 py-3 text-right font-medium whitespace-nowrap">
                          {r.sharePercent}%
                        </td>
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
                  <Check className="size-4" aria-hidden="true" />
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
          </div>
        );
      }}
    </Loaded>
  );
}
