import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatDate, formatShortDateTime } from '@/lib/format';

import { useImports, useRounds, useTeams, useTerms } from '../api/acd-api';
import {
  IMPORT_STATUS_LABEL,
  MILESTONE_TYPE_LABEL,
  ROUND_STATUS_LABEL,
  TERM_STATUS_LABEL,
} from '../labels';
import type { ImportBatch, TeamListItem, Term } from '../types';

// Panel của dashboard Program Manager (SCR-03). Mọi panel nói về CÙNG một kỳ: kỳ đang diễn ra,
// không có thì kỳ mới nhất — đúng mặc định của ô chọn kỳ ở các màn PM (`useSelectedTerm`).

const IMPORT_KIND: Record<ImportBatch['importType'], string> = {
  LecturerList: 'Giảng viên',
  TeamList: 'Nhóm và sinh viên',
};

function useWorkingTerm() {
  const terms = useTerms();
  const list = terms.data ?? [];
  const term = list.find((t) => t.status === 'Active') ?? list[0];
  return { terms, term };
}

const withTerm = (path: string, term: Term) => `${path}?term=${term.id}`;

/** Ba trạng thái chung của panel theo kỳ: lỗi / đang tải, chưa có kỳ nào, có kỳ. */
function ForWorkingTerm({ children }: { children: (term: Term) => ReactNode }) {
  const { terms, term } = useWorkingTerm();
  return (
    <Loaded query={terms} rows={4}>
      {() =>
        term ? (
          children(term)
        ) : (
          <div className="space-y-4">
            <Note>Chưa có kỳ nào. Tạo kỳ đầu tiên rồi import giảng viên và nhóm.</Note>
            <PanelLink to={ROUTES.pmTerms}>Mở Kỳ học & OGA</PanelLink>
          </div>
        )
      }
    </Loaded>
  );
}

/** FR-ACD-01 · Kỳ đang làm việc. */
export function WorkingTermPanel() {
  return (
    <ForWorkingTerm>
      {(t) => (
        <div className="space-y-4">
          <dl className="border-border border-t">
            <Row label="Kỳ">
              <span className="flex flex-wrap items-center gap-2">
                <span>
                  <span className="figures font-semibold">{t.code}</span> · {t.name}
                </span>
                <StatusTag tone={t.status === 'Active' ? 'strong' : 'neutral'}>
                  {TERM_STATUS_LABEL[t.status]}
                </StatusTag>
              </span>
            </Row>
            <Row label="Thời gian">
              <span className="figures">
                {formatDate(t.startDate)} – {formatDate(t.endDate)}
              </span>
            </Row>
            <Row label="Hạn chốt baseline">
              {t.baselineDeadline ? (
                <span className="figures">{formatShortDateTime(t.baselineDeadline)}</span>
              ) : (
                <Missing>Chưa đặt</Missing>
              )}
            </Row>
            <Row label="Nhóm · mốc">
              <span className="figures">
                {formatCount(t.teamCount)} nhóm · {formatCount(t.roundCount)} mốc
              </span>
            </Row>
            <Row label="Đánh giá bằng AI">{t.aiEnabled ? 'Bật' : 'Tắt'}</Row>
          </dl>
          <PanelLink to={withTerm(ROUTES.pmTerms, t)}>Mở Kỳ học & OGA</PanelLink>
        </div>
      )}
    </ForWorkingTerm>
  );
}

function ChainOfTerm({ term }: { term: Term }) {
  const rounds = useRounds(term.id);
  return (
    <Loaded query={rounds} rows={5}>
      {(list) => (
        <div className="space-y-4">
          {list.length === 0 ? (
            <Note>
              Kỳ {term.code} chưa có mốc nào. Clone chuỗi mốc của kỳ trước, hoặc thêm từng mốc.
            </Note>
          ) : (
            <ol className="divide-border border-border divide-y border-y">
              {list.map((r) => (
                <li
                  key={r.id}
                  className="grid grid-cols-[2rem_minmax(0,1fr)_auto] items-center gap-x-3 py-2.5 text-sm"
                >
                  <span className="figures text-muted-foreground font-semibold">{r.sequence}</span>
                  <span className="min-w-0">
                    <Link
                      to={ROUTES.pmMilestone(r.id)}
                      className="font-medium underline-offset-2 hover:underline"
                    >
                      {r.name}
                    </Link>
                    <span className="text-muted-foreground block truncate text-xs">
                      {MILESTONE_TYPE_LABEL[r.milestoneType]}
                      {r.framework && (
                        <span className="figures">
                          {' '}
                          · {r.framework.code} v{r.framework.version}
                        </span>
                      )}
                    </span>
                  </span>
                  <StatusTag
                    tone={r.status === 'Draft' || r.status === 'Closed' ? 'neutral' : 'strong'}
                  >
                    {ROUND_STATUS_LABEL[r.status]}
                  </StatusTag>
                </li>
              ))}
            </ol>
          )}
          <PanelLink to={withTerm(ROUTES.pmMilestones, term)}>Mở Chuỗi mốc</PanelLink>
        </div>
      )}
    </Loaded>
  );
}

/** FR-ACD-04, 08 · Chuỗi mốc của kỳ và mốc nào đang ở bước nào của vòng đời. */
export function MilestoneChainPanel() {
  return <ForWorkingTerm>{(t) => <ChainOfTerm term={t} />}</ForWorkingTerm>;
}

const GAP_SAMPLE = 6;

function GapRow({ label, query }: { label: string; query: ReturnType<typeof useTeams> }) {
  return (
    <div className="border-border border-b py-2.5">
      <Loaded query={query} rows={1}>
        {({ items, pagination }) => (
          <div className="grid gap-x-4 gap-y-1 text-sm sm:grid-cols-[10rem_minmax(0,1fr)]">
            <span className="text-muted-foreground">{label}</span>
            {pagination.totalItems === 0 ? (
              <span>Không có</span>
            ) : (
              <span className="min-w-0">
                <span className="figures font-semibold">{formatCount(pagination.totalItems)}</span>{' '}
                nhóm:{' '}
                {items.map((t: TeamListItem, i) => (
                  <span key={t.id}>
                    {i > 0 && ', '}
                    <Link
                      to={ROUTES.pmTeam(t.id)}
                      className="figures underline-offset-2 hover:underline"
                    >
                      {t.projectCode}
                    </Link>
                  </span>
                ))}
                {pagination.totalItems > items.length && (
                  <span className="text-muted-foreground">
                    {' '}
                    và {pagination.totalItems - items.length} nhóm khác
                  </span>
                )}
              </span>
            )}
          </div>
        )}
      </Loaded>
    </div>
  );
}

function GapsOfTerm({ term }: { term: Term }) {
  const noLeader = useTeams(term.id, { missingLeader: true, page: 1, pageSize: GAP_SAMPLE });
  const noSupervisor = useTeams(term.id, {
    missingSupervisor: true,
    page: 1,
    pageSize: GAP_SAMPLE,
  });
  return (
    <div className="space-y-4">
      <div className="border-border border-t">
        <GapRow label="Chưa có leader" query={noLeader} />
        <GapRow label="Chưa có GVHD" query={noSupervisor} />
      </div>
      <p className="text-muted-foreground text-xs">
        Nhóm thiếu leader không nộp được phiếu; nhóm thiếu GVHD không ai duyệt phiếu. Sửa trước khi
        mốc đầu tiên rời trạng thái Nháp — sau đó thành phần nhóm bị khoá.
      </p>
      <PanelLink to={withTerm(ROUTES.pmTeams, term)}>Mở Nhóm</PanelLink>
    </div>
  );
}

/** FR-ACD-03 · Nhóm còn thiếu leader hoặc GVHD trong kỳ. */
export function TeamGapsPanel() {
  return <ForWorkingTerm>{(t) => <GapsOfTerm term={t} />}</ForWorkingTerm>;
}

function ImportsOfTerm({ term }: { term: Term }) {
  const imports = useImports(term.id);
  return (
    <Loaded query={imports} rows={4}>
      {(list) => {
        const recent = [...list]
          .sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt))
          .slice(0, 5);
        return (
          <div className="space-y-4">
            {recent.length === 0 ? (
              <Note>
                Kỳ {term.code} chưa có lần import nào. Import giảng viên trước, rồi nhóm và sinh
                viên.
              </Note>
            ) : (
              <ul className="divide-border border-border divide-y border-y">
                {recent.map((b) => (
                  <li
                    key={b.id}
                    className="grid gap-x-4 gap-y-1 py-2.5 text-sm sm:grid-cols-[minmax(0,1fr)_auto] sm:items-center"
                  >
                    <span className="min-w-0">
                      <span className="block truncate font-medium" title={b.fileName}>
                        {b.fileName}
                      </span>
                      <span className="text-muted-foreground text-xs">
                        {IMPORT_KIND[b.importType]} ·{' '}
                        <span className="figures">{formatShortDateTime(b.createdAt)}</span> ·{' '}
                        <span className="figures">
                          {formatCount(b.succeededRows)}/{formatCount(b.totalRows)}
                        </span>{' '}
                        dòng
                        {b.failedRows > 0 && (
                          <>
                            {' '}
                            · <span className="figures">{formatCount(b.failedRows)}</span> dòng lỗi
                          </>
                        )}
                      </span>
                    </span>
                    <span className="justify-self-start">
                      <StatusTag tone={b.status === 'Failed' ? 'alert' : 'neutral'}>
                        {IMPORT_STATUS_LABEL[b.status]}
                      </StatusTag>
                    </span>
                  </li>
                ))}
              </ul>
            )}
            <PanelLink to={withTerm(ROUTES.pmImports, term)}>Mở Import</PanelLink>
          </div>
        );
      }}
    </Loaded>
  );
}

/** FR-ACD-02, 06 · Năm lần import gần nhất của kỳ. */
export function RecentImportsPanel() {
  return <ForWorkingTerm>{(t) => <ImportsOfTerm term={t} />}</ForWorkingTerm>;
}
