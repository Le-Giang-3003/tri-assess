import { CheckCircle2, ExternalLink, FolderGit2, GitBranch, ShieldAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useMyTeam } from '@/hooks/useMyTeam';
import { formatDateTime } from '@/lib/format';
import { formText } from '@/lib/utils';

import { useRegisterTeamRepository, useTeamRepository } from '../api/evd-api';
import { EVD_MESSAGES } from '../labels';

export default function TeamRepositoryPage() {
  const { me, team } = useMyTeam();
  const repository = useTeamRepository(team?.teamId);
  const register = useRegisterTeamRepository(team?.teamId ?? 0);

  const [showForm, setShowForm] = useState(false);
  const [successMessage, setSuccessMessage] = useState(false);

  const isLeader = team?.isLeader ?? false;

  const handleSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setSuccessMessage(false);

    const form = new FormData(e.currentTarget);
    const repoInput = formText(form, 'repository');
    const defaultBranch = formText(form, 'defaultBranch');

    if (!repoInput) return;

    register.mutate(
      {
        repository: repoInput,
        defaultBranch: defaultBranch || undefined,
      },
      {
        onSuccess: () => {
          setSuccessMessage(true);
          setShowForm(false);
        },
      },
    );
  };

  if (me.isLoading) {
    return (
      <Page
        className="evd-workspace"
        title="Repository GitHub của nhóm"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        <Skeleton rows={6} />
      </Page>
    );
  }

  if (!team) {
    return (
      <Page
        className="evd-workspace"
        title="Repository GitHub của nhóm"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        <Note>Bạn chưa thuộc nhóm nào trong kỳ hiện tại.</Note>
      </Page>
    );
  }

  return (
    <Page
      className="evd-workspace"
      title={`Repository GitHub · ${team.projectCode}`}
      description="Commit trên nhánh mặc định tại hạn nộp là căn cứ đánh giá."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={repository} rows={5}>
        {(repo) => (
          <div className="space-y-6">
            <Section id="current" title="Repository đang hoạt động">
              {!repo ? (
                <div className="border-border space-y-4 border-t pt-4">
                  <Note>
                    Chưa đăng ký repository GitHub. Hãy đăng ký để hệ thống đồng bộ và chụp commit
                    khi niêm phong.
                  </Note>
                  {isLeader && !showForm && (
                    <Button variant="create"
                      type="button"
                      onClick={() => setShowForm(true)}
                      className="h-9 px-4 font-medium"
                    >
                      Đăng ký repository ngay
                    </Button>
                  )}
                </div>
              ) : (
                <div className="space-y-4">
                  <dl className="border-border border-t">
                    <Row label="Repository">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <span className="flex min-w-0 flex-wrap items-center gap-2">
                          <FolderGit2
                            className="text-muted-foreground size-4 shrink-0"
                            aria-hidden="true"
                          />
                          <span className="figures font-semibold break-all">{repo.fullName}</span>
                          <StatusTag tone={repo.isActive ? 'success' : 'neutral'}>
                            {repo.isActive ? 'Đang hoạt động' : 'Không hoạt động'}
                          </StatusTag>
                        </span>
                        <a
                          href={`https://github.com/${repo.fullName}`}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="text-primary inline-flex items-center gap-1 text-xs underline underline-offset-2 hover:no-underline"
                        >
                          Mở trên GitHub
                          <ExternalLink className="size-3" aria-hidden="true" />
                        </a>
                      </div>
                    </Row>
                    <Row label="Nhánh mặc định">
                      <span className="figures inline-flex items-center gap-1.5 font-medium">
                        <GitBranch className="text-muted-foreground size-3.5" aria-hidden="true" />
                        {repo.defaultBranch}
                      </span>
                    </Row>
                    <Row label="Chủ sở hữu (Owner)">
                      <span className="figures">{repo.owner}</span>
                    </Row>
                    <Row label="Thời điểm đăng ký">
                      <span className="figures">{formatDateTime(repo.createdAt)}</span>
                    </Row>
                    <Row label="Lần đồng bộ gần nhất">
                      {repo.lastSyncedAt ? (
                        <span className="figures">{formatDateTime(repo.lastSyncedAt)}</span>
                      ) : (
                        <Missing>Chưa đồng bộ</Missing>
                      )}
                    </Row>
                  </dl>

                  {isLeader && !showForm && (
                    <div className="pt-1">
                      <Button
                        type="button"
                        variant="create"
                        size="sm"
                        onClick={() => {
                          setShowForm(true);
                          setSuccessMessage(false);
                        }}
                      >
                        Đổi sang repository khác
                      </Button>
                    </div>
                  )}
                </div>
              )}
            </Section>

            {!isLeader && (
              <Note dismissible icon={ShieldAlert}>
                Chế độ chỉ đọc (Member) — chỉ Trưởng nhóm mới được cấu hình repository GitHub.
              </Note>
            )}

            {successMessage && (
              <div role="status">
                <Note dismissible icon={CheckCircle2}>
                  Đã xác thực và lưu repository GitHub cho nhóm.
                </Note>
              </div>
            )}

            {/* Form đăng ký repository mới */}
            {isLeader && showForm && (
              <Section id="register" title="Đăng ký repository GitHub">
                <form onSubmit={handleSubmit} className="max-w-[700px] space-y-4">
                  <Hint label="Quy tắc repository">
                    Mỗi nhóm giữ <strong>một</strong> repository hoạt động; bản cũ được lưu vào lịch
                    sử. Hệ thống sẽ kiểm tra quyền truy cập trước khi lưu.
                  </Hint>

                  <Field
                    label="Đường dẫn hoặc tên repository"
                    hint="Ví dụ: my-org/my-project hoặc https://github.com/my-org/my-project"
                  >
                    {(a) => (
                      <Input
                        {...a}
                        name="repository"
                        required
                        maxLength={300}
                        placeholder="owner/repository"
                        className="figures h-9"
                      />
                    )}
                  </Field>

                  <Field
                    label="Nhánh mặc định (Default Branch)"
                    hint="Để trống nếu muốn sử dụng nhánh mặc định do GitHub báo (thường là main)"
                  >
                    {(a) => (
                      <Input
                        {...a}
                        name="defaultBranch"
                        maxLength={100}
                        placeholder="main"
                        className="figures h-9"
                      />
                    )}
                  </Field>

                  {register.error && (
                    <ProblemNotice error={register.error} messages={EVD_MESSAGES} />
                  )}

                  <div className="flex items-center gap-2 pt-2">
                    <Button variant="create"
                      type="submit"
                      disabled={register.isPending}
                      className="h-9 px-4 font-medium"
                    >
                      {register.isPending ? 'Đang kiểm tra & lưu…' : 'Xác nhận đăng ký'}
                    </Button>
                    {repo && (
                      <Button type="button" variant="outline" onClick={() => setShowForm(false)}>
                        Huỷ
                      </Button>
                    )}
                  </div>
                </form>
              </Section>
            )}
          </div>
        )}
      </Loaded>
    </Page>
  );
}
