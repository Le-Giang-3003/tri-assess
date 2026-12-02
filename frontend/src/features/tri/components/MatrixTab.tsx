import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { PillarLabel } from '@/components/common/PillarLabel';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Input } from '@/components/ui/input';

import { useResolveClaim, useTriangulationMatrix } from '../api/tri-api';
import { CLAIM_STATUS_LABEL, TRI_MESSAGES } from '../labels';
import type { ClaimSource, TriangulationCell, TriangulationRow } from '../types';

const SOURCES: { source: ClaimSource; note: string }[] = [
  { source: 'Internal', note: 'GVHD' },
  { source: 'External', note: 'Hội đồng' },
  { source: 'Industry', note: 'Công cụ + AI' },
];

const LEVEL_LABEL = { Pass: 'Đạt', NeedsRevision: 'Cần sửa', Fail: 'Không đạt' } as const;

/** Giá trị một ô theo kiểu của nhận định; ô bị che (BR-31) nói rõ là đang che, không để trống. */
function cellText(cell: TriangulationCell | undefined, row: TriangulationRow) {
  if (!cell) return 'Chưa có';
  if (cell.masked) return 'Đang che tới khi khoá đánh giá';
  if (cell.status === 'Unavailable') return 'Thiếu bằng chứng';
  if (row.valueType === 'Level') return cell.level ? LEVEL_LABEL[cell.level] : 'Chưa ghi';
  if (row.valueType === 'YesNo')
    return cell.yesNo == null ? 'Chưa ghi' : cell.yesNo ? 'Có' : 'Không';
  return cell.number == null ? 'Chưa ghi' : String(cell.number);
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
        label="Chốt xung đột"
        confirmLabel="Chốt"
        consequence={`Chốt ${row.claimCode} bằng một giá trị đã được các trụ ghi nhận. Mọi nhận định đổi sau lần chốt sẽ chạy lại.`}
        pending={resolve.isPending}
        canConfirm={!!note.trim() && value !== ''}
        onConfirm={submit}
      >
        <div className="grid gap-3 sm:grid-cols-2">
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
            {(p) => <Textarea {...p} value={note} onChange={(e) => setNote(e.target.value)} />}
          </Field>
        </div>
      </InlineConfirm>
      {resolve.error && <ProblemNotice error={resolve.error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/**
 * Tab Ma trận của SCR-42 (FR-TRI-03, 04): ba trụ cạnh nhau, không bao giờ lấy trung bình — bất đồng
 * là xung đột để hội đồng chốt. Chốt chỉ mở khi người dùng là thành viên hội đồng; server kiểm vai.
 */
export function MatrixTab({ sessionId }: { sessionId: number }) {
  const query = useTriangulationMatrix(sessionId);
  return (
    <Loaded query={query} messages={TRI_MESSAGES}>
      {(m) => (
        <div className="space-y-3">
          <p className="text-muted-foreground text-sm">
            {m.conflictCount} xung đột · {m.pendingCount} nhận định còn chờ nguồn.
            {m.industryMasked && ' Cột Industry che tới khi khoá đánh giá.'}
          </p>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[44rem] border-collapse text-sm">
              <caption className="sr-only">
                Ma trận đối chiếu: mỗi nhận định theo ba nguồn và kết quả tam giác hoá
              </caption>
              <thead>
                <tr className="border-border border-b text-left align-bottom">
                  <th scope="col" className="py-2 pr-3 text-xs font-semibold">
                    Nhận định
                  </th>
                  {SOURCES.map((s) => (
                    <th key={s.source} scope="col" className="px-2 py-2">
                      <PillarLabel pillar={s.source} note={s.note} />
                    </th>
                  ))}
                  <th scope="col" className="py-2 pl-3 text-xs font-semibold">
                    Kết quả
                  </th>
                </tr>
              </thead>
              <tbody>
                {m.rows.map((row) => (
                  <tr
                    key={`${row.claimDefinitionId}-${row.studentId}`}
                    className="border-border border-b align-top"
                  >
                    <td className="py-2.5 pr-3">
                      <div className="font-medium">{row.claimCode}</div>
                      <div className="text-muted-foreground text-xs">
                        {row.title}
                        {row.studentName && ` · ${row.studentName}`}
                      </div>
                    </td>
                    {SOURCES.map((s) => {
                      const cell = row.cells.find((c) => c.source === s.source);
                      const needed = row.requiredSources.includes(s.source);
                      return (
                        <td key={s.source} className="px-2 py-2.5">
                          {cellText(cell, row)}
                          {!needed && (
                            <span className="text-muted-foreground block text-xs">
                              không bắt buộc
                            </span>
                          )}
                        </td>
                      );
                    })}
                    <td className="space-y-2 py-2.5 pl-3">
                      {row.result ? (
                        <>
                          <StatusTag tone={row.result.status === 'Conflict' ? 'alert' : 'neutral'}>
                            {CLAIM_STATUS_LABEL[row.result.status]}
                          </StatusTag>
                          {row.result.insufficientEvidence && (
                            <span className="text-muted-foreground block text-xs">
                              thiếu bằng chứng
                            </span>
                          )}
                          {row.result.status === 'Conflict' && <ResolveForm row={row} />}
                        </>
                      ) : (
                        <span className="text-muted-foreground">Chưa tính</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </Loaded>
  );
}
