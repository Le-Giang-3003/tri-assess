import { zodResolver } from '@hookform/resolvers/zod';
import { CircleCheck, LoaderCircle } from 'lucide-react';
import { type ReactNode, useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useLocation } from 'react-router';
import { z } from 'zod';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { ROLE_LABEL } from '@/constants/roles';
import { formatDateTime } from '@/lib/format';
import type { CouncilRole, Me } from '@/types/auth';

import {
  useChangePassword,
  useMe,
  useSetGitHubUsername,
  useSetResearchConsent,
} from '../api/auth-api';
import { ChangePasswordForm } from '../components/ChangePasswordForm';
import { gitHubUsernameField } from '../validation';

const COUNCIL_ROLE_LABEL: Record<CouncilRole, string> = {
  Chair: 'Chủ tịch',
  Reviewer: 'Phản biện',
  Secretary: 'Thư ký',
};

/** Giá trị trống vẫn hiện thành chữ — người xem biết là "không có", không phải "chưa tải". */
function Missing({ children = 'Chưa có' }: { children?: ReactNode }) {
  return <span className="text-muted-foreground">{children}</span>;
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="border-border grid grid-cols-1 gap-x-6 gap-y-0.5 border-b py-2.5 sm:grid-cols-[11rem_1fr]">
      <dt className="text-muted-foreground text-sm">{label}</dt>
      <dd className="min-w-0 text-sm break-words">{children}</dd>
    </div>
  );
}

function Profile({ me }: { me: Me }) {
  const { user, student, lecturer, privacyNotice } = me;
  return (
    <dl className="border-border border-t">
      <Row label="Họ tên">{user.fullName}</Row>
      <Row label="Email">{user.email}</Row>
      <Row label="Vai trò">
        {me.roles.length ? me.roles.map((r) => ROLE_LABEL[r]).join(', ') : <Missing />}
      </Row>
      <Row label="Trạng thái">{user.isActive ? 'Đang hoạt động' : 'Đã vô hiệu hoá'}</Row>
      <Row label="Đăng nhập gần nhất">
        {user.lastLoginAt ? (
          <span className="figures">{formatDateTime(user.lastLoginAt)}</span>
        ) : (
          <Missing />
        )}
      </Row>
      <Row label="Google">
        {user.googleLinked ? 'Đã liên kết' : <Missing>Chưa liên kết</Missing>}
      </Row>
      <Row label="Mật khẩu dự phòng">
        {user.hasPassword ? 'Đã đặt' : <Missing>Chưa đặt</Missing>}
      </Row>
      {student ? (
        <>
          <Row label="Mã sinh viên">
            <span className="figures">{student.studentCode}</span>
          </Row>
          <Row label="Chuyên ngành">{student.major ?? <Missing />}</Row>
          <Row label="Khoá">{student.cohort ?? <Missing />}</Row>
        </>
      ) : (
        <Row label="Hồ sơ sinh viên">
          <Missing>Không có</Missing>
        </Row>
      )}
      {lecturer ? (
        <>
          <Row label="Mã giảng viên">
            <span className="figures">{lecturer.lecturerCode}</span>
          </Row>
          <Row label="Bộ môn">{lecturer.department ?? <Missing />}</Row>
        </>
      ) : (
        <Row label="Hồ sơ giảng viên">
          <Missing>Không có</Missing>
        </Row>
      )}
      <Row label="Thông báo xử lý dữ liệu">
        <span className="figures">
          {privacyNotice.acknowledgedVersion
            ? `Đã xác nhận v${privacyNotice.acknowledgedVersion}`
            : 'Chưa xác nhận'}{' '}
          · hiện hành v{privacyNotice.currentVersion}
        </span>
      </Row>
    </dl>
  );
}

function Assignments({ me }: { me: Me }) {
  const { teams, supervisedTeams, councilMemberships } = me.assignments;
  return (
    <dl className="border-border border-t">
      <Row label="Nhóm của tôi">
        {teams.length ? (
          <ul className="space-y-0.5">
            {teams.map((t) => (
              <li key={t.teamId} className="figures">
                {t.projectCode}
                <span className="text-muted-foreground">
                  {' '}
                  · {t.isLeader ? 'Nhóm trưởng' : 'Thành viên'}
                </span>
              </li>
            ))}
          </ul>
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
      <Row label="Nhóm hướng dẫn">
        {supervisedTeams.length ? (
          <ul className="space-y-0.5">
            {supervisedTeams.map((t) => (
              <li key={t.teamId} className="figures">
                {t.projectCode}
                <span className="text-muted-foreground">
                  {' '}
                  · {t.isPrimary ? 'GVHD chính' : 'GVHD phụ'}
                </span>
              </li>
            ))}
          </ul>
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
      <Row label="Hội đồng">
        {councilMemberships.length ? (
          <ul className="space-y-0.5">
            {councilMemberships.map((c) => (
              <li key={c.councilId}>
                {c.roundName}
                <span className="text-muted-foreground">
                  {' '}
                  · {COUNCIL_ROLE_LABEL[c.councilRole]} · {c.sessions.length} buổi
                </span>
              </li>
            ))}
          </ul>
        ) : (
          <Missing>Không có</Missing>
        )}
      </Row>
    </dl>
  );
}

const gitHubSchema = z.object({ gitHubUsername: gitHubUsernameField });

/** FR-USR-04 · Khai GitHub username — chỉ sinh viên. */
function GitHubUsername({ me }: { me: Me }) {
  const save = useSetGitHubUsername();
  const current = me.student?.gitHubUsername ?? null;
  const form = useForm<z.infer<typeof gitHubSchema>>({
    resolver: zodResolver(gitHubSchema),
    defaultValues: { gitHubUsername: current ?? '' },
  });
  const error = form.formState.errors.gitHubUsername?.message;

  if (!me.student) {
    return (
      <p className="text-muted-foreground text-sm">
        Không áp dụng — chỉ tài khoản sinh viên khai GitHub username.
      </p>
    );
  }

  return (
    <form
      noValidate
      className="max-w-md space-y-4"
      onSubmit={(e) => void form.handleSubmit((v) => save.mutate(v.gitHubUsername))(e)}
    >
      <p className="text-sm">
        Hiện tại:{' '}
        {current ? (
          <span className="figures font-medium">{current}</span>
        ) : (
          <Missing>Chưa khai</Missing>
        )}
      </p>
      <div className="space-y-1.5">
        <Label htmlFor="github-username">GitHub username</Label>
        <Input
          id="github-username"
          autoComplete="off"
          spellCheck={false}
          className="h-10"
          aria-invalid={!!error}
          aria-describedby={error ? 'github-username-error' : undefined}
          {...form.register('gitHubUsername')}
        />
        {error && (
          <p id="github-username-error" className="text-destructive text-xs">
            {error}
          </p>
        )}
      </div>
      {save.error && (
        <ProblemNotice
          error={save.error}
          messages={{
            GITHUB_USERNAME_TAKEN:
              'Username này đang được một sinh viên khác dùng. Nếu đây là tài khoản GitHub của bạn, hãy báo Admin.',
          }}
        />
      )}
      {save.isSuccess && (
        <p role="status" className="bg-muted flex gap-2.5 rounded-md px-3 py-2.5 text-sm">
          <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          Đã lưu GitHub username {save.data.gitHubUsername}.
        </p>
      )}
      <Button type="submit" disabled={save.isPending} className="h-10 px-4 font-medium">
        {save.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
        Lưu username
      </Button>
    </form>
  );
}

/** FR-USR-05 · Đổi ý về việc cho dùng dữ liệu trong nghiên cứu — không bắt buộc, không chặn. */
function ResearchConsent({ me }: { me: Me }) {
  const save = useSetResearchConsent();
  const saved = me.privacyNotice.researchConsent;
  const [choice, setChoice] = useState(saved);

  return (
    <div className="max-w-xl space-y-4">
      <p className="text-sm">
        Hiện tại: <span className="font-medium">{saved ? 'Đang đồng ý' : 'Không đồng ý'}</span>
      </p>
      <label className="flex cursor-pointer gap-3 text-sm">
        <input
          type="checkbox"
          checked={choice}
          onChange={(e) => setChoice(e.target.checked)}
          className="accent-foreground mt-0.5 size-4 shrink-0"
        />
        <span>
          <span className="font-medium">
            Tôi đồng ý cho dữ liệu của mình được dùng trong nghiên cứu
          </span>{' '}
          <span className="text-muted-foreground">
            (không bắt buộc — không đồng ý vẫn dùng nền tảng bình thường).
          </span>
        </span>
      </label>
      {save.error && <ProblemNotice error={save.error} />}
      {save.isSuccess && (
        <p role="status" className="bg-muted flex gap-2.5 rounded-md px-3 py-2.5 text-sm">
          <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          Đã lưu lựa chọn.
        </p>
      )}
      <Button
        type="button"
        variant="outline"
        disabled={choice === saved || save.isPending}
        onClick={() => save.mutate(choice)}
        className="h-10 px-4 font-medium"
      >
        {save.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
        Lưu lựa chọn
      </Button>
    </div>
  );
}

/**
 * SCR-04 · Tài khoản của tôi — hồ sơ và phân công (FR-AUTH-01 `/auth/me`), mật khẩu dự phòng
 * (FR-AUTH-03), GitHub username (FR-USR-04), đồng ý nghiên cứu (FR-USR-05).
 */
export default function AccountPage() {
  const me = useMe();
  const change = useChangePassword();
  const { hash, key } = useLocation();
  const ready = !!me.data;

  // `/account#password` từ menu người dùng: cuộn tới khu đó và đặt focus vào ô nhập đầu tiên,
  // để người dùng bàn phím không bị bỏ lại ở thanh bên. Chạy lại theo `key` để bấm lại cùng link vẫn đặt focus.
  useEffect(() => {
    if (!hash || !ready) return;
    const target = document.getElementById(hash.slice(1));
    target?.scrollIntoView();
    target?.querySelector('input')?.focus({ preventScroll: true });
  }, [hash, key, ready]);

  return (
    <div className="mx-auto max-w-[1100px] px-4 pt-8 pb-16 sm:px-8 lg:px-10">
      <h1 className="text-3xl font-semibold tracking-tight">Tài khoản của tôi</h1>
      <p className="text-muted-foreground mt-1.5 max-w-[60ch] text-sm">
        Hồ sơ đến từ danh sách import của chương trình — sai thì báo Program Manager. Ở đây bạn đổi
        mật khẩu dự phòng, GitHub username và lựa chọn nghiên cứu.
      </p>

      {me.error ? (
        <ProblemNotice error={me.error} className="mt-10" />
      ) : !me.data ? (
        <div className="mt-10 space-y-3" aria-busy="true">
          {Array.from({ length: 6 }, (_, i) => (
            <span key={i} className="bg-muted block h-4 w-full animate-pulse rounded" />
          ))}
        </div>
      ) : (
        <div className="mt-10 grid grid-cols-1 gap-x-10 gap-y-12 lg:grid-cols-12">
          <Section id="profile" title="Hồ sơ" className="lg:col-span-7">
            <Profile me={me.data} />
          </Section>
          <Section id="assignments" title="Phân công" aside="hiện tại" className="lg:col-span-5">
            <Assignments me={me.data} />
          </Section>
          <Section
            id="password"
            title="Mật khẩu dự phòng"
            aside={me.data.user.hasPassword ? 'đã đặt' : 'chưa đặt'}
            className="scroll-mt-20 lg:col-span-7"
          >
            <p className="text-muted-foreground mb-4 max-w-[60ch] text-sm">
              Chỉ dùng khi không đăng nhập được bằng Google. Đổi xong, các phiên đăng nhập khác bị
              đăng xuất.
            </p>
            <ChangePasswordForm
              key={String(me.data.user.hasPassword)}
              hasPassword={me.data.user.hasPassword}
              change={change}
            />
          </Section>
          <Section id="github" title="GitHub username" className="lg:col-span-5">
            <GitHubUsername me={me.data} />
          </Section>
          <Section
            id="research"
            title="Dữ liệu nghiên cứu"
            aside={`theo thông báo v${me.data.privacyNotice.currentVersion}`}
            className="lg:col-span-12"
          >
            <ResearchConsent me={me.data} />
          </Section>
        </div>
      )}
    </div>
  );
}
