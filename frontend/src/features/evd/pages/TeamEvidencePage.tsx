import { AlertTriangle, Lock, Plus, ShieldAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { useNavigate, useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { FileField } from '@/components/common/FileField';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { UploadButton } from '@/components/common/UploadButton';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { MAX_UPLOAD_BYTES, MAX_UPLOAD_MB } from '@/constants/limits';
import { ROUTES } from '@/constants/routes';
import { useMediaQuery } from '@/hooks/useMediaQuery';
import { useMyTeam } from '@/hooks/useMyTeam';
import { useUploadProgress } from '@/hooks/useUploadProgress';
import { formatDateTime } from '@/lib/format';
import { formText } from '@/lib/utils';

import {
  useArtifactTypes,
  useFinalizeSubmission,
  useSubmission,
  useUnfinalizeSubmission,
  useUploadArtifact,
} from '../api/evd-api';
import { SubmissionArtifactsSection, SubmissionStatusList } from '../components/SubmissionDetails';
import { useTeamEvidenceRound } from '../hooks/useTeamEvidenceRound';
import { EVD_MESSAGES } from '../labels';
import { ALLOWED_ARTIFACT_EXTENSIONS } from '../types';

export default function TeamEvidencePage() {
  const params = useParams();
  const navigate = useNavigate();
  const wide = useMediaQuery('(min-width: 640px)');
  const { me, team } = useMyTeam();
  const { rounds, roundList, targetRound } = useTeamEvidenceRound(team?.termId);
  const roundId = Number(params.roundId) || targetRound?.id || 0;

  const submission = useSubmission(roundId, team?.teamId);
  const artifactTypes = useArtifactTypes(false);

  const upload = useUploadArtifact(roundId, team?.teamId ?? 0);
  const [sent, trackUpload] = useUploadProgress();
  const finalize = useFinalizeSubmission(submission.data?.id ?? 0);
  const unfinalize = useUnfinalizeSubmission(submission.data?.id ?? 0);

  const [showUploadForm, setShowUploadForm] = useState(false);
  const [clientError, setClientError] = useState<string | null>(null);
  const [uploadSuccess, setUploadSuccess] = useState(false);

  const isLeader = team?.isLeader ?? false;
  const sub = submission.data;
  const canUpload = (sub?.canUpload ?? false) && isLeader;
  const compactSealed = !wide && sub?.status === 'Sealed';
  const sealNote = sub?.status === 'Sealed' && (
    <Note dismissible icon={Lock}>
      Đã niêm phong
      {sub.sealedAt && <span className="figures"> lúc {formatDateTime(sub.sealedAt)}</span>} — mọi
      thay đổi đã bị khoá.
    </Note>
  );

  const handleUploadSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setClientError(null);
    setUploadSuccess(false);

    const form = new FormData(e.currentTarget);
    const tagCode = formText(form, 'artifactTypeCode');
    const file = form.get('file') as File | null;
    const externalUrl = formText(form, 'externalUrl');
    const changeNote = formText(form, 'changeNote');

    if (!tagCode) {
      setClientError('Vui lòng chọn loại tag tài liệu.');
      return;
    }

    const hasFile = file && file.size > 0;
    if (!hasFile && !externalUrl) {
      setClientError('Vui lòng chọn file tải lên hoặc dán liên kết tài liệu.');
      return;
    }

    if (hasFile) {
      if (file.size > MAX_UPLOAD_BYTES) {
        setClientError(`File vượt quá giới hạn ${MAX_UPLOAD_MB} MB.`);
        return;
      }
      const ext = '.' + file.name.split('.').pop()?.toLowerCase();
      if (
        !ALLOWED_ARTIFACT_EXTENSIONS.includes(ext as (typeof ALLOWED_ARTIFACT_EXTENSIONS)[number])
      ) {
        setClientError(
          `Định dạng file ${ext} không được hỗ trợ. Chỉ chấp nhận: ${ALLOWED_ARTIFACT_EXTENSIONS.join(', ')}`,
        );
        return;
      }
    }

    upload.mutate(
      {
        artifactTypeCode: tagCode,
        file: hasFile ? file : undefined,
        externalUrl: externalUrl || undefined,
        changeNote: changeNote || undefined,
        onUploadProgress: trackUpload(),
      },
      {
        onSuccess: () => {
          setUploadSuccess(true);
          setShowUploadForm(false);
        },
      },
    );
  };

  if (me.isLoading) {
    return (
      <Page
        className="evd-workspace"
        title="Nộp minh chứng"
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
        title="Nộp minh chứng"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        <Note>Bạn chưa thuộc nhóm nào trong kỳ hiện tại.</Note>
      </Page>
    );
  }

  // Không có mốc → query bị tắt (`enabled`) và `Loaded` sẽ quay Skeleton mãi; nói thẳng thay vì thế.
  if (!roundId) {
    return (
      <Page
        className="evd-workspace"
        title="Nộp minh chứng"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {rounds.isLoading ? (
          <Skeleton rows={6} />
        ) : rounds.error ? (
          <ProblemNotice
            error={rounds.error}
            action={<RetryButton what="mốc đánh giá" onRetry={() => void rounds.refetch()} />}
          />
        ) : (
          <Note>Kỳ hiện tại chưa có mốc nào. Program Manager tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
        )}
      </Page>
    );
  }

  return (
    <Page
      className="evd-workspace"
      title={sub ? `Minh chứng · ${sub.projectCode} · ${sub.roundName}` : 'Nộp minh chứng'}
      description={
        sub?.status === 'Sealed'
          ? undefined
          : 'Nộp tài liệu theo tag bắt buộc trước hạn niêm phong.'
      }
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
      actions={
        roundList.length > 0 ? (
          <div className="flex items-center gap-2">
            <label htmlFor="evd-round-picker" className="text-muted-foreground text-xs font-medium">
              Mốc:
            </label>
            <Select
              id="evd-round-picker"
              value={roundId}
              onChange={(e) => void navigate(ROUTES.teamEvidence(Number(e.target.value)))}
              className="h-9 w-auto min-w-[13rem] text-sm"
            >
              {roundList.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name}
                </option>
              ))}
            </Select>
          </div>
        ) : undefined
      }
    >
      <Loaded query={submission} rows={8} messages={EVD_MESSAGES} waiting={['NOT_FOUND']}>
        {(data) => (
          <div className="grid grid-cols-1 items-stretch gap-6 lg:grid-cols-12">
            <div className="min-w-0 space-y-6 lg:col-span-5">
              <Section
                id="overview"
                title="Tổng quan bộ minh chứng"
                aside={
                  // `canUpload` chỉ true khi còn Draft — nút Huỷ chốt (FR-EVD-08) không được gắn vào nó.
                  isLeader ? (
                    <div className="flex flex-wrap items-center gap-2">
                      {data.status === 'Draft' && data.canUpload && (
                        <InlineConfirm
                          label="Chốt tài liệu"
                          confirmLabel="Xác nhận chốt"
                          consequence="Khoá danh sách tài liệu hiện tại (vẫn huỷ chốt được trước hạn). Quá hạn nộp, hệ thống niêm phong vĩnh viễn và tự chụp commit nhánh mặc định."
                          disabled={data.artifacts.length === 0 || finalize.isPending}
                          pending={finalize.isPending}
                          onConfirm={() => finalize.mutateAsync()}
                        />
                      )}

                      {data.status === 'Finalized' && (
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => unfinalize.mutate()}
                          disabled={unfinalize.isPending}
                        >
                          {unfinalize.isPending ? 'Đang mở lại…' : 'Huỷ chốt'}
                        </Button>
                      )}
                    </div>
                  ) : undefined
                }
              >
                {compactSealed ? (
                  <details className="space-y-3">
                    <summary className="cursor-pointer py-3 text-sm font-medium">
                      Đã niêm phong · Xem chi tiết
                    </summary>
                    <SubmissionStatusList data={data} columns={2} />
                    {sealNote}
                  </details>
                ) : (
                  <SubmissionStatusList data={data} columns={2} />
                )}

                {(data.missingRequiredTags.length > 0 ||
                  !isLeader ||
                  (sealNote && !compactSealed)) && (
                  <div className="mt-4 space-y-2.5">
                    {data.missingRequiredTags.length > 0 && (
                      <Note dismissible icon={AlertTriangle}>
                        Thiếu tag bắt buộc:{' '}
                        <span className="font-medium">{data.missingRequiredTags.join(', ')}</span>.{' '}
                        {data.status === 'Sealed'
                          ? 'Bộ đã niêm phong với cờ thiếu tài liệu.'
                          : 'Vẫn chốt được, nhưng sẽ niêm phong với cờ thiếu tài liệu nếu chưa bổ sung.'}
                      </Note>
                    )}

                    {!isLeader && (
                      <Note dismissible icon={ShieldAlert}>
                        Chế độ chỉ đọc (Member) — chỉ Trưởng nhóm mới được tải lên và chốt niêm
                        phong.
                      </Note>
                    )}

                    {!compactSealed && sealNote}
                  </div>
                )}

                {finalize.error && (
                  <div className="mt-4">
                    <ProblemNotice flash error={finalize.error} messages={EVD_MESSAGES} />
                  </div>
                )}

                {unfinalize.error && (
                  <div className="mt-4">
                    <ProblemNotice flash error={unfinalize.error} messages={EVD_MESSAGES} />
                  </div>
                )}
              </Section>

              {/* Form tải tài liệu lên */}
              {canUpload && data.status === 'Draft' && (
                <Section
                  id="upload"
                  title="Tải lên tài liệu mới"
                  aside={
                    !showUploadForm ? (
                      <Button
                        type="button"
                        variant="create"
                        size="sm"
                        onClick={() => {
                          setShowUploadForm(true);
                          setClientError(null);
                          setUploadSuccess(false);
                        }}
                      >
                        <Plus className="size-4" aria-hidden="true" />
                        Thêm tài liệu
                      </Button>
                    ) : undefined
                  }
                >
                  {showUploadForm && (
                    <form onSubmit={handleUploadSubmit} className="space-y-4">
                      <div className="grid grid-cols-1 gap-4">
                        <Field label="Tag tài liệu" hint="Chọn loại báo cáo / tài liệu">
                          {(a) => (
                            <Select {...a} name="artifactTypeCode" required>
                              <option value="">-- Chọn tag --</option>
                              {artifactTypes.data?.map((t) => (
                                <option key={t.code} value={t.code}>
                                  {t.code} · {t.name}
                                </option>
                              ))}
                            </Select>
                          )}
                        </Field>

                        <Field
                          label="File đính kèm"
                          hint={`Hỗ trợ: ${ALLOWED_ARTIFACT_EXTENSIONS.join(' ')} (tối đa ${MAX_UPLOAD_MB} MB)`}
                        >
                          {(a) => (
                            <FileField
                              {...a}
                              name="file"
                              accept={ALLOWED_ARTIFACT_EXTENSIONS.join(',')}
                            />
                          )}
                        </Field>

                        <Field
                          label="Hoặc liên kết ngoài (URL)"
                          hint="Dành cho video demo hoặc slide trực tuyến"
                        >
                          {(a) => (
                            <Input
                              {...a}
                              name="externalUrl"
                              type="url"
                              placeholder="https://..."
                              maxLength={500}
                              className="h-9"
                            />
                          )}
                        </Field>

                        <Field label="Ghi chú thay đổi" hint="Tóm tắt nội dung phiên bản mới này">
                          {(a) => (
                            <Textarea
                              {...a}
                              name="changeNote"
                              maxLength={500}
                              rows={2}
                              placeholder="Ví dụ: Bổ sung biểu đồ luồng theo góp ý mốc trước..."
                            />
                          )}
                        </Field>
                      </div>

                      {clientError && (
                        <p role="alert" className="text-destructive text-sm font-medium">
                          {clientError}
                        </p>
                      )}

                      {upload.error && (
                        <ProblemNotice flash error={upload.error} messages={EVD_MESSAGES} />
                      )}

                      <div className="flex items-center gap-2 pt-2">
                        <UploadButton
                          variant="create"
                          type="submit"
                          pending={upload.isPending}
                          sent={sent}
                          className="h-9 px-4 font-medium"
                        >
                          Tải lên tài liệu
                        </UploadButton>
                        <Button
                          type="button"
                          variant="outline"
                          onClick={() => setShowUploadForm(false)}
                        >
                          Huỷ
                        </Button>
                      </div>
                    </form>
                  )}
                </Section>
              )}

              {uploadSuccess && (
                <ActionSuccess>
                  Đã tải lên tài liệu mới thành công. Phiên bản mới nhất đã được cập nhật.
                </ActionSuccess>
              )}
            </div>

            <div className="min-w-0 lg:col-span-7">
              <SubmissionArtifactsSection data={data} />
            </div>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
