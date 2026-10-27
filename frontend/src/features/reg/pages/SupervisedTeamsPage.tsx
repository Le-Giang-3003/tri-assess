import { Link } from 'react-router';

import { StatusTag } from '@/components/common/DataList';
import { Page, Skeleton } from '@/components/common/Page';
import { ROUTES } from '@/constants/routes';
import { useMe } from '@/features/auth/api/auth-api';
import { formatCount } from '@/lib/format';

import { useTraceability } from '../api/reg-api';

/** Một dòng tóm tắt truy vết của nhóm — mỗi nhóm một query, danh sách GVHD thường dưới 10 nhóm. */
function TeamSummary({ teamId }: { teamId: number }) {
  const m = useTraceability(teamId);
  if (m.isPending) return <span className="text-muted-foreground text-xs">Đang tính…</span>;
  if (!m.data) return <span className="text-muted-foreground text-xs">Không đọc được ma trận</span>;
  const s = m.data.summary;
  return (
    <span className="figures text-xs">
      {s.featuresWithoutCompletedUseCase > 0 ? (
        <>
          {formatCount(s.featuresWithoutCompletedUseCase)} / {formatCount(s.inScopeFeatureCount)}{' '}
          tính năng chưa chứng minh
        </>
      ) : (
        <>Mọi tính năng đã có use case hoàn thành</>
      )}
      <span className="text-muted-foreground">
        {' '}
        · {s.useCaseCount} use case · {s.frozenWorkflowCount}/{s.workflowCount} workflow chốt
      </span>
      {m.data.baselineVersionLabel
        ? ` · baseline v${m.data.baselineVersionLabel}`
        : ' · chưa baseline'}
    </span>
  );
}

/** SCR-32 · Nhóm hướng dẫn — từ `assignments.supervisedTeams` của `/auth/me`. */
export default function SupervisedTeamsPage() {
  const me = useMe();
  const teams = me.data?.assignments.supervisedTeams ?? [];

  return (
    <Page
      title="Nhóm hướng dẫn"
      description="Nhóm bạn là GVHD. Mở một nhóm để duyệt phiếu, xác nhận use case, chốt demo workflow."
    >
      {me.isPending ? (
        <Skeleton rows={4} />
      ) : teams.length === 0 ? (
        <p className="text-muted-foreground border-border border-t py-6 text-sm">
          Bạn chưa được phân công hướng dẫn nhóm nào. Program Manager phân công ở màn Nhóm.
        </p>
      ) : (
        <ul className="divide-border border-border divide-y border-y">
          {[...teams]
            .sort((a, b) => b.termId - a.termId || a.projectCode.localeCompare(b.projectCode))
            .map((t) => (
              <li
                key={t.teamId}
                className="grid gap-x-6 gap-y-2 py-3 md:grid-cols-[12rem_minmax(0,1fr)_auto] md:items-center"
              >
                <div className="flex items-center gap-2">
                  <Link
                    to={ROUTES.supRegistration(t.teamId)}
                    className="figures font-semibold underline-offset-4 hover:underline"
                  >
                    {t.projectCode}
                  </Link>
                  {t.isPrimary ? (
                    <StatusTag>GVHD chính</StatusTag>
                  ) : (
                    <StatusTag>GVHD phụ</StatusTag>
                  )}
                </div>
                <TeamSummary teamId={t.teamId} />
                <div className="flex flex-wrap gap-x-4 gap-y-1 text-sm">
                  <Link
                    to={ROUTES.supRegistration(t.teamId)}
                    className="underline-offset-4 hover:underline"
                  >
                    Phiếu
                  </Link>
                  <Link
                    to={ROUTES.supDeclarations(t.teamId)}
                    className="underline-offset-4 hover:underline"
                  >
                    Use case & demo
                  </Link>
                  <Link
                    to={ROUTES.supTraceability(t.teamId)}
                    className="underline-offset-4 hover:underline"
                  >
                    Truy vết
                  </Link>
                </div>
              </li>
            ))}
        </ul>
      )}
    </Page>
  );
}
