import { CircleCheck } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useLocation, useParams } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { MAX_SUPERVISORS_PER_TEAM } from '@/constants/limits';
import { ROUTES } from '@/constants/routes';
import { formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { statusTone } from '@/lib/status-tone';
import { formText } from '@/lib/utils';

import { useTeam, useUpdateTeam } from '../api/acd-api';
import { CompositionEditor, type CompositionRow } from '../components/CompositionEditor';
import { validRows } from '../composition';
import { TEAM_MESSAGES, TEAM_STATUS_LABEL } from '../labels';
import type { TeamDetail, TeamStatus } from '../types';

const STATUSES: TeamStatus[] = ['Active', 'Suspended', 'Completed'];

function EditTeam({ team }: { team: TeamDetail }) {
  const update = useUpdateTeam(team.id);
  const initialMembers = team.members.map((m) => ({
    userId: String(m.studentId),
    flag: m.isLeader,
    label: [m.fullName, m.studentCode].filter(Boolean).join(' · '),
  }));
  const initialSupervisors = team.supervisors.map((s) => ({
    userId: String(s.lecturerId),
    flag: s.isPrimary,
    label: [s.fullName, s.lecturerCode].filter(Boolean).join(' · '),
  }));
  const [members, setMembers] = useState<CompositionRow[]>(initialMembers);
  const [supervisors, setSupervisors] = useState<CompositionRow[]>(initialSupervisors);
  const changed = (a: CompositionRow[], b: CompositionRow[]) =>
    JSON.stringify(validRows(a)) !== JSON.stringify(validRows(b));

  const lockedRound =
    update.error instanceof ApiError && typeof update.error.problem.roundName === 'string'
      ? update.error.problem.roundName
      : '';

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    update.mutate({
      nameEn: formText(f, 'nameEn') || undefined,
      nameVi: formText(f, 'nameVi') || undefined,
      status: f.get('status') as TeamStatus,
      // Danh sách gửi lên là thay cả bộ — chỉ gửi khi có đổi để sửa tên không vướng khoá thành phần.
      members: changed(members, initialMembers)
        ? validRows(members).map((r) => ({ studentId: r.id, isLeader: r.flag }))
        : undefined,
      supervisors: changed(supervisors, initialSupervisors)
        ? validRows(supervisors).map((r) => ({ lecturerId: r.id, isPrimary: r.flag }))
        : undefined,
    });
  };

  return (
    <form onSubmit={submit} className="space-y-6">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label="Tên tiếng Anh">
          {(a) => (
            <Input
              {...a}
              name="nameEn"
              required
              maxLength={300}
              defaultValue={team.nameEn}
              className="h-9"
            />
          )}
        </Field>
        <Field label="Tên tiếng Việt">
          {(a) => (
            <Input
              {...a}
              name="nameVi"
              maxLength={300}
              defaultValue={team.nameVi ?? ''}
              className="h-9"
            />
          )}
        </Field>
        <Field label="Trạng thái">
          {(a) => (
            <Select {...a} name="status" defaultValue={team.status}>
              {STATUSES.map((s) => (
                <option key={s} value={s}>
                  {TEAM_STATUS_LABEL[s]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
      <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
        <CompositionEditor
          kind="Student"
          legend="Thành viên"
          flagLabel="Leader"
          // Nhóm chưa có leader (dữ liệu lỗi) thì vẫn phải chọn được một người.
          fixedFlag={initialMembers.some((m) => m.flag)}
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
      {update.error && (
        <ProblemNotice
          error={update.error}
          messages={{
            ...TEAM_MESSAGES,
            TEAM_COMPOSITION_LOCKED: `Mốc "${lockedRound}" đã rời trạng thái Nháp — thành phần nhóm bị khoá.`,
          }}
        />
      )}
      {update.isSuccess && (
        <Note dismissible icon={CircleCheck}>
          Đã lưu nhóm {update.data.projectCode}.
        </Note>
      )}
      <Button type="submit" disabled={update.isPending}>
        Lưu nhóm
      </Button>
    </form>
  );
}

/** SCR-21 (chi tiết) · Một nhóm — FR-ACD-03; lối sang phiếu đăng ký (SCR-33) và khai báo (SCR-34). */
export default function TeamDetailPage() {
  const id = Number(useParams().id);
  const team = useTeam(id);
  const t = team.data;
  const location = useLocation();
  const state = location.state as { teamSearch?: unknown } | null;
  const search =
    typeof state?.teamSearch === 'string' ? state.teamSearch : t ? `term=${t.termId}` : '';

  return (
    <Page
      className="acd-workspace"
      back={{ to: `${ROUTES.pmTeams}${search ? `?${search}` : ''}`, label: 'Nhóm' }}
      title={t ? `${t.projectCode} · ${t.nameEn}` : 'Nhóm'}
      description={t?.nameVi ?? undefined}
      actions={
        t && (
          <>
            <Button asChild variant="outline">
              <Link to={ROUTES.supRegistration(t.id)}>Phiếu đăng ký</Link>
            </Button>
            <Button asChild variant="outline">
              <Link to={ROUTES.supDeclarations(t.id)}>Use case & demo</Link>
            </Button>
            <Button asChild variant="outline">
              <Link to={ROUTES.supTraceability(t.id)}>Ma trận truy vết</Link>
            </Button>
          </>
        )
      }
    >
      <Loaded query={team} rows={8} messages={{ NOT_FOUND: 'Không có nhóm này.' }}>
        {(t) => (
          <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
            <Section id="info" title="Thông tin" className="xl:col-span-5">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <StatusTag tone={statusTone(t.status)}>{TEAM_STATUS_LABEL[t.status]}</StatusTag>
                </Row>
                <Row label="Mô tả đề tài">
                  {t.description ?? <Missing>Leader chưa viết</Missing>}
                </Row>
                <Row label="Nguồn">
                  {t.importBatchId ? (
                    <span className="figures">Import #{t.importBatchId}</span>
                  ) : (
                    'PM tạo tay'
                  )}
                </Row>
                <Row label="Tạo lúc">
                  <span className="figures">{formatDateTime(t.createdAt)}</span>
                </Row>
              </dl>
              <ul
                className="record-scroll divide-border border-border mt-8 divide-y border-y"
                aria-label="Thành viên nhóm"
                tabIndex={0}
              >
                {t.members.map((m) => (
                  <li key={m.studentId} className="flex justify-between gap-4 py-2 text-sm">
                    <span className="min-w-0">
                      <span className="block font-medium wrap-anywhere">{m.fullName}</span>
                      <span className="text-muted-foreground block text-[13px] wrap-anywhere">
                        {m.email ?? '—'} · <span className="figures">{m.studentCode ?? '—'}</span>
                      </span>
                    </span>
                    <span className="text-muted-foreground shrink-0 text-xs">
                      {m.isLeader ? 'Leader' : 'Thành viên'}
                    </span>
                  </li>
                ))}
                {t.supervisors.map((s) => (
                  <li key={`s${s.lecturerId}`} className="flex justify-between gap-4 py-2 text-sm">
                    <span className="min-w-0">
                      <span className="block font-medium wrap-anywhere">{s.fullName}</span>
                      <span className="text-muted-foreground block text-[13px] wrap-anywhere">
                        {s.email ?? '—'} · <span className="figures">{s.lecturerCode ?? '—'}</span>
                      </span>
                    </span>
                    <span className="text-muted-foreground shrink-0 text-xs">
                      {s.isPrimary ? 'GVHD chính' : 'GVHD phụ'}
                    </span>
                  </li>
                ))}
              </ul>
            </Section>
            <Section
              id="edit"
              title="Sửa nhóm"
              hint="chỉ khi mọi mốc còn Nháp"
              className="xl:col-span-7"
            >
              <EditTeam key={`${t.id}-${t.members.length}-${t.supervisors.length}`} team={t} />
            </Section>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
