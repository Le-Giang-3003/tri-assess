import { EyeOff } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { Missing, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { PillarLabel } from '@/components/common/PillarLabel';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Input } from '@/components/ui/input';
import { formatShortDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { useResolveClaim, useTriangulationMatrix } from '../api/tri-api';
import { CLAIM_STATUS_LABEL, CLAIM_VERDICT_LABEL, TRI_MESSAGES } from '../labels';
import type { ClaimSource, TriangulationCell, TriangulationRow } from '../types';

const SOURCES: { source: ClaimSource; note: string }[] = [
  { source: 'Internal', note: 'GVHD' },
  { source: 'External', note: 'Hội đồng' },
  { source: 'Industry', note: 'Công cụ + AI' },
];

const LEVEL_LABEL = { Pass: 'Đạt', NeedsRevision: 'Cần sửa', Fail: 'Không đạt' } as const;

/**
 * Giá trị một ô theo kiểu của nhận định. Ô KHÔNG có giá trị không bao giờ để trống: `missing` nói
 * đây là một khoảng trống đã biết (chưa ai ghi, thiếu bằng chứng) chứ không phải dữ liệu chưa tải,
 * còn `masked` là ô bị che (BR-31, SCR-35) — hai thứ khác nhau và phải trông khác nhau.
 */
function cellValue(
  cell: TriangulationCell | undefined,
  row: TriangulationRow,
): { text: string; missing?: boolean; masked?: boolean } {
  if (!cell) return { text: 'Chưa có', missing: true };
  if (cell.masked) return { text: 'Đã che', masked: true };
  if (cell.status === 'Unavailable') return { text: 'Thiếu bằng chứng', missing: true };
  if (row.valueType === 'Level')
    return cell.level ? { text: LEVEL_LABEL[cell.level] } : { text: 'Chưa ghi', missing: true };
  if (row.valueType === 'YesNo')
    return cell.yesNo == null
      ? { text: 'Chưa ghi', missing: true }
      : { text: cell.yesNo ? 'Có' : 'Không' };
  return cell.number == null ? { text: 'Chưa ghi', missing: true } : { text: String(cell.number) };
}

/** NFR-14: ai ghi, dựa vào đâu, AI lý giải thế nào, đo ở commit nào — một lần bấm ngay tại ô. */
function CellOrigin({ cell }: { cell: TriangulationCell }) {
  const p = cell.provenance;
  if (!p) return null;
  const lines: [string, string | null][] = [
    ['Người ghi', p.recordedByName],
    ['Lúc', cell.recordedAt && formatShortDateTime(cell.recordedAt)],
    ['Ghi chú', cell.note],
    ['Tham chiếu', cell.evidenceRefs],
    ['Phép đo', p.checkKey],
    ['Lý do của AI', p.aiRationale],
    ['Bằng chứng của AI', p.aiEvidenceLocations.join(' · ')],
    ['Commit', p.commitSha],
  ];
  return (
    <details className="mt-1 text-xs">
      <summary className="text-muted-foreground cursor-pointer">Nguồn gốc</summary>
      <dl className="mt-1 space-y-1">
        {lines.map(
          ([label, value]) =>
            value && (
              <div key={label}>
                <dt className="text-muted-foreground inline">{label}: </dt>
                <dd className="inline wrap-anywhere">{value}</dd>
              </div>
            ),
        )}
      </dl>
    </details>
  );
}

/** Một ô nguồn — dùng chung cho bảng (desktop) và thẻ (màn hẹp), nên hai nơi không bao giờ lệch. */
function SourceValue({ row, source }: { row: TriangulationRow; source: ClaimSource }) {
  const cell = row.cells.find((c) => c.source === source);
  const needed = row.requiredSources.includes(source);
  const v = cellValue(cell, row);
  // Trụ không bắt buộc và cũng chưa có gì thì chỉ còn MỘT dòng chữ nhạt: "chưa có" chồng lên
  // "không bắt buộc" lặp qua mọi dòng làm cột Industry ồn hơn cả hai cột có dữ liệu thật.
  if (!needed && v.missing)
    return <span className="text-muted-foreground text-xs">không bắt buộc</span>;
  return (
    <>
      {v.masked ? (
        <span className="text-muted-foreground inline-flex items-center gap-1.5 whitespace-nowrap">
          <EyeOff className="lucide size-3.5 shrink-0" aria-hidden="true" />
          {v.text}
        </span>
      ) : v.missing ? (
        <Missing>{v.text}</Missing>
      ) : (
        <span className="font-medium">{v.text}</span>
      )}
      {!needed && <span className="text-muted-foreground block text-xs">không bắt buộc</span>}
      {cell && <CellOrigin cell={cell} />}
    </>
  );
}

/** Trạng thái tam giác hoá + phán định của nhận định đó, cả hai đều lấy thẳng từ API. */
function ResultValue({ row }: { row: TriangulationRow }) {
  if (!row.result) return <Missing>Chưa tính</Missing>;
  const { status, verdict, insufficientEvidence } = row.result;
  return (
    <>
      <StatusTag
        tone={status === 'Conflict' ? 'alert' : status === 'Pending' ? 'warning' : 'success'}
      >
        {CLAIM_STATUS_LABEL[status]}
      </StatusTag>
      {verdict && (
        <span className="mt-1 block text-sm font-medium">{CLAIM_VERDICT_LABEL[verdict]}</span>
      )}
      {insufficientEvidence && (
        <span className="text-muted-foreground block text-xs">thiếu bằng chứng</span>
      )}
    </>
  );
}

/** FR-TRI-04 — hội đồng chọn giữa các giá trị đã quan sát, không thêm giá trị mới (BR-41). */
function ResolveForm({ row }: { row: TriangulationRow }) {
  const resolve = useResolveClaim();
  const [value, setValue] = useState('');
  const [note, setNote] = useState('');
  const result = row.result!;

  const submit = () => {
    const input =
      row.valueType === 'Level'
        ? { level: value as 'Pass' | 'NeedsRevision' | 'Fail' }
        : row.valueType === 'YesNo'
          ? { yesNo: value === 'true' }
          : { number: Number(value) };
    return resolve.mutateAsync({ id: result.id, rowVersion: result.rowVersion, note, ...input });
  };

  return (
    <div className="space-y-2">
      <InlineConfirm
        label={`Chốt xung đột ${row.claimCode}`}
        confirmLabel="Chốt"
        consequence={`Chốt ${row.claimCode} bằng một giá trị đã được các trụ ghi nhận. Mọi nhận định đổi sau lần chốt sẽ chạy lại.`}
        pending={resolve.isPending}
        canConfirm={!!note.trim() && value !== ''}
        onConfirm={submit}
      >
        <div className="field-grid grid gap-x-6 gap-y-3 lg:grid-cols-2">
          <Field label="Giá trị chốt">
            {(p) =>
              row.valueType === 'Level' ? (
                <Select {...p} value={value} onChange={(e) => setValue(e.target.value)}>
                  <option value="">Chọn…</option>
                  {Object.entries(LEVEL_LABEL).map(([k, v]) => (
                    <option key={k} value={k}>
                      {v}
                    </option>
                  ))}
                </Select>
              ) : row.valueType === 'YesNo' ? (
                <Select {...p} value={value} onChange={(e) => setValue(e.target.value)}>
                  <option value="">Chọn…</option>
                  <option value="true">Có</option>
                  <option value="false">Không</option>
                </Select>
              ) : (
                <Input
                  {...p}
                  type="number"
                  value={value}
                  onChange={(e) => setValue(e.target.value)}
                />
              )
            }
          </Field>
          <Field label="Lý do chốt">
            {(p) => (
              <Textarea
                {...p}
                rows={2}
                placeholder="Hội đồng dựa vào bằng chứng nào để chọn giá trị này."
                value={note}
                onChange={(e) => setNote(e.target.value)}
              />
            )}
          </Field>
        </div>
      </InlineConfirm>
      {resolve.error && <ProblemNotice flash error={resolve.error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/** Tên nhận định + các dấu giúp quét: mã, tiêu đề, sinh viên (nếu theo cá nhân), nhận định then chốt. */
function ClaimName({ row }: { row: TriangulationRow }) {
  return (
    <>
      <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
        <span className="figures font-semibold">{row.claimCode}</span>
        {row.isCritical && <StatusTag tone="strong">Then chốt</StatusTag>}
      </div>
      <div className="text-muted-foreground text-xs">
        {row.title}
        {row.studentName && ` · ${row.studentName}`}
      </div>
    </>
  );
}

type Filter = 'all' | 'conflict' | 'single' | 'pending' | 'settled';

const FILTERS: { key: Filter; label: string; match: (row: TriangulationRow) => boolean }[] = [
  { key: 'all', label: 'Tất cả', match: () => true },
  { key: 'conflict', label: 'Xung đột', match: (r) => r.result?.status === 'Conflict' },
  // `SingleSource` không phải xung đột mà cũng chưa xong: chỉ một trụ lên tiếng. Thiếu ô lọc này
  // thì những dòng đó chỉ thấy được ở "Tất cả", và tổng bốn ô lọc không bằng tổng số dòng.
  { key: 'single', label: 'Một nguồn', match: (r) => r.result?.status === 'SingleSource' },
  {
    key: 'pending',
    label: 'Chờ nguồn',
    match: (r) => !r.result || r.result.status === 'Pending' || r.result.insufficientEvidence,
  },
  {
    key: 'settled',
    label: 'Đã xong',
    match: (r) => r.result?.status === 'Consistent' || r.result?.status === 'Resolved',
  },
];

function FilterChip({
  active,
  count,
  children,
  onClick,
}: {
  active: boolean;
  count: number;
  children: ReactNode;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={active}
      onClick={onClick}
      className={cn(
        'inline-flex min-h-9 items-center gap-2 rounded-md border px-3 text-sm transition-colors',
        active
          ? 'border-control-border bg-accent text-foreground font-semibold'
          : 'border-border text-muted-foreground hover:bg-accent/60 hover:text-foreground',
      )}
    >
      {children}
      <span className="figures text-xs">{count}</span>
    </button>
  );
}

/**
 * Tab Ma trận của SCR-42 (FR-TRI-03, 04): ba trụ cạnh nhau, không bao giờ lấy trung bình — bất đồng
 * là xung đột để hội đồng chốt. Chốt chỉ mở khi người dùng là thành viên hội đồng; server kiểm vai.
 *
 * Bộ lọc ở đầu bảng chỉ lọc những dòng API đã trả về, theo đúng `status` API đã tính — màn này
 * không tự xếp loại lại nhận định nào. Dưới `md` bảng đổi sang danh sách thẻ, mỗi thẻ vẫn đặt ba
 * trụ cạnh nhau trên một hàng ba cột để việc đối chiếu không mất đi ở màn hẹp.
 */
export function MatrixTab({
  sessionId,
  readOnly = false,
}: {
  sessionId: number;
  readOnly?: boolean;
}) {
  const query = useTriangulationMatrix(sessionId);
  const [filter, setFilter] = useState<Filter>('all');
  return (
    <Loaded query={query} messages={TRI_MESSAGES}>
      {(m) => {
        const active = FILTERS.find((f) => f.key === filter) ?? FILTERS[0]!;
        const rows = m.rows.filter(active.match);
        return (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center gap-2">
              {FILTERS.map((f) => (
                <FilterChip
                  key={f.key}
                  active={f.key === filter}
                  count={m.rows.filter(f.match).length}
                  onClick={() => setFilter(f.key)}
                >
                  {f.label}
                </FilterChip>
              ))}
            </div>
            {m.industryMasked && (
              <p className="text-muted-foreground flex items-center gap-2 text-sm">
                <EyeOff className="lucide size-4 shrink-0" aria-hidden="true" />
                Cột Industry đang che tới khi hội đồng khoá đánh giá.
              </p>
            )}

            {m.internalMasked && (
              <p className="text-muted-foreground flex items-center gap-2 text-sm">
                <EyeOff className="lucide size-4 shrink-0" aria-hidden="true" />
                Cột Internal chỉ dành cho GVHD của nhóm và hội đồng.
              </p>
            )}

            {rows.length === 0 ? (
              <p className="text-muted-foreground border-border border-t py-6 text-sm">
                Không có nhận định nào ở nhóm “{active.label}”.
              </p>
            ) : (
              <>
                {/* Màn rộng: bảng, cột nhận định dính mép trái khi cuộn ngang ba cột nguồn. */}
                <div className="tri-matrix hidden overflow-auto md:block">
                  {/* `ledger` là kiểu bảng dùng chung của hệ: tiêu đề dính trên, cùng padding và
                      cùng kẻ ngang với mọi bảng khác trong app. */}
                  <table className="ledger min-w-[46rem]">
                    <caption className="sr-only">
                      Ma trận đối chiếu: mỗi nhận định theo ba nguồn và kết quả tam giác hoá
                    </caption>
                    <thead>
                      <tr>
                        <th scope="col" className="claim">
                          Nhận định
                        </th>
                        {SOURCES.map((s, i) => (
                          <th
                            key={s.source}
                            scope="col"
                            className={cn(i === 0 && 'border-border border-l')}
                          >
                            <PillarLabel pillar={s.source} note={s.note} />
                          </th>
                        ))}
                        <th scope="col" className="border-border border-l">
                          Kết quả
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {rows.map((row) => {
                        const conflict = row.result?.status === 'Conflict';
                        return [
                          <tr
                            key={`${row.claimDefinitionId}-${row.studentId}`}
                            // Dòng xung đột và form chốt của nó là MỘT khối: kẻ ngang chỉ đóng ở
                            // dưới form, không cắt ngang giữa hai thứ thuộc về nhau (xem CSS).
                            className={cn(conflict && 'is-conflict')}
                          >
                            <td className="claim">
                              <ClaimName row={row} />
                            </td>
                            {SOURCES.map((s, i) => (
                              <td
                                key={s.source}
                                className={cn(i === 0 && 'border-border border-l')}
                              >
                                <SourceValue row={row} source={s.source} />
                              </td>
                            ))}
                            <td className="border-border border-l">
                              <ResultValue row={row} />
                            </td>
                          </tr>,
                          // Form chốt đi hết bề ngang bảng thay vì nhét vào ô "Kết quả" — ô hẹp
                          // nhất của bảng, nơi hai ô nhập bị ép thành hai dòng chữ xuống hàng.
                          conflict && !readOnly && (
                            <tr
                              key={`${row.claimDefinitionId}-${row.studentId}-resolve`}
                              className="is-conflict resolve"
                            >
                              <td colSpan={5} className="pt-0 pb-3">
                                <ResolveForm row={row} />
                              </td>
                            </tr>
                          ),
                        ];
                      })}
                    </tbody>
                  </table>
                </div>

                {/* Màn hẹp: mỗi nhận định một thẻ, ba trụ vẫn nằm cạnh nhau trên một hàng ba cột. */}
                <ul
                  className="record-scroll space-y-3 md:hidden"
                  aria-label="Ma trận đối chiếu theo nhận định"
                  tabIndex={0}
                >
                  {rows.map((row) => (
                    <li
                      key={`${row.claimDefinitionId}-${row.studentId}`}
                      className={cn(
                        'border-border space-y-3 rounded-lg border p-3',
                        row.result?.status === 'Conflict' && 'tri-conflict-card',
                      )}
                    >
                      <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
                        <div className="min-w-0">
                          <ClaimName row={row} />
                        </div>
                        <div className="text-right">
                          <ResultValue row={row} />
                        </div>
                      </div>
                      <div className="border-border grid grid-cols-3 gap-2 border-t pt-3">
                        {SOURCES.map((s) => (
                          <div key={s.source} className="min-w-0">
                            <PillarLabel pillar={s.source} />
                            <div className="mt-1 text-sm break-words">
                              <SourceValue row={row} source={s.source} />
                            </div>
                          </div>
                        ))}
                      </div>
                      {row.result?.status === 'Conflict' && !readOnly && <ResolveForm row={row} />}
                    </li>
                  ))}
                </ul>
              </>
            )}
          </div>
        );
      }}
    </Loaded>
  );
}
