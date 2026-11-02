import { CheckCircle2, FolderGit2, GitBranch, ShieldAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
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
      <Page title="Repository GitHub của nhóm" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        <Skeleton rows={6} />
      </Page>
    );
  }

  if (!team) {
    return (
      <Page title="Repository GitHub của nhóm" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        <Note>Bạn chưa thuộc nhóm nào trong kỳ hiện tại.</Note>
      </Page>
    );
  }

  return (
    <Page
      title={`Repository GitHub · ${team.projectCode}`}
      description="Quản lý repository mã nguồn của nhóm. Hệ thống sẽ lấy commit SHA tại thời điểm LockAt từ nhánh mặc định của repository đang hoạt động để làm căn cứ đánh giá và đối chiếu code."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={repository} rows={5}>
        {(repo) => (
          <div className="space-y-8">
            <Section id="current" title="Repository đang hoạt động">
              {!repo ? (
                <div className="border-border space-y-4 border-t pt-4">
                  <Note>
                    Nhóm chưa đăng ký repository GitHub nào. Hãy đăng ký repository để hệ thống có
                    thể đồng bộ phân tích mã nguồn và chụp commit khi niêm phong.
                  </Note>
                  {isLeader && !showForm && (
                    <Button
                      type="button"
                      onClick={() => setShowForm(true)}
                      className="h-9 px-4 font-medium"
                    >
                      Đăng ký repository ngay
                    </Button>
                  )}
                </div>
              ) : (
                <div className="border-border space-y-4 rounded-lg border p-5">
                  <div className="border-border flex flex-wrap items-center justify-between gap-3 border-b pb-3">
                    <div className="flex items-center gap-2">
                      <FolderGit2 className="text-muted-foreground size-5" aria-hidden="true" />
                      <span className="figures text-base font-semibold">{repo.fullName}</span>
                      <StatusTag tone={repo.isActive ? 'strong' : 'neutral'}>
                        {repo.isActive ? 'Đang hoạt động' : 'Không hoạt động'}
                      </StatusTag>
                    </div>

                    <a
                      href={`https://github.com/${repo.fullName}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="text-primary text-xs underline underline-offset-2 hover:no-underline"
                    >
                      Mở trên GitHub
                    </a>
                  </div>

                  <div className="grid grid-cols-1 gap-4 text-sm sm:grid-cols-2 lg:grid-cols-4">
                    <div className="space-y-1">
                      <span className="text-muted-foreground block text-xs">Nhánh mặc định</span>
                      <p className="figures flex items-center gap-1.5 font-medium">
                        <GitBranch className="text-muted-foreground size-3.5" aria-hidden="true" />
                        {repo.defaultBranch}
                      </p>
                    </div>

                    <div className="space-y-1">
                      <span className="text-muted-foreground block text-xs">
                        Chủ sở hữu (Owner)
                      </span>
                      <p className="figures font-medium">{repo.owner}</p>
                    </div>

                    <div className="space-y-1">
                      <span className="text-muted-foreground block text-xs">Thời điểm đăng ký</span>
                      <p className="figures text-muted-foreground text-xs">
                        {formatDateTime(repo.createdAt)}
                      </p>
                    </div>

                    <div className="space-y-1">
                      <span className="text-muted-foreground block text-xs">
                        Lần đồng bộ gần nhất
                      </span>
                      <p className="figures text-muted-foreground text-xs">
                        {repo.lastSyncedAt ? (
                          formatDateTime(repo.lastSyncedAt)
                        ) : (
                          <Missing>Chưa đồng bộ</Missing>
                        )}
                      </p>
                    </div>
                  </div>

                  {isLeader && !showForm && (
                    <div className="border-border border-t pt-2">
                      <Button
                        type="button"
                        variant="outline"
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
              <Note icon={ShieldAlert}>
                Bạn đang xem với tư cách thành viên nhóm (Member). Chỉ Trưởng nhóm (Leader) mới có
                quyền đăng ký hoặc thay đổi repository GitHub của nhóm.
              </Note>
            )}

            {successMessage && (
              <Note icon={CheckCircle2}>
                Đăng ký repository GitHub thành công. Hệ thống đã xác thực quyền truy cập
                repository.
              </Note>
            )}

            {/* Form đăng ký repository mới */}
            {isLeader && showForm && (
              <Section id="register" title="Đăng ký repository GitHub">
                <form
                  onSubmit={handleSubmit}
                  className="border-border max-w-[700px] space-y-4 rounded-lg border p-5"
                >
                  <p className="text-muted-foreground text-xs">
                    Mỗi nhóm có đúng <strong>một</strong> repository hoạt động. Đăng ký repository
                    mới sẽ lưu bản cũ vào lịch sử (không bị xoá). Hệ thống sẽ kiểm tra quyền truy
                    cập của repository trước khi chấp nhận.
                  </p>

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
                    <Button
                      type="submit"
                      disabled={register.isPending}
                      className="h-9 px-4 font-medium"
                    >
                      {register.isPending ? 'Đang kiểm tra & lưu…' : 'Xác nhận đăng ký'}
                    </Button>
                    {repo && (
                      <Button
                        type="button"
                        variant="outline"
                        onClick={() => setShowForm(false)}
                        className="h-9 px-3"
                      >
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
