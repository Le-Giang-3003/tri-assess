import { Pencil, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { Link, useLocation, useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { ActiveTag,Missing, Note, Row } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { COUNCIL_ROLE_LABEL, ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { formatDateTime } from '@/lib/format';
import type { AccountRole, Assignments } from '@/types/auth';

import {
  ACCOUNT_ROLES,
  useReleaseGitHubUsername,
  useSetUserActive,
  useSetUserRole,
  useUser,
} from '../api/usr-api';
import { EditAccountForm } from '../components/EditAccountForm';
import { PasswordReset } from '../components/PasswordReset';
import type { UserDetail } from '../types';

const USR_MESSAGES = {
  LAST_ACTIVE_ADMIN:
    'Đây là Admin cuối cùng đang hoạt động. Cấp Admin cho một người khác trước, rồi mới thu hồi hoặc vô hiệu hoá người này.',
  PROGRAM_MANAGER_REQUIRES_LECTURER:
    'Program Manager phải là giảng viên — tài khoản này không có hồ sơ giảng viên (đến từ import giảng viên).',
  ADMIN_NOT_ALLOWED_FOR_STUDENT: 'Không cấp Admin cho tài khoản sinh viên.',
  ROLE_NOT_GRANTABLE: 'Role Giảng viên và Sinh viên chỉ đến từ import.',
  GITHUB_USERNAME_NOT_SET: 'Sinh viên này chưa khai GitHub username — không có gì để gỡ.',
};

function hasAssignments(a: Assignments) {
  return a.teams.length + a.supervisedTeams.length + a.councilMemberships.length > 0;
}

function AssignmentList({ assignments }: { assignments: Assignments }) {
  const { teams, supervisedTeams, councilMemberships } = assignments;
  return (
    <dl className="border-border border-t">
      <Row label="Thành viên nhóm">
        {teams.length ? (
          teams.map((t) => (
            <span key={t.teamId} className="figures block">
              {t.projectCode}
              <span className="text-muted-foreground">
                {' '}
                · {t.isLeader ? 'Nhóm trưởng' : 'Thành viên'}
              </span>
            </span>
          ))
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
      <Row label="GVHD của">
        {supervisedTeams.length ? (
          supervisedTeams.map((t) => (
            <span key={t.teamId} className="figures block">
              {t.projectCode}
              <span className="text-muted-foreground">
                {' '}
                · {t.isPrimary ? 'GVHD chính' : 'GVHD phụ'}
              </span>
            </span>
          ))
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
      <Row label="Hội đồng">
        {councilMemberships.length ? (
          councilMemberships.map((c) => (
            <span key={c.councilId} className="block">
              {c.roundName}
              <span className="text-muted-foreground"> · {COUNCIL_ROLE_LABEL[c.councilRole]}</span>
            </span>
          ))
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
    </dl>
  );
}

/** Role tài khoản: Admin / Program Manager cấp được ở đây; Giảng viên / Sinh viên khoá vì đến từ import. */
function Roles({ user }: { user: UserDetail }) {
  const setRole = useSetUserRole(user.id);
  const held = new Map(user.roles.map((r) => [r.name, r]));
  return (
    <div className="space-y-4">
      <ul className="divide-border border-border divide-y border-y">
        {ACCOUNT_ROLES.map((role: AccountRole) => {
          const current = held.get(role);
          const grantable = role === 'Admin' || role === 'ProgramManager';
          // Cùng luật server kiểm (FR-USR-01) — khoá trước để Admin khỏi bấm vào một lỗi chắc chắn.
          const blocked =
            role === 'ProgramManager' && !user.lecturer
              ? 'Chưa giữ — chỉ cấp cho tài khoản có hồ sơ giảng viên (đến từ import giảng viên)'
              : role === 'Admin' && held.has('Student')
                ? 'Chưa giữ — không cấp Admin cho tài khoản sinh viên'
                : null;
          return (
            <li
              key={role}
              className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 py-2.5"
            >
              <div className="min-w-0 text-sm">
                <p className="font-medium">
                  <span className="usr-role-chip" data-role={role}>
                    {ROLE_LABEL[role]}
                  </span>
                </p>
                <p className="text-muted-foreground text-xs">
                  {current ? (
                    <span className="figures">
                      Giữ từ {formatDateTime(current.assignedAt)} ·{' '}
                      {current.managedBy === 'Import' ? 'do import gán' : 'do Admin cấp'}
                    </span>
                  ) : grantable ? (
                    (blocked ?? 'Chưa giữ')
                  ) : (
                    'Chưa giữ — chỉ đến từ import'
                  )}
                </p>
              </div>
              {grantable &&
                (current ? (
                  <InlineConfirm
                    variant="destructive"
                    label={`Thu hồi ${ROLE_LABEL[role]}`}
                    confirmLabel="Thu hồi"
                    consequence={`${user.fullName} sẽ mất quyền vào các màn của ${ROLE_LABEL[role]} ngay ở request kế tiếp.`}
                    pending={setRole.isPending}
                    onConfirm={() => setRole.mutateAsync({ role, grant: false })}
                  />
                ) : (
                  <InlineConfirm
                    label={`Cấp ${ROLE_LABEL[role]}`}
                    confirmLabel="Cấp role"
                    consequence={
                      role === 'Admin'
                        ? `${user.fullName} sẽ quản lý được tài khoản, audit log và thông báo xử lý dữ liệu.`
                        : `${user.fullName} sẽ cấu hình được kỳ, nhóm, chuỗi mốc và import.`
                    }
                    pending={setRole.isPending}
                    disabled={!!blocked}
                    onConfirm={() => setRole.mutateAsync({ role, grant: true })}
                  />
                ))}
            </li>
          );
        })}
      </ul>
      {setRole.error && <ProblemNotice flash error={setRole.error} messages={USR_MESSAGES} />}
    </div>
  );
}

function Activation({ user }: { user: UserDetail }) {
  const setActive = useSetUserActive(user.id);
  const result = setActive.data;
  return (
    <div className="space-y-4">
      <p className="text-sm">
        Hiện tại:{' '}
        <ActiveTag active={user.isActive} />
      </p>
      {user.isActive ? (
        <InlineConfirm
          variant="destructive"
          label="Vô hiệu hoá tài khoản"
          confirmLabel="Xác nhận vô hiệu hoá"
          consequence={`${user.fullName} bị đăng xuất khỏi mọi phiên ngay lập tức và không đăng nhập lại được tới khi kích hoạt lại. Phân công hiện có không tự gỡ — Program Manager phải thay người.`}
          pending={setActive.isPending}
          onConfirm={() => setActive.mutateAsync(false)}
        />
      ) : (
        <InlineConfirm
          label="Kích hoạt lại"
          confirmLabel="Kích hoạt"
          consequence={`${user.fullName} đăng nhập lại được từ đầu (Google hoặc mật khẩu dự phòng).`}
          pending={setActive.isPending}
          onConfirm={() => setActive.mutateAsync(true)}
        />
      )}
      {setActive.error && <ProblemNotice flash error={setActive.error} messages={USR_MESSAGES} />}
      {result && !result.isActive && (
        <ActionSuccess>
          Đã vô hiệu hoá, <span className="figures font-semibold">{result.revokedSessionCount}</span>{' '}
          phiên bị đăng xuất.
        </ActionSuccess>
      )}
      {result && !result.isActive && hasAssignments(result.activeAssignments) && (
        <Note dismissible icon={TriangleAlert}>
          Người này vẫn còn phân công bên dưới —{' '}
          <span className="font-semibold">báo Program Manager thay người</span>.
        </Note>
      )}
    </div>
  );
}

function GitHubRelease({ user }: { user: UserDetail }) {
  const release = useReleaseGitHubUsername(user.id);
  const [reason, setReason] = useState('');
  const username = user.student?.gitHubUsername;

  if (!user.student) {
    return (
      <p className="text-muted-foreground text-sm">
        Không áp dụng — tài khoản không phải sinh viên.
      </p>
    );
  }
  return (
    <div className="space-y-4">
      <p className="text-sm">
        Hiện tại:{' '}
        {username ? (
          <span className="figures font-medium">{username}</span>
        ) : (
          <Missing>Chưa khai</Missing>
        )}
      </p>
      {username && (
        <InlineConfirm
          variant="destructive"
          label="Gỡ username này"
          confirmLabel="Gỡ username"
          consequence={`Gỡ ${username} khỏi ${user.fullName}. Dùng khi username bị người khác chiếm; sinh viên đúng chủ sẽ khai lại ở trang tài khoản.`}
          pending={release.isPending}
          canConfirm={reason.trim().length > 0}
          onConfirm={async () => {
            await release.mutateAsync(reason.trim());
            setReason('');
          }}
        >
          <Field label="Lý do (ghi vào audit log)" hint="1–500 ký tự">
            {(a) => (
              <Textarea
                {...a}
                value={reason}
                maxLength={500}
                onChange={(e) => setReason(e.target.value)}
              />
            )}
          </Field>
        </InlineConfirm>
      )}
      {release.error && <ProblemNotice flash error={release.error} messages={USR_MESSAGES} />}
      {release.data && (
        <ActionSuccess>
          Đã gỡ {release.data.releasedGitHubUsername}.
        </ActionSuccess>
      )}
    </div>
  );
}

function Profile({ user }: { user: UserDetail }) {
  const [now] = useState(Date.now);
  const locked = user.lockoutEndAt && Date.parse(user.lockoutEndAt) > now;
  return (
    <dl className="border-border border-t">
      <Row label="Email">{user.email}</Row>
      <Row label="Trạng thái"><ActiveTag active={user.isActive} /></Row>
      <Row label="Đăng nhập gần nhất">
        {user.lastLoginAt ? (
          <span className="figures">{formatDateTime(user.lastLoginAt)}</span>
        ) : (
          <Missing>Chưa đăng nhập lần nào</Missing>
        )}
      </Row>
      <Row label="Google">
        {user.googleLinked ? 'Đã liên kết' : <Missing>Chưa liên kết</Missing>}
      </Row>
      <Row label="Mật khẩu dự phòng">
        {user.hasPassword ? 'Đã đặt' : <Missing>Chưa đặt</Missing>}
      </Row>
      <Row label="Khoá tạm">
        {locked ? (
          <span className="figures">
            Sai mật khẩu nhiều lần — tới {formatDateTime(user.lockoutEndAt!)}
          </span>
        ) : (
          <Missing>Không</Missing>
        )}
      </Row>
      {user.student && (
        <>
          <Row label="Mã sinh viên">
            <span className="figures">{user.student.studentCode}</span>
          </Row>
          <Row label="Chuyên ngành · khoá">
            {[user.student.major, user.student.cohort].filter(Boolean).join(' · ') || <Missing />}
          </Row>
        </>
      )}
      {user.lecturer && (
        <>
          <Row label="Mã giảng viên">
            <span className="figures">{user.lecturer.lecturerCode}</span>
          </Row>
          <Row label="Bộ môn">{user.lecturer.department ?? <Missing />}</Row>
        </>
      )}
      <Row label="Thông báo xử lý dữ liệu">
        {user.privacyNotice.acknowledgedVersion ? (
          <span className="figures">
            Đã xác nhận v{user.privacyNotice.acknowledgedVersion}
            {user.privacyNotice.acknowledgedAt &&
              ` · ${formatDateTime(user.privacyNotice.acknowledgedAt)}`}
          </span>
        ) : (
          <Missing>Chưa xác nhận lần nào</Missing>
        )}
      </Row>
      <Row label="Tạo bởi import">
        <span className="figures">{formatDateTime(user.createdAt)}</span>
      </Row>
    </dl>
  );
}

/** Khu hồ sơ: đọc, hoặc bấm Sửa để đổi ngay tại chỗ. */
function ProfileSection({ user }: { user: UserDetail }) {
  const [editing, setEditing] = useState(false);
  const [saved, setSaved] = useState(false);
  return (
    <Section
      id="profile"
      title="Hồ sơ"
      aside={
        !editing && (
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              setSaved(false);
              setEditing(true);
            }}
          >
            <Pencil aria-hidden="true" />
            Sửa tài khoản
          </Button>
        )
      }
    >
      {editing ? (
        <EditAccountForm
          user={user}
          onSaved={() => {
            setSaved(true);
            setEditing(false);
          }}
          onCancel={() => setEditing(false)}
        />
      ) : (
        <div className="space-y-4">
          {saved && <ActionSuccess>Đã lưu thông tin tài khoản.</ActionSuccess>}
          <Profile user={user} />
        </div>
      )}
    </Section>
  );
}

/** SCR-11 · Chi tiết người dùng — FR-USR-01 (hồ sơ, role, trạng thái), FR-USR-04 (gỡ GitHub username). */
export default function UserDetailPage() {
  const id = Number(useParams().id);
  const user = useUser(id);
  const location = useLocation();
  const state = location.state as { usersSearch?: unknown } | null;
  const search = typeof state?.usersSearch === 'string' ? state.usersSearch : '';
  const back = {
    to: `${ROUTES.adminUsers}${search ? `?${search}` : ''}`,
    label: 'Người dùng & role',
  };

  const u = user.data;

  return (
    <Page
      className="usr-workspace"
      back={back}
      title={u?.fullName ?? 'Người dùng'}
      description={
        u && (
          <>
            {u.email} · {u.roles.map((r) => ROLE_LABEL[r.name]).join(', ') || 'chưa có role'} ·{' '}
            <Link
              to={`${ROUTES.adminAudit}?entityType=User&entityId=${u.id}`}
              className="underline underline-offset-2 hover:no-underline"
            >
              lịch sử tài khoản
            </Link>{' '}
            ·{' '}
            <Link
              to={`${ROUTES.adminAudit}?userId=${u.id}`}
              className="underline underline-offset-2 hover:no-underline"
            >
              việc người này đã làm
            </Link>
          </>
        )
      }
    >
      <Loaded query={user} rows={10} messages={{ NOT_FOUND: 'Không có tài khoản này.' }}>
        {(u) => (
          <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
            <div className="space-y-6 xl:col-span-7">
              <ProfileSection key={u.id} user={u} />
              <Section id="assignments" title="Phân công" aside="chìa khoá từng phòng">
                <AssignmentList assignments={u.assignments} />
              </Section>
            </div>
            <div className="space-y-6 xl:col-span-5">
              <Section id="roles" title="Role tài khoản" aside="Quyền truy cập">
                <Roles user={u} />
              </Section>
              <Section id="activation" title="Trạng thái tài khoản">
                <Activation user={u} />
              </Section>
              <Section id="password" title="Mật khẩu">
                <PasswordReset key={u.id} user={u} />
              </Section>
              <Section id="github" title="GitHub username">
                <GitHubRelease user={u} />
              </Section>
            </div>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
