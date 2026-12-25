import { AlertTriangle, Check, Minus } from 'lucide-react';

import { StatusTag } from '@/components/common/DataList';

import { REASON_LABEL } from '../labels';
import type { IndividualEligibility } from '../types';

/**
 * Ba trạng thái theo docs/api/obs.md: `true` đạt, `false` không đạt (cảnh báo), `null` chưa đủ
 * dữ liệu — tuyệt đối không quy `null` thành "đạt" hay "không đạt".
 */
export function ConditionCell({
  value,
  detail,
}: {
  value: boolean | null;
  detail?: string | null;
}) {
  if (value === null) {
    return (
      <div className="space-y-0.5">
        <StatusTag tone="neutral">
          <Minus className="size-3" aria-hidden="true" />
          Chưa đủ dữ liệu
        </StatusTag>
        {detail && <div className="figures text-muted-foreground text-xs">{detail}</div>}
      </div>
    );
  }
  if (value) {
    return (
      <div className="space-y-0.5">
        <StatusTag tone="success">
          <Check className="size-3" aria-hidden="true" />
          Đạt
        </StatusTag>
        {detail && <div className="figures text-muted-foreground text-xs">{detail}</div>}
      </div>
    );
  }
  return (
    <div className="space-y-0.5">
      <StatusTag tone="alert">
        <AlertTriangle className="size-3" aria-hidden="true" />
        Chưa đạt
      </StatusTag>
      {detail && <div className="figures text-muted-foreground text-xs">{detail}</div>}
    </div>
  );
}

/**
 * Bảng điều kiện cá nhân A3, S1, S2 (FR-OBS-09, BR-39) — dùng chung ở SCR-35 và SCR-41.
 */
export function EligibilityTable({ list }: { list: IndividualEligibility[] }) {
  if (list.length === 0) {
    return <p className="text-muted-foreground text-sm">Chưa có dữ liệu điều kiện cá nhân.</p>;
  }

  return (
    <div
      className="usr-table-scroll record-scroll"
      role="region"
      aria-label="Bảng điều kiện cá nhân"
      tabIndex={0}
    >
      <table className="ledger min-w-[34rem]">
        <caption className="sr-only">
          Điều kiện cá nhân A3 (sàn OGA), S1 (OGA hiện tại), S2 (dự họp GVHD) từng sinh viên
        </caption>
        <thead>
          <tr>
            <th scope="col">Sinh viên</th>
            <th scope="col">A3 · Sàn OGA</th>
            <th scope="col">S1 · OGA hiện tại</th>
            <th scope="col">S2 · Dự họp GVHD</th>
            <th scope="col">Tổng hợp (BR-39)</th>
          </tr>
        </thead>
        <tbody>
          {list.map((s) => (
            <tr key={s.studentId}>
              <td>
                <div className="font-medium">{s.studentName}</div>
                {s.studentCode && (
                  <div className="figures text-muted-foreground text-xs">{s.studentCode}</div>
                )}
              </td>
              <td>
                <ConditionCell value={s.meetsOgaPartFloor} />
              </td>
              <td>
                <ConditionCell
                  value={s.meetsOgaAverage}
                  detail={s.currentOga !== null ? `OGA: ${s.currentOga}` : null}
                />
              </td>
              <td>
                <ConditionCell
                  value={s.meetsMeetingAttendance}
                  detail={s.supervisorMeetingRate !== null ? `${s.supervisorMeetingRate}%` : null}
                />
              </td>
              <td className="space-y-1">
                <StatusTag tone={s.isEligible ? 'strong' : 'alert'}>
                  {!s.isEligible && <AlertTriangle className="size-3" aria-hidden="true" />}
                  {s.isEligible ? 'Không có cảnh báo' : 'Có cảnh báo'}
                </StatusTag>
                {s.reasonCodes.length > 0 && (
                  <p className="text-muted-foreground text-xs">
                    {s.reasonCodes.map((c) => REASON_LABEL[c]).join('; ')}
                  </p>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
