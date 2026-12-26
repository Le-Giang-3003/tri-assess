import { Plus, Search } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';

import { StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { MAX_SUPERVISORS_PER_TEAM } from '@/constants/limits';
import { ROUTES } from '@/constants/routes';
import { formatCount } from '@/lib/format';
import { parsePageSize } from '@/lib/pagination';
import { formText } from '@/lib/utils';

import { type TeamQuery, useCreateTeam, useTeams } from '../api/acd-api';
import { CompositionEditor, type CompositionRow } from '../components/CompositionEditor';
import { TermPicker } from '../components/TermPicker';
import { validRows } from '../composition';
import { useSelectedTerm } from '../hooks/useSelectedTerm';
import { TEAM_MESSAGES, TEAM_STATUS_LABEL } from '../labels';
import type { TeamStatus } from '../types';

const STATUSES: TeamStatus[] = ['Active', 'Suspended', 'Completed'];

function CreateTeam({ termId, onCancel }: { termId: number; onCancel: () => void }) {
  const create = useCreateTeam(termId);
  const navigate = useNavigate();
  const [members, setMembers] = useState<CompositionRow[]>([]);
  const [supervisors, setSupervisors] = useState<CompositionRow[]>([]);
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const text = (k: string) => formText(f, k) || undefined;
    void create
      .mutateAsync({
        projectCode: text('projectCode'),
        nameEn: text('nameEn'),
        nameVi: text('nameVi'),
        description: text('description'),
        members: validRows(members).map((r) => ({ studentId: r.id, isLeader: r.flag })),
        supervisors: validRows(supervisors).map((r) => ({ lecturerId: r.id, isPrimary: r.flag })),
      })
      .then(
        (t) => navigate(ROUTES.pmTeam(t.id)),
        () => undefined,
      );
  };
  return (
    <form
      onSubmit={submit}
      className="border-border mb-10 max-w-3xl space-y-4 rounded-md border p-4"
    >
      <p className="text-sm font-medium">
        Nhóm mới — thường đến từ import; tạo tay khi cần bổ sung một nhóm.
      </p>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label="Mã đề tài">
          {(a) => (
            <Input
              {...a}
              name="projectCode"
              required
              maxLength={20}
              className="figures h-9 uppercase"
            />
          )}
        </Field>
        <Field label="Tên tiếng Anh">
          {(a) => <Input {...a} name="nameEn" required maxLength={300} className="h-9" />}
        </Field>
        <Field label="Tên tiếng Việt" className="sm:col-span-2">
          {(a) => <Input {...a} name="nameVi" maxLength={300} className="h-9" />}
        </Field>
        <Field label="Mô tả đề tài" className="sm:col-span-2">
          {(a) => <Textarea {...a} name="description" />}
        </Field>
      </div>
      <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
        <CompositionEditor
          kind="Student"
          legend="Thành viên"
          flagLabel="Leader"
          rows={members}
          onChange={setMembers}
        />
        <CompositionEditor
          kind="Lecturer"
          legend={`GVHD (tối đa ${MAX_SUPERVISORS_PER_TEAM})`}
          flagLabel="GVHD chính"
          rows={supervisors}
          onChange={setSupervisors}
          max={MAX_SUPERVISORS_PER_TEAM}
        />
      </div>
      {create.error && <ProblemNotice flash error={create.error} messages={TEAM_MESSAGES} />}
      <div className="flex gap-2">
        <Button variant="create" type="submit" disabled={create.isPending || validRows(members).length === 0}>
          Tạo nhóm
        </Button>
        <Button type="button" variant="outline" onClick={onCancel}>
          Huỷ
        </Button>
      </div>
    </form>
  );
}

/** SCR-21 · Nhóm của kỳ — FR-ACD-03. Nhóm thiếu leader hay thiếu GVHD là lỗi dữ liệu PM cần sửa. */
export default function TeamsPage() {
  const { terms, term, setTerm } = useSelectedTerm();
  const [params, setParams] = useSearchParams();
  const [creating, setCreating] = useState(false);
  const page = Number(params.get('page'));
  const query: TeamQuery = {
    q: params.get('q') || undefined,
    status: STATUSES.find((value) => value === params.get('status')),
    missingLeader: params.get('missingLeader') === 'true' || undefined,
    missingSupervisor: params.get('missingSupervisor') === 'true' || undefined,
    page: Number.isSafeInteger(page) && page > 0 ? page : 1,
    pageSize: parsePageSize(params.get('pageSize')),
  };
  const teams = useTeams(term?.id, query);

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const next = new URLSearchParams();
    if (term) next.set('term', String(term.id));
    // Lọc lại thì về trang 1 nhưng giữ số dòng người dùng đã chọn.
    const size = params.get('pageSize');
    if (size) next.set('pageSize', size);
    for (const [k, v] of f)
      if (typeof v === 'string' && v.trim()) next.set(k, v === 'on' ? 'true' : v.trim());
    setParams(next);
  };
  const goPage = (page: number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(page));
    setParams(next);
  };
  const goPageSize = (pageSize: number) => {
    const next = new URLSearchParams(params);
    next.set('pageSize', String(pageSize));
    next.delete('page');
    setParams(next);
  };

  return (
    <Page
      className="acd-workspace"
      title="Nhóm"
      description="Nhóm, thành viên và GVHD của kỳ. Thành phần nhóm chỉ sửa được khi mọi mốc của kỳ còn ở trạng thái Nháp."
      actions={
        <>
          {terms.data && <TermPicker terms={terms.data} term={term} onChange={setTerm} />}
          {term && (
            <Button
              type="button"
              variant={creating ? 'outline' : 'create'}
              aria-expanded={creating}
              onClick={() => setCreating(!creating)}
            >
              <Plus aria-hidden="true" />
              Tạo nhóm
            </Button>
          )}
        </>
      }
    >
      {creating && term && (
        <CreateTeam key={term.id} termId={term.id} onCancel={() => setCreating(false)} />
      )}
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc nhóm"
        className="usr-filter-panel"
      >
        <div className="grid grid-cols-1 items-start gap-4 sm:grid-cols-3">
          <Field label="Tìm" className="sm:col-span-2">
            {(a) => (
              <Input
                {...a}
                name="q"
                defaultValue={query.q}
                placeholder="Mã đề tài hoặc tên đề tài"
                className="h-9"
              />
            )}
          </Field>
          <Field label="Trạng thái">
            {(a) => (
              <Select {...a} name="status" defaultValue={query.status ?? ''}>
                <option value="">Mọi trạng thái</option>
                {STATUSES.map((s) => (
                  <option key={s} value={s}>
                    {TEAM_STATUS_LABEL[s]}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        </div>
        <div className="usr-filter-actions">
          <Checkbox
            name="missingLeader"
            defaultChecked={query.missingLeader}
            label="Chỉ nhóm thiếu leader"
            className="min-h-10 items-center"
          />
          <Checkbox
            name="missingSupervisor"
            defaultChecked={query.missingSupervisor}
            label="Chỉ nhóm thiếu GVHD"
            className="min-h-10 items-center"
          />
          <Button type="submit" variant="outline" className="h-10 px-4">
            <Search aria-hidden="true" />
            Lọc
          </Button>
          {(query.q ||
            query.status ||
            query.missingLeader ||
            query.missingSupervisor ||
            query.page !== 1) && (
            <Button
              type="button"
              variant="ghost"
              onClick={() => setParams(term ? { term: String(term.id) } : {})}
            >
              Xóa bộ lọc
            </Button>
          )}
        </div>
      </form>

      <div className="usr-results mt-6">
        {terms.error ? (
          <ProblemNotice
            error={terms.error}
            action={<RetryButton onRetry={() => void terms.refetch()} what="tải danh sách kỳ" />}
          />
        ) : terms.data?.length === 0 ? (
          <p className="text-muted-foreground text-sm">Chưa có kỳ nào.</p>
        ) : (
          <Loaded query={teams} rows={8}>
            {({ items, pagination }) =>
              items.length === 0 ? (
                <p className="text-muted-foreground border-border border-t py-6 text-sm">
                  Không có nhóm nào khớp bộ lọc. Nhóm thường đến từ file import ở màn Import.
                </p>
              ) : (
                <>
                  <div className="usr-results-heading">
                    <h2>Danh sách nhóm</h2>
                    <span className="figures">
                      {formatCount(pagination.totalItems)} nhóm khớp bộ lọc
                    </span>
                  </div>
                  <ul
                    className="record-scroll divide-border border-border divide-y border-y"
                    aria-label="Danh sách nhóm khớp bộ lọc"
                    tabIndex={0}
                  >
                    {items.map((t) => (
                      <li
                        key={t.id}
                        className="grid gap-x-6 gap-y-1 py-2.5 text-sm sm:grid-cols-[9rem_minmax(0,1fr)_auto] sm:items-center"
                      >
                        <Link
                          to={ROUTES.pmTeam(t.id)}
                          state={{ teamSearch: params.toString() }}
                          className="figures font-medium underline-offset-2 hover:underline"
                        >
                          {t.projectCode}
                        </Link>
                        <div className="min-w-0">
                          <p className="font-medium wrap-anywhere">{t.nameEn}</p>
                          {t.nameVi && (
                            <p className="text-muted-foreground text-[13px] wrap-anywhere">
                              {t.nameVi}
                            </p>
                          )}
                        </div>
                        <p className="flex flex-wrap items-center gap-2 text-xs">
                          <span className="figures text-muted-foreground">
                            {formatCount(t.memberCount)} SV · {formatCount(t.supervisorCount)} GVHD
                          </span>
                          {t.leaderStudentCode === null && (
                            <StatusTag tone="alert">Chưa có leader</StatusTag>
                          )}
                          {t.supervisorCount === 0 && (
                            <StatusTag tone="alert">Chưa có GVHD</StatusTag>
                          )}
                          {t.status !== 'Active' && (
                            <StatusTag tone={t.status === 'Suspended' ? 'warning' : 'success'}>{TEAM_STATUS_LABEL[t.status]}</StatusTag>
                          )}
                        </p>
                      </li>
                    ))}
                  </ul>
                  <Pager pagination={pagination} onPage={goPage} onPageSize={goPageSize} />
                </>
              )
            }
          </Loaded>
        )}
      </div>
    </Page>
  );
}
