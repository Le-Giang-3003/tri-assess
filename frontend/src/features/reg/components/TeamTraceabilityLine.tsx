import { RetryButton } from '@/components/common/ProblemNotice';
import { formatCount } from '@/lib/format';

import { useTraceability } from '../api/reg-api';

/** Một dòng tóm tắt truy vết của nhóm — mỗi nhóm một query, danh sách GVHD thường dưới 10 nhóm. */
export function TeamTraceabilityLine({ teamId }: { teamId: number }) {
  const m = useTraceability(teamId);
  if (m.error) {
    return (
      <span className="text-muted-foreground text-xs">
        Không đọc được ma trận truy vết ·{' '}
        <RetryButton what="ma trận truy vết" onRetry={() => void m.refetch()} />
      </span>
    );
  }
  if (!m.data) return <span className="text-muted-foreground text-xs">Đang tính…</span>;
  const s = m.data.summary;
  return (
    <span className="figures text-xs">
      {/* Không có tính năng thì "mọi tính năng đã chứng minh" đúng về logic nhưng sai về nghĩa. */}
      {s.inScopeFeatureCount === 0 ? (
        <>Chưa có tính năng nào trong phạm vi</>
      ) : s.featuresWithoutCompletedUseCase > 0 ? (
        <>
          {formatCount(s.featuresWithoutCompletedUseCase)} / {formatCount(s.inScopeFeatureCount)}{' '}
          tính năng chưa có use case hoàn thành
        </>
      ) : (
        <>Mọi tính năng đã có use case hoàn thành</>
      )}
      <span className="text-muted-foreground">
        {' '}
        · {formatCount(s.useCaseCount)} use case · {formatCount(s.frozenWorkflowCount)}/
        {formatCount(s.workflowCount)} workflow chốt
      </span>
      {m.data.baselineVersionLabel
        ? ` · baseline v${m.data.baselineVersionLabel}`
        : ' · chưa baseline'}
    </span>
  );
}
