import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { HoldButton } from '@/components/common/HoldButton';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatShortDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';

import {
  useAddActionItem,
  useDeleteActionItem,
  useDownloadResponseArtifact,
  useReviewActionItem,
  useTriangulationMatrix,
  useUpdateActionItem,
} from '../api/tri-api';
import { ACTION_STATUS_LABEL, PRIORITY_LABEL, TRI_MESSAGES } from '../labels';
import type { ActionItem, ActionItemPriority, Decision } from '../types';

/** Nhận định mà mục này sửa (FR-TRI-07, không bắt buộc) — lấy từ ma trận của chính lượt đó. */
function ClaimField({
  sessionId,
  value,
  onChange,
}: {
  sessionId: number;
  value: number | null;
  onChange: (id: number | null) => void;
}) {
  const matrix = useTriangulationMatrix(sessionId);
  // Nhận định cá nhân có một dòng cho mỗi sinh viên nên phải gộp lại.
  const claims = new Map(
    matrix.data?.rows.map((r) => [r.claimDefinitionId, `${r.claimCode} · ${r.title}`]),
  );
  return (
    <Field label="Nhận định liên quan (không bắt buộc)">
      {(p) => (
        <Select
          {...p}
          className="max-w-full"
          value={value ?? ''}
          onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)}
        >
          <option value="">Không gắn</option>
          {/* Ma trận chưa tải xong thì vẫn giữ lựa chọn đang có, không để ô nhảy về "Không gắn". */}
          {value !== null && !claims.has(value) && <option value={value}>#{value}</option>}
          {[...claims].map(([id, label]) => (
            <option key={id} value={id}>
              {label}
            </option>
          ))}
        </Select>
      )}
    </Field>
  );
}

function AddForm({ decisionId, sessionId }: { decisionId: number; sessionId: number }) {
  const add = useAddActionItem(decisionId);
  const [claimDefinitionId, setClaimDefinitionId] = useState<number | null>(null);
  const [title, setTitle] = useState('');
  const [priority, setPriority] = useState<ActionItemPriority>('Mandatory');
  return (
    <form
      className="space-y-2"
      onSubmit={(e) => {
        e.preventDefault();
        add.mutate(
          { title, priority, claimDefinitionId },
          {
            onSuccess: () => {
              setTitle('');
              setClaimDefinitionId(null);
            },
          },
        );
      }}
    >
      <div className="flex flex-wrap items-end gap-3">
        <Field label="Mục cần xử lý mới" className="min-w-64 flex-1">
          {(p) => (
            <Input
              {...p}
              maxLength={300}
              value={title}
              onChange={(e) => setTitle(e.target.value)}
            />
          )}
        </Field>
        <Field label="Mức">
          {(p) => (
            <Select
              {...p}
              value={priority}
              onChange={(e) => setPriority(e.target.value as ActionItemPriority)}
            >
              {Object.entries(PRIORITY_LABEL).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <ClaimField
          sessionId={sessionId}
          value={claimDefinitionId}
          onChange={setClaimDefinitionId}
        />
        <Button variant="create" type="submit" disabled={add.isPending || !title.trim()}>
          Thêm
        </Button>
      </div>
      {add.error && <ProblemNotice flash error={add.error} messages={TRI_MESSAGES} />}
    </form>
  );
}

/** FR-TRI-07: sửa mục trong nháp. Không gửi `dueAt`: `item.dueAt` là hạn THỰC TẾ, gửi lại sẽ ghim hạn của quyết định vào mục. */
function EditForm({
  item,
  sessionId,
  onDone,
}: {
  item: ActionItem;
  sessionId: number;
  onDone: () => void;
}) {
  const update = useUpdateActionItem();
  const [title, setTitle] = useState(item.title);
  const [priority, setPriority] = useState<ActionItemPriority>(item.priority);
  const [description, setDescription] = useState(item.description ?? '');
  const [claimDefinitionId, setClaimDefinitionId] = useState(item.claimDefinitionId);
  return (
    <form
      className="space-y-2"
      onSubmit={(e) => {
        e.preventDefault();
        update.mutate(
          {
            id: item.id,
            title,
            priority,
            description: description.trim() || null,
            claimDefinitionId,
          },
          { onSuccess: onDone },
        );
      }}
    >
      <div className="flex flex-wrap items-end gap-3">
        <Field label="Nội dung" className="min-w-64 flex-1">
          {(p) => (
            <Input
              {...p}
              maxLength={300}
              value={title}
              onChange={(e) => setTitle(e.target.value)}
            />
          )}
        </Field>
        <Field label="Mức">
          {(p) => (
            <Select
              {...p}
              value={priority}
              onChange={(e) => setPriority(e.target.value as ActionItemPriority)}
            >
              {Object.entries(PRIORITY_LABEL).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
      <ClaimField sessionId={sessionId} value={claimDefinitionId} onChange={setClaimDefinitionId} />
      <Field label="Mô tả">
        {(p) => (
          <Textarea
            {...p}
            maxLength={4000}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        )}
      </Field>
      <div className="flex gap-2">
        <Button type="submit" disabled={update.isPending || !title.trim()}>
          Lưu
        </Button>
        <Button type="button" variant="outline" onClick={onDone}>
          Huỷ
        </Button>
      </div>
      {update.error && <ProblemNotice flash error={update.error} messages={TRI_MESSAGES} />}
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
          variant="destructive"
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
      {review.error && <ProblemNotice flash error={review.error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/**
 * Mục cần xử lý của một quyết định (FR-TRI-07, 11, 12). Nháp: thêm / sửa / xoá. Đã công bố: người duyệt
 * xác minh hoặc từ chối phản hồi đã gửi. Việc trả lời là của sinh viên, ở SCR-58.
 */
export function ActionItems({ decision, sessionId }: { decision: Decision; sessionId: number }) {
  const remove = useDeleteActionItem();
  const download = useDownloadResponseArtifact();
  const [editing, setEditing] = useState<number | null>(null);
  const draft = decision.status === 'Draft';
  const published = decision.status === 'Published';
  return (
    <section className="space-y-3">
      <h3 className="text-sm font-medium">Mục cần xử lý ({decision.actionItems.length})</h3>
      {decision.actionItems.length === 0 && (
        <p className="text-muted-foreground text-sm">Chưa có mục nào.</p>
      )}
      <ul
        className="record-scroll divide-border divide-y"
        aria-label="Danh sách việc cần làm"
        tabIndex={0}
      >
        {decision.actionItems.map((item) => (
          <li key={item.id} className="space-y-2 py-2.5 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-medium">{item.code}</span>
              <StatusTag tone={item.priority === 'Mandatory' ? 'warning' : 'neutral'}>
                {PRIORITY_LABEL[item.priority]}
              </StatusTag>
              {item.claimCode && <StatusTag>{item.claimCode}</StatusTag>}
              {published && <StatusTag tone={statusTone(item.status)}>{ACTION_STATUS_LABEL[item.status]}</StatusTag>}
              {item.dueAt && (
                <span className="text-muted-foreground">hạn {formatShortDateTime(item.dueAt)}</span>
              )}
              {draft && editing !== item.id && (
                <span className="ml-auto flex gap-2">
                  <Button
                    variant="outline"
                    className="h-8 px-2"
                    onClick={() => setEditing(item.id)}
                  >
                    Sửa
                  </Button>
                  <HoldButton
                    variant="destructive"
                    className="h-8 px-2"
                    disabled={remove.isPending}
                    onConfirm={() => remove.mutate(item.id)}
                  >
                    Giữ để xoá
                    <span className="sr-only"> {item.code}</span>
                  </HoldButton>
                </span>
              )}
            </div>
            {draft && editing === item.id ? (
              <EditForm item={item} sessionId={sessionId} onDone={() => setEditing(null)} />
            ) : (
              <>
                <div>{item.title}</div>
                {item.description && (
                  <p className="text-muted-foreground whitespace-pre-wrap">{item.description}</p>
                )}
              </>
            )}
            {item.response && (
              <p className="bg-muted/50 rounded-md p-2">Phản hồi: {item.response}</p>
            )}
            {item.responseArtifactId && (
              <Button
                variant="outline"
                className="h-8 px-2"
                disabled={download.isPending}
                onClick={() => download.mutate(item.id)}
              >
                Tải minh chứng đính kèm
              </Button>
            )}
            {item.verificationNote && (
              <p className="text-muted-foreground">Nhận xét: {item.verificationNote}</p>
            )}
            {published && item.status === 'Submitted' && <ReviewControls item={item} />}
          </li>
        ))}
      </ul>
      {remove.error && <ProblemNotice flash error={remove.error} messages={TRI_MESSAGES} />}
      {download.error && <ProblemNotice flash error={download.error} messages={TRI_MESSAGES} />}
      {draft && <AddForm decisionId={decision.id} sessionId={sessionId} />}
    </section>
  );
}
