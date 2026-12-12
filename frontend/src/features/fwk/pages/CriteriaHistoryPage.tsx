import type { ReactNode } from 'react';
import { Link, useParams, useSearchParams } from 'react-router';

import { ClientPaged } from '@/components/common/ClientPaged';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { formatShortDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';

import {
  useFramework,
  useFrameworkDiff,
  useFrameworkHistory,
  useFrameworkUsages,
} from '../api/fwk-api';
import { FrameworkStatusTag } from '../components/FrameworkStatusTag';
import {
  diffFieldLabel,
  FRAMEWORK_MILESTONE_TYPE_LABEL,
  FWK_MESSAGES,
  ROUND_STATUS_LABEL,
  SCOPE_LABEL,
  VALUE_TYPE_LABEL,
} from '../labels';
import type { ClaimSummary, FieldChange, Framework, HistoryVersion } from '../types';

/** Chuỗi phiên bản như thang vòng đời: tới phiên bản đang xem là vạch mực, sau đó là kẻ tóc. */
function Versions({
  versions,
  current,
  canEdit,
}: {
  versions: HistoryVersion[];
  current: Framework;
  canEdit: boolean;
}) {
  const versionOf = (id: number | null) => versions.find((v) => v.id === id)?.version;
  return (
    <ol aria-label="Các phiên bản" className="record-scroll space-y-1" tabIndex={0}>
      {versions.map((v) => {
        const here = v.id === current.id;
        const superseded = versionOf(v.supersedesFrameworkId);
        return (
          <li
            key={v.id}
            aria-current={here ? 'page' : undefined}
            className={cn(
              'border-border rounded-md border p-3 text-sm break-words',
              here && 'bg-accent',
            )}
          >
            <p className="flex flex-wrap items-center gap-x-2 gap-y-1">
              {here ? (
                <span className="figures font-semibold">v{v.version}</span>
              ) : (
                <Link
                  to={ROUTES.frameworkHistory(v.id)}
                  className="figures font-medium underline-offset-2 hover:underline"
                >
                  v{v.version}
                </Link>
              )}
              <FrameworkStatusTag status={v.status} />
              {here && <span className="text-muted-foreground text-xs">đang xem</span>}
            </p>
            <p className={cn('mt-0.5', here && 'font-medium')}>{v.name}</p>
            <p className="text-muted-foreground mt-0.5 text-xs">
              {v.publishedAt ? (
                <>
                  Publish <span className="figures">{formatShortDateTime(v.publishedAt)}</span>
                  {v.publishedByName && <> bởi {v.publishedByName}</>}
                </>
              ) : (
                'Chưa publish'
              )}{' '}
              · <span className="figures">{v.claimCount}</span> nhận định ·{' '}
              <span className="figures">{v.usedByRoundCount}</span> mốc dùng
              {superseded !== undefined && (
                <>
                  {' '}
                  · thay thế <span className="figures">v{superseded}</span>
                </>
              )}
            </p>
            {canEdit && (
              <Link
                to={ROUTES.pmFramework(v.id)}
                className="mt-1 inline-block text-xs underline underline-offset-2 hover:no-underline"
              >
                {v.status === 'Draft' ? 'Mở màn soạn' : 'Xem ở màn soạn'}
              </Link>
            )}
          </li>
        );
      })}
    </ol>
  );
}

function Value({ value }: { value: string | null }) {
  return value === null ? (
    <Missing>chưa có</Missing>
  ) : (
    <span className="figures break-words">{value}</span>
  );
}

function FieldName({ field }: { field: string }) {
  const label = diffFieldLabel(field);
  return label ? <span title={field}>{label}</span> : <span className="figures">{field}</span>;
}

/** Bảng *Cột · Cũ · Mới* của một nhóm thay đổi. */
function ChangeTable({ changes, caption }: { changes: FieldChange[]; caption: string }) {
  return (
    <table className="ledger">
      <caption className="sr-only">{caption}</caption>
      <thead>
        <tr className="border-border text-muted-foreground border-b text-left text-xs">
          <th scope="col" className="w-[38%]">
            Cột
          </th>
          <th scope="col">Cũ</th>
          <th scope="col">Mới</th>
        </tr>
      </thead>
      <tbody>
        {changes.map((c) => (
          <tr key={c.field} className="border-border border-b align-top">
            <td>
              <FieldName field={c.field} />
            </td>
            <td className="max-w-0">
              <Value value={c.from} />
            </td>
            <td className="max-w-0">
              <Value value={c.to} />
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

function Group({ title, count, children }: { title: string; count: number; children: ReactNode }) {
  return (
    <div className="space-y-2">
      <h3 className="text-sm font-medium">
        {title} <span className="figures text-muted-foreground font-normal">· {count}</span>
      </h3>
      {children}
    </div>
  );
}

function ClaimList({ claims }: { claims: ClaimSummary[] }) {
  return (
    <ul
      className="record-scroll divide-border border-border divide-y border-y"
      aria-label="Danh sách nhận định"
      tabIndex={0}
    >
      {claims.map((c) => (
        <li key={c.code} className="grid gap-x-3 py-2 text-sm sm:grid-cols-[5rem_minmax(0,1fr)]">
          <span className="figures font-semibold">{c.code}</span>
          <span className="min-w-0">
            {c.title}
            <span className="text-muted-foreground block text-xs">
              {VALUE_TYPE_LABEL[c.valueType]} · đánh giá ở {SCOPE_LABEL[c.scope].toLowerCase()}
            </span>
          </span>
        </li>
      ))}
    </ul>
  );
}

/** FR-FWK-07 · So hai phiên bản. Server luôn trả `from` là bản cũ hơn, chọn theo chiều nào cũng được. */
function Compare({ versions, current }: { versions: HistoryVersion[]; current: Framework }) {
  const [params, setParams] = useSearchParams();
  const at = versions.findIndex((v) => v.id === current.id);
  const fallback = (versions[at - 1] ?? versions[at + 1])?.id;
  const from = Number(params.get('from'));
  const to = Number(params.get('to'));
  const fromId = versions.some((v) => v.id === from) ? from : fallback;
  const toId = versions.some((v) => v.id === to) ? to : current.id;
  const diff = useFrameworkDiff(toId, fromId);

  if (versions.length < 2) {
    return <Note>Mã này mới có một phiên bản — chưa có gì để so.</Note>;
  }

  const pick = (key: 'from' | 'to', value: string) => {
    const next = new URLSearchParams(params);
    next.set(key, value);
    setParams(next, { replace: true });
  };
  const selector = (label: string, key: 'from' | 'to', value: number | undefined) => (
    <Field label={label}>
      {(a) => (
        <Select {...a} value={value ?? ''} onChange={(e) => pick(key, e.target.value)}>
          {versions.map((v) => (
            <option key={v.id} value={v.id}>
              v{v.version} · {v.status === 'Draft' ? 'Nháp' : v.name}
            </option>
          ))}
        </Select>
      )}
    </Field>
  );

  return (
    <div className="space-y-6">
      <div className="grid max-w-xl grid-cols-1 gap-3 sm:grid-cols-2">
        {selector('So từ', 'from', fromId)}
        {selector('Đến', 'to', toId)}
      </div>
      {fromId === toId ? (
        <Note>Chọn hai phiên bản khác nhau để so.</Note>
      ) : (
        <Loaded query={diff} rows={6} messages={FWK_MESSAGES}>
          {(d) => {
            const empty =
              d.addedClaims.length +
                d.removedClaims.length +
                d.changedClaims.length +
                d.frameworkChanges.length ===
              0;
            return (
              <div className="space-y-6">
                <p className="text-sm">
                  <span className="figures font-semibold">v{d.from.version}</span>
                  <span className="text-muted-foreground">
                    {' '}
                    (
                    {d.from.publishedAt
                      ? `publish ${formatShortDateTime(d.from.publishedAt)}`
                      : 'chưa publish'}
                    )
                  </span>{' '}
                  → <span className="figures font-semibold">v{d.to.version}</span>
                  <span className="text-muted-foreground">
                    {' '}
                    (
                    {d.to.publishedAt
                      ? `publish ${formatShortDateTime(d.to.publishedAt)}`
                      : 'chưa publish'}
                    )
                  </span>
                </p>
                {empty ? (
                  <p className="text-muted-foreground text-sm">
                    Hai phiên bản giống hệt nhau về tiêu chí.
                  </p>
                ) : (
                  <>
                    {d.addedClaims.length > 0 && (
                      <Group title="Thêm nhận định" count={d.addedClaims.length}>
                        <ClaimList claims={d.addedClaims} />
                      </Group>
                    )}
                    {d.removedClaims.length > 0 && (
                      <Group title="Bỏ nhận định" count={d.removedClaims.length}>
                        <ClaimList claims={d.removedClaims} />
                      </Group>
                    )}
                    {d.changedClaims.length > 0 && (
                      <Group title="Đổi nhận định" count={d.changedClaims.length}>
                        <ul
                          className="record-scroll space-y-5"
                          aria-label="Nhận định đã thay đổi"
                          tabIndex={0}
                        >
                          {d.changedClaims.map((c) => (
                            <li key={c.code} className="space-y-1.5">
                              <p className="text-sm">
                                <span className="figures font-semibold">{c.code}</span> {c.title}
                              </p>
                              <ChangeTable
                                changes={c.changes}
                                caption={`Thay đổi của nhận định ${c.code}`}
                              />
                            </li>
                          ))}
                        </ul>
                      </Group>
                    )}
                    {d.frameworkChanges.length > 0 && (
                      <Group
                        title="Thay đổi cấp khung & ma trận điểm"
                        count={d.frameworkChanges.length}
                      >
                        <ChangeTable
                          changes={d.frameworkChanges}
                          caption="Thay đổi cấp khung và ma trận điểm"
                        />
                      </Group>
                    )}
                  </>
                )}
              </div>
            );
          }}
        </Loaded>
      )}
    </div>
  );
}

function Usages({ frameworkId, canEdit }: { frameworkId: number; canEdit: boolean }) {
  const usages = useFrameworkUsages(frameworkId);
  return (
    <Loaded query={usages} rows={3} messages={FWK_MESSAGES}>
      {(u) => (
        <div className="space-y-4">
          {u.rounds.length === 0 ? (
            <p className="text-muted-foreground text-sm">Chưa mốc nào dùng phiên bản này.</p>
          ) : (
            <ul
              className="record-scroll divide-border border-border divide-y border-y"
              aria-label="Mốc sử dụng phiên bản"
              tabIndex={0}
            >
              {u.rounds.map((r) => (
                <li
                  key={r.roundId}
                  className="grid gap-x-3 py-2 text-sm sm:grid-cols-[5rem_minmax(0,1fr)_auto]"
                >
                  <span className="figures text-muted-foreground">
                    {r.termCode} · {r.sequence}
                  </span>
                  <span className="min-w-0">
                    {canEdit ? (
                      <Link
                        to={ROUTES.pmMilestone(r.roundId)}
                        className="font-medium underline-offset-2 hover:underline"
                      >
                        {r.name}
                      </Link>
                    ) : (
                      <span className="font-medium">{r.name}</span>
                    )}
                  </span>
                  <StatusTag tone={statusTone(r.status)}>
                    {ROUND_STATUS_LABEL[r.status] ?? r.status}
                  </StatusTag>
                </li>
              ))}
            </ul>
          )}
          {u.decisions.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              Chưa có quyết định nào dùng phiên bản này.
            </p>
          ) : (
            <div className="space-y-2">
              <p className="text-sm font-medium">Quyết định đã công bố</p>
              <ClientPaged items={u.decisions} initialPageSize={10}>
                {(rows) => (
                  <ul
                    className="record-scroll divide-border border-border divide-y border-y"
                    aria-label="Quyết định đã công bố"
                    tabIndex={0}
                  >
                    {rows.map((d) => (
                      <li
                        key={d.decisionId}
                        className="grid gap-x-3 py-2 text-sm sm:grid-cols-[minmax(0,1fr)_auto]"
                      >
                        <span className="figures font-medium">{d.teamProjectCode}</span>
                        <span className="text-muted-foreground text-xs">
                          v{d.frameworkVersion} · công bố {formatShortDateTime(d.publishedAt)}
                        </span>
                      </li>
                    ))}
                  </ul>
                )}
              </ClientPaged>
            </div>
          )}
        </div>
      )}
    </Loaded>
  );
}

function History({ framework, canEdit }: { framework: Framework; canEdit: boolean }) {
  const history = useFrameworkHistory(framework.code);
  return (
    <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
      <Section
        id="versions"
        title="Các phiên bản"
        aside={history.data ? `${history.data.versions.length} phiên bản` : undefined}
        className="xl:col-span-4"
      >
        <Loaded query={history} rows={5} messages={FWK_MESSAGES}>
          {(h) => <Versions versions={h.versions} current={framework} canEdit={canEdit} />}
        </Loaded>
      </Section>
      <div className="min-w-0 space-y-6 xl:col-span-8">
        <Section id="diff" title="So sánh hai phiên bản">
          <Loaded query={history} rows={4} messages={FWK_MESSAGES}>
            {(h) => <Compare versions={h.versions} current={framework} />}
          </Loaded>
        </Section>
        <Section id="usages" title="Đã dùng ở đâu" aside={`v${framework.version}`}>
          <Usages frameworkId={framework.id} canEdit={canEdit} />
        </Section>
      </div>
    </div>
  );
}

/** SCR-19 · Lịch sử tiêu chí — FR-FWK-07. Chỉ đọc; PM, GVHD và hội đồng cùng xem. */
export default function CriteriaHistoryPage() {
  const id = Number(useParams().id);
  const framework = useFramework(id);
  const canEdit = useSession((s) => s.session?.user.roles.includes('ProgramManager') ?? false);
  const f = framework.data;

  return (
    <Page
      className="fwk-workspace"
      back={
        canEdit
          ? { to: f ? ROUTES.pmFramework(f.id) : ROUTES.pmFrameworks, label: 'Soạn khung' }
          : undefined
      }
      title={
        f ? (
          <>
            Lịch sử tiêu chí · <span className="figures">{f.code}</span>
          </>
        ) : (
          'Lịch sử tiêu chí'
        )
      }
      description={
        <>
          Chỉ đọc. Mọi phiên bản của một mã khung, khác biệt giữa hai phiên bản, và mốc đã dùng từng
          phiên bản{f && <> · {FRAMEWORK_MILESTONE_TYPE_LABEL[f.milestoneType]}</>}.
        </>
      }
    >
      <Loaded query={framework} rows={8} messages={FWK_MESSAGES}>
        {(fw) => <History key={fw.id} framework={fw} canEdit={canEdit} />}
      </Loaded>
    </Page>
  );
}
