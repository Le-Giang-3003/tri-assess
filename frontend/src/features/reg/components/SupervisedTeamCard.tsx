import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { StatusTag } from '@/components/common/DataList';
import { ROUTES } from '@/constants/routes';
import { useRounds, useTeam } from '@/features/acd/api/acd-api';
import { useSubmission } from '@/features/evd/api/evd-api';
import { SUBMISSION_STATUS_LABEL } from '@/features/evd/labels';
import { useInternalJudgments } from '@/features/obs/api/obs-api';
import { formatCount } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import type { Me } from '@/types/auth';

import { useRegistrationVersions, useTraceability } from '../api/reg-api';
import { VERSION_STATUS_LABEL } from '../labels';

function Tile({
  to,
  title,
  value,
  note,
}: {
  to: string;
  title: string;
  value: ReactNode;
  note: ReactNode;
}) {
  return (
    <Link to={to} className="lift border-border hover:border-primary block rounded-lg border p-3">
      <span className="text-muted-foreground block text-xs">{title}</span>
      <span className="figures block text-lg font-semibold">{value}</span>
      <span className="text-muted-foreground block text-xs">{note}</span>
    </Link>
  );
}

/** Tóm tắt một nhóm hướng dẫn: nhìn thẻ là biết nhóm đang tới đâu, bấm ô nào mở phần đó. */
export function SupervisedTeamCard({
  team,
}: {
  team: Me['assignments']['supervisedTeams'][number];
}) {
  const id = team.teamId;
  const detail = useTeam(id);
  const versions = useRegistrationVersions(id);
  const matrix = useTraceability(id);
  const rounds = useRounds(team.termId);
  // Cùng luật với Trang chủ: mốc chưa đóng đầu tiên của kỳ.
  const sorted = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  const round = sorted.find((r) => r.status !== 'Closed') ?? sorted[0];
  const submission = useSubmission(round?.id, id);
  const judgments = useInternalJudgments(round?.id, id);

  const latest = [...(versions.data ?? [])].sort((a, b) => b.sequence - a.sequence)[0];
  const s = matrix.data?.summary;
  const sub = submission.data;
  const claims = judgments.data?.claims ?? [];
  const filled = claims.filter((c) => c.status !== null).length;
  const missing = sub?.missingRequiredTags.length ?? 0;

  return (
    <li className="border-border bg-card space-y-3 rounded-xl border p-4">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="figures text-lg font-semibold">
          <Link to={ROUTES.supRegistration(id)} className="hover:text-primary hover:underline">
            {team.projectCode}
          </Link>
        </h2>
        <span className="text-muted-foreground text-sm">
          {detail.data?.nameVi ?? detail.data?.nameEn}
        </span>
        <StatusTag>{team.isPrimary ? 'GVHD chính' : 'GVHD phụ'}</StatusTag>
      </div>
      {detail.data && (
        <p className="text-sm">
          {formatCount(detail.data.members.length)} sinh viên:{' '}
          {detail.data.members
            .map((m) => (m.isLeader ? `${m.fullName} (trưởng nhóm)` : m.fullName))
            .join(', ')}
        </p>
      )}
      <div className="grid grid-cols-2 gap-2 lg:grid-cols-4">
        <Tile
          to={ROUTES.supRegistration(id)}
          title="Phiếu đăng ký"
          value={latest ? `v${latest.versionLabel}` : '—'}
          note={latest ? VERSION_STATUS_LABEL[latest.status] : 'chưa có'}
        />
        <Tile
          to={ROUTES.supDeclarations(id)}
          title="Use case & demo"
          value={s ? `${formatCount(s.completedUseCaseCount)}/${formatCount(s.useCaseCount)}` : '—'}
          note="use case hoàn thành"
        />
        <Tile
          to={ROUTES.supEvidence(id)}
          title="Minh chứng"
          value={
            sub
              ? `${formatCount(sub.requiredTags.length - missing)}/${formatCount(sub.requiredTags.length)}`
              : '—'
          }
          note={
            sub ? (
              <StatusTag tone={statusTone(sub.status)}>
                {SUBMISSION_STATUS_LABEL[sub.status]}
              </StatusTag>
            ) : (
              'chưa có'
            )
          }
        />
        <Tile
          to={ROUTES.supInternal(id)}
          title="Đánh giá Internal"
          value={claims.length ? `${formatCount(filled)}/${formatCount(claims.length)}` : '—'}
          note="ô đã ghi"
        />
      </div>
      {s && s.featuresWithoutCompletedUseCase > 0 && (
        <p className="text-status-warning text-sm">
          Cần để ý: {formatCount(s.featuresWithoutCompletedUseCase)}/
          {formatCount(s.inScopeFeatureCount)} tính năng chưa có use case hoàn thành ·{' '}
          <Link to={ROUTES.supTraceability(id)} className="underline">
            Xem truy vết
          </Link>
        </p>
      )}
    </li>
  );
}
