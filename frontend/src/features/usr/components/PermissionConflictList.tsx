import { CircleCheck, SearchX } from 'lucide-react';

import { ClientPaged } from '@/components/common/ClientPaged';
import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { ApiError } from '@/lib/problem-details';

import { usePermissionConflicts } from '../api/usr-api';
import { CONFLICT_TYPE_LABEL } from '../labels';
import type { PermissionConflictQuery } from '../types';

/**
 * FR-USR-06 · Mục kiểm tra xung đột phân quyền. Dùng chung cho SCR-12 (Admin) và màn xếp lịch (PM)
 * để hai bên luôn thấy cùng một danh sách.
 */
export function PermissionConflictList({ params }: { params: PermissionConflictQuery }) {
  const conflicts = usePermissionConflicts(params);

  // Phạm vi không tồn tại là lỗi nhập ở bộ lọc, không phải lỗi hệ thống: báo nhẹ, không mã, không trace.
  if (conflicts.error instanceof ApiError && conflicts.error.code === 'NOT_FOUND') {
    return (
      <Note icon={SearchX}>
        Không tìm thấy phạm vi đã chọn nên chưa kiểm được. Sửa bộ lọc phía trên rồi kiểm lại.
      </Note>
    );
  }

  return (
    <Loaded query={conflicts} rows={3}>
      {(list) =>
        list.length === 0 ? (
          <Note icon={CircleCheck}>Không phát hiện xung đột nào trong phạm vi này.</Note>
        ) : (
          <ClientPaged items={list}>
            {(rows) => (
              <div
                className="record-scroll"
                role="region"
                aria-label="Bảng xung đột phân quyền"
                tabIndex={0}
              >
                <table className="ledger">
                  <caption className="sr-only">Xung đột phân quyền phát hiện được</caption>
                  <thead>
                    <tr className="border-border text-muted-foreground border-b text-left text-xs">
                      <th scope="col">Loại</th>
                      <th scope="col">Chi tiết</th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((c, i) => (
                      <tr key={`${c.type}-${i}`} className="border-border border-b align-top">
                        <td className="whitespace-nowrap">
                          <StatusTag tone="alert">
                            {CONFLICT_TYPE_LABEL[c.type] ?? c.type}
                          </StatusTag>
                        </td>
                        <td>{c.detail}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </ClientPaged>
        )
      }
    </Loaded>
  );
}
