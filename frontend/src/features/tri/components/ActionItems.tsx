import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatShortDateTime } from '@/lib/format';

import { useAddActionItem, useDeleteActionItem, useReviewActionItem } from '../api/tri-api';
import { ACTION_STATUS_LABEL, PRIORITY_LABEL, TRI_MESSAGES } from '../labels';
import type { ActionItem, ActionItemPriority, Decision } from '../types';

function AddForm({ decisionId }: { decisionId: number }) {
  const add = useAddActionItem(decisionId);
  const [title, setTitle] = useState('');
  const [priority, setPriority] = useState<ActionItemPriority>('Mandatory');
  return (
    <form
      className="space-y-2"
      onSubmit={(e) => {
        e.preventDefault();
        add.mutate({ title, priority }, { onSuccess: () => setTitle('') });
      }}
    >
      <div className="flex flex-wrap items-end gap-3">
        <Field label="Mục cần xử lý mới" className="min-w-64 flex-1">
          {(p) => <Input {...p} maxLength={300} value={title} onChange={(e) => setTitle(e.target.value)} />}
        </Field>
        <Field label="Mức">
          {(p) => (
            <Select {...p} value={priority} onChange={(e) => setPriority(e.target.value as ActionItemPriority)}>
              {Object.entries(PRIORITY_LABEL).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Button type="submit" disabled={add.isPending || !title.trim()}>
          Thêm
        </Button>
      </div>
      {add.error && <ProblemNotice error={add.error} messages={TRI_MESSAGES} />}
    </form>
  );
}

/** Xác minh / từ chối phản hồi của sinh viên (FR-TRI-12). Từ chối bắt buộc có nhận xét. */
function ReviewControls({ item }: { item: ActionItem }) {
  const review = useReviewActionItem();
  const [note, setNote] = useState('');
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap gap-2">
        <InlineConfirm
          label="Xác minh"
          confirmLabel="Xác minh"
          consequence="Xác nhận sinh viên đã xử lý xong mục này."
          pending={review.isPending}
          onConfirm={() => review.mutateAsync({ id: item.id, verdict: 'verify', note: null })}
        />
        <InlineConfirm
          label="Từ chối"
          confirmLabel="Từ chối"
          consequence="Sinh viên được trả lời lại nếu còn hạn."
          pending={review.isPending}
          canConfirm={!!note.trim()}
          onConfirm={() => review.mutateAsync({ id: item.id, verdict: 'reject', note })}
        >
          <Field label="Nhận xét (bắt buộc)">
            {(p) => <Textarea {...p} value={note} onChange={(e) => setNote(e.target.value)} />}
          </Field>
        </InlineConfirm>
      </div>
      {review.error && <ProblemNotice error={review.error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/**
 * Mục cần xử lý của một quyết định (FR-TRI-07, 11, 12). Nháp: thêm / xoá. Đã công bố: người duyệt
 * xác minh hoặc từ chối phản hồi đã gửi. Việc trả lời là của sinh viên, ở SCR-58.
 */
export function ActionItems({ decision }: { decision: Decision }) {
  const remove = useDeleteActionItem();
  const draft = decision.status === 'Draft';
  const published = decision.status === 'Published';
  return (
    <section className="space-y-3">
      <h3 className="text-sm font-medium">Mục cần xử lý ({decision.actionItems.length})</h3>
      {decision.actionItems.length === 0 && (
        <p className="text-muted-foreground text-sm">Chưa có mục nào.</p>
      )}
      <ul className="divide-border divide-y">
        {decision.actionItems.map((item) => (
          <li key={item.id} className="space-y-2 py-2.5 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-medium">{item.code}</span>
              <StatusTag tone={item.priority === 'Mandatory' ? 'strong' : 'neutral'}>
                {PRIORITY_LABEL[item.priority]}
              </StatusTag>
              {published && <StatusTag>{ACTION_STATUS_LABEL[item.status]}</StatusTag>}
              {item.dueAt && (
                <span className="text-muted-foreground">hạn {formatShortDateTime(item.dueAt)}</span>
              )}
              {draft && (
                <Button
                  variant="outline"
                  className="ml-auto h-8 px-2"
                  disabled={remove.isPending}
                  onClick={() => remove.mutate(item.id)}
                >
                  Xoá
                </Button>
              )}
            </div>
            <div>{item.title}</div>
            {item.response && <p className="bg-muted/50 rounded-md p-2">Phản hồi: {item.response}</p>}
            {item.verificationNote && (
              <p className="text-muted-foreground">Nhận xét: {item.verificationNote}</p>
            )}
            {published && item.status === 'Submitted' && <ReviewControls item={item} />}
          </li>
        ))}
      </ul>
      {remove.error && <ProblemNotice error={remove.error} messages={TRI_MESSAGES} />}
      {draft && <AddForm decisionId={decision.id} />}
    </section>
  );
}
