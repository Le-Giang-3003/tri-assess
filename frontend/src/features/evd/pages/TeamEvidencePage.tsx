import {
  AlertTriangle,
  CheckCircle2,
  Download,
  ExternalLink,
  Lock,
  Plus,
  ShieldAlert,
} from 'lucide-react';
import { type FormEvent, useMemo, useState } from 'react';
import { useParams } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam } from '@/hooks/useMyTeam';
import { formatCount, formatDateTime } from '@/lib/format';
import { formText } from '@/lib/utils';

import {
  downloadArtifactFile,
  useArtifactTypes,
  useFinalizeSubmission,
  useSubmission,
  useUnfinalizeSubmission,
  useUploadArtifact,
} from '../api/evd-api';
import { EVD_MESSAGES, SUBMISSION_STATUS_LABEL } from '../labels';
import { ALLOWED_ARTIFACT_EXTENSIONS, MAX_ARTIFACT_BYTES, type SubmissionArtifact } from '../types';

export default function TeamEvidencePage() {
  const params = useParams();
  const working = useWorkingRound(['Submission', 'Scheduling', 'SlotRegistration']);
  const roundId = Number(params.roundId) || working.targetRound?.id || 0;
  const { me, team } = useMyTeam();

  const submission = useSubmission(roundId, team?.teamId);
  const artifactTypes = useArtifactTypes(false);

  const upload = useUploadArtifact(roundId, team?.teamId ?? 0);
  const finalize = useFinalizeSubmission(submission.data?.id ?? 0);
  const unfinalize = useUnfinalizeSubmission(submission.data?.id ?? 0);

  const [selectedTag, setSelectedTag] = useState<string>('ALL');
  const [showUploadForm, setShowUploadForm] = useState(false);
  const [clientError, setClientError] = useState<string | null>(null);
  const [uploadSuccess, setUploadSuccess] = useState(false);

  const isLeader = team?.isLeader ?? false;
  const sub = submission.data;
  const canUpload = (sub?.canUpload ?? false) && isLeader;

  const handleDownload = async (artifact: SubmissionArtifact) => {
    try {
      await downloadArtifactFile(artifact.id, artifact.downloadFileName);
    } catch {
      // apiDownload handles Blob reading or alert
    }
  };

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
      if (file.size > MAX_ARTIFACT_BYTES) {
        setClientError('File vượt quá giới hạn 50 MB.');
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
      },
      {
        onSuccess: () => {
          setUploadSuccess(true);
          setShowUploadForm(false);
        },
      },
    );
  };

  const filteredArtifacts = useMemo(() => {
    const list = sub?.artifacts ?? [];
    if (selectedTag === 'ALL') return list;
    return list.filter((a) => a.artifactTypeCode === selectedTag);
  }, [sub?.artifacts, selectedTag]);

  if (me.isLoading) {
    return (
      <Page title="Nộp minh chứng" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        <Skeleton rows={6} />
      </Page>
    );
  }

  if (!team) {
    return (
      <Page title="Nộp minh chứng" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        <Note>Bạn chưa thuộc nhóm nào trong kỳ hiện tại.</Note>
      </Page>
    );
  }

  // Không có mốc → query bị tắt (`enabled`) và `Loaded` sẽ quay Skeleton mãi; nói thẳng thay vì thế.
  if (!roundId) {
    return (
      <Page title="Nộp minh chứng" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        {working.isLoading ? (
          <Skeleton rows={6} />
        ) : working.error ? (
          <ProblemNotice
            error={working.error}
            action={<RetryButton what="mốc đánh giá" onRetry={working.refetch} />}
          />
        ) : (
          <Note>Kỳ hiện tại chưa có mốc nào. Program Manager tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
        )}
      </Page>
    );
  }

  return (
    <Page
      title={sub ? `Minh chứng · ${sub.projectCode} · ${sub.roundName}` : 'Nộp minh chứng'}
      description="Quản lý và nộp các tài liệu minh chứng theo tag bắt buộc của mốc. Tài liệu tải lên sẽ được niêm phong tại thời điểm LockAt."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={submission} rows={8}>
        {(data) => (
          <div className="space-y-8">
            <Section id="overview" title="Tình trạng bộ minh chứng">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <span className="flex flex-wrap items-center gap-2">
                    <StatusTag tone={data.status === 'Draft' ? 'strong' : 'neutral'}>
                      {SUBMISSION_STATUS_LABEL[data.status]}
                    </StatusTag>
                    {/* Thuộc tính của bản đã niêm phong, không phải một trạng thái (SRS §3.1.6). */}
                    {data.isIncomplete && (
                      <StatusTag tone="alert">Thiếu tài liệu bắt buộc</StatusTag>
                    )}
                  </span>
                </Row>
                <Row label="Hạn nộp (LockAt)">
                  {data.lockAt ? (
                    <span className="figures">{formatDateTime(data.lockAt)}</span>
                  ) : (
                    <Missing>Chưa chốt hạn</Missing>
                  )}
                </Row>
                <Row label="Tag bắt buộc">
                  <span className="figures">
                    {data.missingRequiredTags.length === 0
                      ? `Đã đủ ${formatCount(data.requiredTags.length)}/${formatCount(data.requiredTags.length)}`
                      : `Thiếu ${formatCount(data.missingRequiredTags.length)}/${formatCount(data.requiredTags.length)}`}
                  </span>
                </Row>
                <Row label="Commit niêm phong">
                  {data.commitSha ? (
                    <span className="figures">{data.commitSha.slice(0, 10)}</span>
                  ) : (
                    <Missing>Chưa chụp commit</Missing>
                  )}
                </Row>
              </dl>

              {data.missingRequiredTags.length > 0 && (
                <div className="mt-4">
                  <Note icon={AlertTriangle}>
                    Nhóm còn thiếu các tag bắt buộc của mốc:{' '}
                    <span className="font-medium">{data.missingRequiredTags.join(', ')}</span>. Bạn
                    vẫn có thể chốt danh sách, nhưng bộ minh chứng sẽ bị niêm phong với cờ
                    &quot;Thiếu tài liệu bắt buộc&quot;.
                  </Note>
                </div>
              )}

              {!isLeader && (
                <div className="mt-4">
                  <Note icon={ShieldAlert}>
                    Bạn đang xem với tư cách thành viên nhóm (Member). Chỉ Trưởng nhóm (Leader) mới
                    có quyền tải tài liệu và chốt niêm phong.
                  </Note>
                </div>
              )}

              {data.status === 'Sealed' && (
                <div className="mt-4">
                  <Note icon={Lock}>
                    Bộ minh chứng đã được niêm phong vĩnh viễn vào lúc{' '}
                    <span className="figures">
                      {data.sealedAt ? formatDateTime(data.sealedAt) : ''}
                    </span>
                    . Mọi thay đổi đều đã bị khoá.
                  </Note>
                </div>
              )}

              {isLeader && data.canUpload && (
                <div className="flex flex-wrap items-center gap-3 pt-4">
                  {data.status === 'Draft' && (
                    <InlineConfirm
                      label="Chốt tài liệu (Finalize)"
                      confirmLabel="Xác nhận chốt tài liệu"
                      consequence="Chốt danh sách tài liệu minh chứng để sẵn sàng niêm phong. Sau khi chốt, nhóm vẫn có thể huỷ chốt trước hạn nộp (LockAt). Tại thời điểm LockAt, hệ thống sẽ tự động niêm phong vĩnh viễn và chụp commit code từ nhánh mặc định."
                      disabled={data.artifacts.length === 0 || finalize.isPending}
                      pending={finalize.isPending}
                      onConfirm={() => finalize.mutateAsync()}
                    />
                  )}

                  {data.status === 'Finalized' && (
                    <Button
                      type="button"
                      variant="outline"
                      onClick={() => unfinalize.mutate()}
                      disabled={unfinalize.isPending}
                      className="h-9 px-3"
                    >
                      {unfinalize.isPending ? 'Đang mở lại…' : 'Huỷ chốt (để tải thêm)'}
                    </Button>
                  )}
                </div>
              )}

              {finalize.error && (
                <div className="mt-4">
                  <ProblemNotice error={finalize.error} messages={EVD_MESSAGES} />
                </div>
              )}

              {unfinalize.error && (
                <div className="mt-4">
                  <ProblemNotice error={unfinalize.error} messages={EVD_MESSAGES} />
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
                      variant="outline"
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
                  <form
                    onSubmit={handleUploadSubmit}
                    className="border-border max-w-[800px] space-y-4 rounded-lg border p-5"
                  >
                    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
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
                        hint={`Hỗ trợ: ${ALLOWED_ARTIFACT_EXTENSIONS.join(' ')} (tối đa 50 MB)`}
                      >
                        {(a) => (
                          <Input
                            {...a}
                            type="file"
                            name="file"
                            accept={ALLOWED_ARTIFACT_EXTENSIONS.join(',')}
                            className="h-9"
                          />
                        )}
                      </Field>

                      <Field
                        label="Hoặc liên kết ngoài (URL)"
                        hint="Dành cho video demo hoặc slide trực tuyến"
                        className="sm:col-span-2"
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

                      <Field
                        label="Ghi chú thay đổi"
                        hint="Tóm tắt nội dung phiên bản mới này"
                        className="sm:col-span-2"
                      >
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
                      <p className="text-destructive text-sm font-medium">{clientError}</p>
                    )}

                    {upload.error && <ProblemNotice error={upload.error} messages={EVD_MESSAGES} />}

                    <div className="flex items-center gap-2 pt-2">
                      <Button
                        type="submit"
                        disabled={upload.isPending}
                        className="h-9 px-4 font-medium"
                      >
                        {upload.isPending ? 'Đang tải lên…' : 'Tải lên tài liệu'}
                      </Button>
                      <Button
                        type="button"
                        variant="outline"
                        onClick={() => setShowUploadForm(false)}
                        className="h-9 px-3"
                      >
                        Huỷ
                      </Button>
                    </div>
                  </form>
                )}
              </Section>
            )}

            {uploadSuccess && (
              <Note icon={CheckCircle2}>
                Đã tải lên tài liệu mới thành công. Phiên bản mới nhất đã được cập nhật.
              </Note>
            )}

            {/* Danh sách tài liệu */}
            <Section
              id="artifacts"
              title="Danh sách tài liệu đã nộp"
              aside={
                <div className="flex items-center gap-2">
                  <span className="text-muted-foreground text-xs">Lọc theo tag:</span>
                  <select
                    value={selectedTag}
                    onChange={(e) => setSelectedTag(e.target.value)}
                    className="border-input rounded border bg-transparent px-2 py-1 text-xs"
                  >
                    <option value="ALL">Tất cả tag ({data.artifacts.length})</option>
                    {data.requiredTags.map((tag) => (
                      <option key={tag} value={tag}>
                        {tag} (bắt buộc)
                      </option>
                    ))}
                    {Array.from(new Set(data.artifacts.map((a) => a.artifactTypeCode)))
                      .filter((tag) => !data.requiredTags.includes(tag))
                      .map((tag) => (
                        <option key={tag} value={tag}>
                          {tag}
                        </option>
                      ))}
                  </select>
                </div>
              }
            >
              {filteredArtifacts.length === 0 ? (
                <p className="text-muted-foreground border-border border-t py-6 text-sm">
                  {selectedTag === 'ALL'
                    ? 'Chưa có tài liệu nào được tải lên.'
                    : `Chưa có tài liệu nào cho tag ${selectedTag}.`}
                </p>
              ) : (
                <div className="divide-border border-border divide-y border-y">
                  {filteredArtifacts.map((artifact) => (
                    <div key={artifact.id} className="space-y-2 py-4 text-sm">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-semibold">{artifact.artifactTypeName}</span>
                          <StatusTag tone="neutral">{artifact.artifactTypeCode}</StatusTag>
                          <span className="figures bg-muted/60 rounded px-2 py-0.5 text-xs font-medium">
                            v{artifact.version}
                          </span>
                          {artifact.isLatestOfTag && <StatusTag tone="strong">Mới nhất</StatusTag>}
                          {artifact.isFinal && <StatusTag tone="neutral">Bản chấm</StatusTag>}
                        </div>

                        <div className="flex items-center gap-2">
                          {artifact.hasFile && (
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => void handleDownload(artifact)}
                              className="h-8 gap-1.5 text-xs"
                            >
                              <Download className="size-3.5" aria-hidden="true" />
                              Tải về
                            </Button>
                          )}
                          {artifact.externalUrl && (
                            <a
                              href={artifact.externalUrl}
                              target="_blank"
                              rel="noopener noreferrer"
                              className="text-primary inline-flex items-center gap-1 text-xs underline underline-offset-2 hover:no-underline"
                            >
                              Liên kết
                              <ExternalLink className="size-3" aria-hidden="true" />
                            </a>
                          )}
                        </div>
                      </div>

                      <div className="text-muted-foreground flex flex-wrap items-center gap-x-4 gap-y-1 text-xs">
                        {artifact.fileName && (
                          <span className="figures">File: {artifact.fileName}</span>
                        )}
                        {artifact.sizeBytes && (
                          <span className="figures">
                            {(artifact.sizeBytes / (1024 * 1024)).toFixed(2)} MB
                          </span>
                        )}
                        {artifact.sha256 && (
                          <span className="figures">SHA: {artifact.sha256.slice(0, 12)}…</span>
                        )}
                        <span>
                          Nạp bởi: {artifact.uploadedByFullName} vào{' '}
                          <span className="figures">{formatDateTime(artifact.createdAt)}</span>
                        </span>
                      </div>

                      {artifact.changeNote && (
                        <p className="bg-muted/30 text-muted-foreground rounded p-2 text-xs">
                          <span className="text-foreground font-medium">Ghi chú:</span>{' '}
                          {artifact.changeNote}
                        </p>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </Section>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
