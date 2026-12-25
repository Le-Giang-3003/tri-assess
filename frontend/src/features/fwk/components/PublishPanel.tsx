import { useQueryClient } from '@tanstack/react-query';
import { CircleCheck, Upload } from 'lucide-react';
import { Link } from 'react-router';

import { Missing, Row, StatusTag } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';

import { usePublishFramework, usePublishPreflight } from '../api/fwk-api';
import { FWK_MESSAGES } from '../labels';
import type { Blocker, Framework } from '../types';

function BlockerList({ blockers }: { blockers: Blocker[] }) {
  return (
    <ul
      className="record-scroll divide-border border-border divide-y border-y"
      aria-label="Điều kiện công bố chưa đạt"
      tabIndex={0}
    >
      {blockers.map((b, i) => (
        <li
          key={`${b.key}-${b.claimCode ?? ''}-${i}`}
          className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-3 py-2 text-sm"
        >
          <span>
            <StatusTag tone="alert">Chặn</StatusTag>
          </span>
          <span className="min-w-0">
            {b.claimCode && (
              <>
                <Link
                  to={{ search: `?claim=${encodeURIComponent(b.claimCode)}` }}
                  onClick={() =>
                    document
                      .getElementById(`claim-${b.claimCode}`)
                      ?.scrollIntoView({ block: 'start', behavior: 'smooth' })
                  }
                  className="figures font-medium underline underline-offset-2 hover:no-underline"
                >
                  {b.claimCode}
                </Link>{' '}
              </>
            )}
            {b.message}
          </span>
        </li>
      ))}
    </ul>
  );
}

/**
 * Publish — FR-FWK-04. Preflight chạy ngay trên màn soạn và tự làm mới sau mỗi lần ghi, nên danh
 * sách việc còn thiếu luôn đúng mà không phải bấm Publish rồi mới biết. Publish là cửa một chiều
 * (BR-21) và là hành động mực đặc duy nhất của màn.
 */
export function PublishPanel({ framework }: { framework: Framework }) {
  const draft = framework.status === 'Draft';
  const preflight = usePublishPreflight(framework.id, draft);
  const publish = usePublishFramework(framework.id);
  const queryClient = useQueryClient();

  if (!draft) {
    return (
      <dl className="border-border border-t">
        <Row label="Trạng thái">
          {framework.status === 'Published' ? 'Đã publish — chỉ đọc' : 'Đã lưu trữ — chỉ đọc'}
        </Row>
        <Row label="Publish lúc">
          {framework.publishedAt ? (
            <span className="figures">{formatDateTime(framework.publishedAt)}</span>
          ) : (
            <Missing />
          )}
        </Row>
        <Row label="Người publish">{framework.publishedByName ?? <Missing />}</Row>
      </dl>
    );
  }

  const rejected =
    publish.error instanceof ApiError && Array.isArray(publish.error.problem.blockers)
      ? (publish.error.problem.blockers as Blocker[])
      : null;

  return (
    <Loaded query={preflight} rows={4} messages={FWK_MESSAGES}>
      {(p) => (
        <div className="space-y-4">
          {p.canPublish ? (
            <p className="flex items-center gap-2 text-sm">
              <CircleCheck className="size-4 shrink-0" aria-hidden="true" />
              Đủ điều kiện publish.
            </p>
          ) : (
            <>
              <p className="text-sm">
                Còn <span className="figures font-semibold">{p.blockers.length}</span> việc phải
                xong trước khi publish:
              </p>
              <BlockerList blockers={p.blockers} />
            </>
          )}
          <InlineConfirm
            variant="default"
            label={
              <>
                <Upload aria-hidden="true" />
                Publish {framework.code} v{framework.version}
              </>
            }
            confirmLabel="Publish"
            disabled={!p.canPublish}
            consequence={
              <>
                Sau khi publish, khung là <span className="font-medium">chỉ đọc vĩnh viễn</span> và
                gán được cho mốc. Muốn đổi tiêu chí phải tạo phiên bản mới.
              </>
            }
            pending={publish.isPending}
            onConfirm={() =>
              publish.mutateAsync().catch((error: unknown) => {
                if (error instanceof ApiError && error.code === 'FRAMEWORK_ALREADY_PUBLISHED') {
                  void queryClient.invalidateQueries({ queryKey: ['fwk'] });
                }
                throw error;
              })
            }
            className="w-full justify-center"
          />
          {publish.error && (
            <div className="space-y-3">
              <ProblemNotice flash error={publish.error} messages={FWK_MESSAGES} />
              {rejected && <BlockerList blockers={rejected} />}
            </div>
          )}
        </div>
      )}
    </Loaded>
  );
}
