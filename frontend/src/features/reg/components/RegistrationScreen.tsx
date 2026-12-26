import { Download, FilePlus2, Info, Lock, MessageSquareWarning } from 'lucide-react';
import { useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button, buttonVariants } from '@/components/ui/button';
import { MAX_UPLOAD_MB } from '@/constants/limits';
import { useRounds, useTeam, useTerms } from '@/features/acd/api/acd-api';
import { useUploadProgress } from '@/hooks/useUploadProgress';
import { formatCount, formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';

import {
  type FeatureInput,
  useCreateVersion,
  useDownloadRegistrationForm,
  usePatchVersion,
  useRegistrationVersion,
  useRegistrationVersions,
  useReviewVersion,
  useSubmitVersion,
  useTeamAccess,
  useUploadInitialVersion,
} from '../api/reg-api';
import { CHANGE_TYPE_LABEL, PRIORITY_LABEL, REG_MESSAGES, VERSION_STATUS_LABEL } from '../labels';
import type { RegistrationVersion, RegistrationVersionDetail } from '../types';
import { changeMissingReason, type ChangeRow, emptyFeature, toChangeInput } from '../version-rows';
import { ChangeEditor, FeatureEditor, RegistrationFileInput } from './VersionEditors';

/** Bản Nháp đã có `submittedAt` là bản GVHD vừa trả lại (docs/api/reg.md). */
const isReturned = (v: RegistrationVersion) => v.status === 'Draft' && v.submittedAt !== null;

function Timeline({
  versions,
  selected,
  onSelect,
}: {
  versions: RegistrationVersion[];
  selected: number | null;
  onSelect: (id: number) => void;
}) {
  return (
    <ol
      aria-label="Chuỗi phiên bản, mới nhất trước"
      className="record-scroll divide-border border-border divide-y border-y"
    >
      {versions.map((v) => (
        <li key={v.id}>
          <button
            type="button"
            aria-current={v.id === selected ? 'true' : undefined}
            onClick={() => onSelect(v.id)}
            className={cn(
              'hover:bg-accent flex w-full items-start gap-4 px-2 py-2.5 text-left',
              v.id === selected && 'bg-accent',
            )}
          >
            <span className="figures w-10 shrink-0 text-base font-semibold">{v.versionLabel}</span>
            <span className="min-w-0 flex-1 text-sm">
              <span className="flex flex-wrap items-center gap-2">
                <StatusTag
                  tone={
                    v.status === 'Baseline' ? 'success' : v.status === 'Draft' ? 'warning' : 'info'
                  }
                >
                  {VERSION_STATUS_LABEL[v.status]}
                </StatusTag>
                {isReturned(v) && <StatusTag tone="alert">Bị trả lại</StatusTag>}
              </span>
              <span className="figures text-muted-foreground mt-1 block text-xs">
                {formatCount(v.featureCount)} tính năng · {formatCount(v.changeCount)} thay đổi ·{' '}
                {formatDateTime(v.baselineAt ?? v.approvedAt ?? v.submittedAt ?? v.createdAt)}
              </span>
            </span>
          </button>
        </li>
      ))}
    </ol>
  );
}

function ReadOnlyDetail({ detail }: { detail: RegistrationVersionDetail }) {
  return (
    <div className="space-y-8">
      <div>
        <h3 className="text-sm font-semibold">Tính năng</h3>
        {detail.features.length === 0 ? (
          <p className="text-muted-foreground mt-2 text-sm">
            {detail.version.sequence === 1
              ? 'Phiếu gốc chỉ có file. Trưởng nhóm khai tính năng ở phiên bản sau.'
              : 'Chưa có tính năng nào.'}
          </p>
        ) : (
          <ul
            className="record-scroll divide-border border-border mt-2 divide-y border-y"
            aria-label="Tính năng của phiên bản"
            tabIndex={0}
          >
            {detail.features.map((f) => (
              <li
                key={f.id}
                className="grid gap-x-4 py-2 text-sm sm:grid-cols-[6rem_minmax(0,1fr)_auto]"
              >
                <span className="figures font-medium">{f.code}</span>
                <span className="min-w-0">
                  {f.title}
                  <span className="text-muted-foreground block text-xs">{f.actorName}</span>
                </span>
                <span className="flex gap-2 text-xs">
                  <StatusTag>{PRIORITY_LABEL[f.priority]}</StatusTag>
                  {f.isOutOfScope && <StatusTag>Ngoài phạm vi</StatusTag>}
                </span>
              </li>
            ))}
          </ul>
        )}
      </div>
      <div>
        <h3 className="text-sm font-semibold">Record of Changes</h3>
        {detail.changes.length === 0 ? (
          <p className="text-muted-foreground mt-2 text-sm">
            {detail.version.sequence === 1
              ? 'Phiếu gốc không có Record of Changes.'
              : 'Chưa có dòng nào.'}
          </p>
        ) : (
          <ol
            className="record-scroll divide-border border-border mt-2 divide-y border-y"
            aria-label="Thay đổi của phiên bản"
            tabIndex={0}
          >
            {detail.changes.map((c) => (
              <li
                key={c.id}
                className="grid gap-x-4 py-2 text-sm sm:grid-cols-[2rem_4rem_minmax(0,1fr)]"
              >
                <span className="figures text-muted-foreground">{c.sequence}</span>
                <span className="font-medium">{CHANGE_TYPE_LABEL[c.changeType]}</span>
                <span className="min-w-0">
                  {c.description}
                  <span className="text-muted-foreground block text-xs">
                    {c.reasonActionItemId ? (
                      <span className="figures">Mục cần xử lý #{c.reasonActionItemId}</span>
                    ) : null}
                    {c.reasonActionItemId && c.reference ? ' · ' : null}
                    {c.reference}
                  </span>
                </span>
              </li>
            ))}
          </ol>
        )}
      </div>
    </div>
  );
}

/** FR-REG-02, 03 · Leader sửa tính năng + Record of Changes của bản Nháp, rồi gửi GVHD kèm file. */
function DraftEditor({ detail }: { detail: RegistrationVersionDetail }) {
  const patch = usePatchVersion(detail.version.id);
  const submit = useSubmitVersion(detail.version.id);
  const [sent, trackUpload] = useUploadProgress();
  // Phiếu gốc thường chưa có tính năng nào, nên bản đầu tiên của nhóm mở sẵn một dòng trống.
  const [features, setFeatures] = useState<FeatureInput[]>(
    detail.features.length === 0
      ? [emptyFeature()]
      : detail.features.map(({ code, title, actorName, priority, isOutOfScope }) => ({
          code,
          title,
          actorName,
          priority,
          isOutOfScope,
        })),
  );
  const [changes, setChanges] = useState<ChangeRow[]>(
    detail.changes.map((c) => ({
      changeType: c.changeType,
      description: c.description,
      reasonActionItemId: c.reasonActionItemId ? String(c.reasonActionItemId) : '',
      reference: c.reference ?? '',
    })),
  );
  const [file, setFile] = useState<File | null>(null);
  const snapshot = JSON.stringify({ features, changes });
  const [savedSnapshot, setSavedSnapshot] = useState(snapshot);
  const unsaved = snapshot !== savedSnapshot;
  const badRow =
    patch.error instanceof ApiError && patch.error.code === 'REGISTRATION_CHANGE_REASON_REQUIRED'
      ? Number(patch.error.problem.sequence)
      : undefined;
  const invalid =
    features.length === 0 ||
    features.some((f) => !f.code.trim() || !f.title.trim() || !f.actorName.trim()) ||
    changes.some((c) => !c.description.trim() || changeMissingReason(c));

  return (
    <div className="space-y-8">
      <div>
        <h3 className="mb-2 text-sm font-semibold">Tính năng</h3>
        <p className="text-muted-foreground mb-3 max-w-[64ch] text-xs">
          Giữ nguyên mã của tính năng không đổi: use case gắn theo mã. Đổi mã là bỏ tính năng cũ và
          use case đang trỏ tới sẽ mất liên kết.
        </p>
        <FeatureEditor rows={features} onChange={setFeatures} />
      </div>
      <div>
        <h3 className="mb-3 text-sm font-semibold">Record of Changes</h3>
        <ChangeEditor rows={changes} onChange={setChanges} badRow={badRow} />
      </div>
      {patch.error && <ProblemNotice flash error={patch.error} messages={REG_MESSAGES} />}
      {patch.isSuccess && <ActionSuccess>Đã lưu bản nháp.</ActionSuccess>}
      <Button
        type="button"
        disabled={invalid || patch.isPending}
        onClick={() =>
          void patch
            .mutateAsync({
              features: features.map((f) => ({
                ...f,
                code: f.code.trim(),
                title: f.title.trim(),
                actorName: f.actorName.trim(),
              })),
              changes: changes.map(toChangeInput),
            })
            .then(
              () => setSavedSnapshot(snapshot),
              () => undefined,
            )
        }
      >
        Lưu bản nháp
      </Button>

      <div className="border-border space-y-3 border-t pt-6">
        <h3 className="text-sm font-semibold">Gửi GVHD duyệt</h3>
        <p className="text-muted-foreground max-w-[64ch] text-xs">
          Lưu bản nháp trước. File phiếu .docx hoặc .pdf, tối đa {MAX_UPLOAD_MB} MB. Mã SHA-256 giúp
          đối chiếu đúng bản đã gửi.
        </p>
        <label htmlFor="submit-file" className="sr-only">
          File phiếu đăng ký
        </label>
        <RegistrationFileInput id="submit-file" onChange={setFile} />
        <InlineConfirm
          variant="default"
          label="Gửi GVHD"
          confirmLabel="Gửi phiên bản"
          disabled={!file || invalid || unsaved || patch.isPending}
          consequence={`Gửi v${detail.version.versionLabel} kèm ${file?.name ?? 'file'}. Trong lúc GVHD xem, nhóm không sửa được; bị trả lại thì sửa tiếp.`}
          pending={submit.isPending}
          sent={sent}
          onConfirm={() => submit.mutateAsync({ file: file!, onUploadProgress: trackUpload() })}
        />
        {unsaved && (
          <p role="status" className="text-muted-foreground text-sm">
            Có thay đổi chưa lưu. Lưu bản nháp trước khi gửi GVHD.
          </p>
        )}
        {submit.error && <ProblemNotice flash error={submit.error} messages={REG_MESSAGES} />}
      </div>
    </div>
  );
}

/** FR-REG-04, 05 · GVHD duyệt / trả lại (kèm nhận xét) / chốt baseline. */
export function SupervisorActions({
  version,
  baselineDeadline,
  hasBaseline,
  review2Open,
}: {
  version: RegistrationVersion;
  baselineDeadline: string | null | undefined;
  hasBaseline: boolean;
  review2Open: boolean;
}) {
  const review = useReviewVersion(version.id);
  const [comment, setComment] = useState('');
  if (version.status !== 'Submitted' && (version.status !== 'Approved' || hasBaseline)) return null;

  return (
    <div className="border-border space-y-3 border-t pt-6">
      <h3 className="text-sm font-semibold">Việc của GVHD</h3>
      <div className="flex flex-wrap items-start gap-2">
        {version.status === 'Submitted' && (
          <>
            <InlineConfirm
              variant="default"
              label="Duyệt"
              confirmLabel={`Duyệt v${version.versionLabel}`}
              consequence="Phiên bản thành Đã duyệt. Sau đó có thể chốt làm baseline trước hạn của kỳ."
              pending={review.isPending}
              onConfirm={() => review.mutateAsync({ action: 'approve' })}
            />
            <InlineConfirm
              variant="destructive"
              label="Trả lại"
              confirmLabel="Trả lại cho nhóm"
              consequence="Phiên bản về Nháp để nhóm sửa. Nhận xét được giữ lại làm lịch sử."
              canConfirm={comment.trim().length > 0}
              pending={review.isPending}
              onConfirm={async () => {
                await review.mutateAsync({ action: 'return', comment: comment.trim() });
                setComment('');
              }}
            >
              <Field label="Nhận xét cho nhóm" hint="Bắt buộc, tối đa 2000 ký tự">
                {(a) => (
                  <Textarea
                    {...a}
                    rows={4}
                    maxLength={2000}
                    value={comment}
                    onChange={(e) => setComment(e.target.value)}
                  />
                )}
              </Field>
            </InlineConfirm>
          </>
        )}
        {version.status === 'Approved' && (
          <InlineConfirm
            variant="default"
            label="Chốt baseline"
            hold
            confirmLabel={`Giữ để chốt v${version.versionLabel} làm baseline`}
            disabled={!baselineDeadline || version.featureCount === 0}
            consequence={
              <>
                Mỗi nhóm một baseline. Sau khi chốt, phạm vi đóng: nhóm không tạo được phiên bản
                phiếu nào nữa, và mọi thành viên nhận thông báo.
                {baselineDeadline && (
                  <>
                    {' '}
                    Hạn của kỳ: <span className="figures">{formatDateTime(baselineDeadline)}</span>.
                  </>
                )}
              </>
            }
            pending={review.isPending}
            onConfirm={() => review.mutateAsync({ action: 'baseline' })}
          >
            {review2Open && (
              <Note icon={MessageSquareWarning}>
                Review 2 chưa đóng. Chốt bây giờ thì nhóm không sửa được phiếu theo góp ý của Review
                2 nữa, và không có cách mở lại.
              </Note>
            )}
          </InlineConfirm>
        )}
      </div>
      {version.status === 'Approved' && !baselineDeadline && (
        <p className="text-muted-foreground text-xs">
          Kỳ chưa đặt hạn chốt baseline — Program Manager đặt ở màn Kỳ học.
        </p>
      )}
      {version.status === 'Approved' && version.featureCount === 0 && (
        <p className="text-muted-foreground text-xs">
          Bản này chưa có tính năng nào nên chưa chốt baseline được. Trưởng nhóm khai tính năng ở
          phiên bản mới rồi gửi bạn duyệt.
        </p>
      )}
      {review.error && <ProblemNotice flash error={review.error} messages={REG_MESSAGES} />}
    </div>
  );
}

/** Tên file phiếu kèm nút tải — GVHD đọc file gốc trước khi duyệt (FR-REG-04). */
function FormFile({ id, fileName }: { id: number; fileName: string }) {
  const download = useDownloadRegistrationForm();
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
        <span className="min-w-0 break-all">{fileName}</span>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={download.isPending}
          onClick={() => download.mutate({ id, fileName })}
          className="h-8 gap-1.5 text-xs pointer-coarse:h-11"
        >
          <Download className="size-3.5" aria-hidden="true" />
          Tải về
        </Button>
      </div>
      {download.error && <ProblemNotice flash error={download.error} />}
    </div>
  );
}

function VersionPanel({
  id,
  canWrite,
  canReview,
  baselineDeadline,
  hasBaseline,
  review2Open,
}: {
  id: number;
  canWrite: boolean;
  canReview: boolean;
  baselineDeadline: string | null | undefined;
  hasBaseline: boolean;
  review2Open: boolean;
}) {
  const detail = useRegistrationVersion(id);
  return (
    <Loaded query={detail} rows={8}>
      {(d) => {
        const v = d.version;
        return (
          <div className="space-y-8">
            <dl className="border-border border-t">
              <Row label="Trạng thái">
                <StatusTag tone={statusTone(v.status)}>{VERSION_STATUS_LABEL[v.status]}</StatusTag>
                {isReturned(v) && ' · bị trả lại'}
              </Row>
              <Row label="File">
                {v.fileName ? (
                  <FormFile key={v.id} id={v.id} fileName={v.fileName} />
                ) : (
                  <Missing>Chưa gửi lần nào</Missing>
                )}
              </Row>
              <Row label="SHA-256">
                {v.sha256 ? (
                  <details className="text-xs">
                    <summary className="figures cursor-pointer">{v.sha256.slice(0, 12)}…</summary>
                    <span className="figures break-all">{v.sha256}</span>
                  </details>
                ) : (
                  <Missing />
                )}
              </Row>
              <Row label="Gửi lúc">
                {v.submittedAt ? (
                  <span className="figures">{formatDateTime(v.submittedAt)}</span>
                ) : (
                  <Missing />
                )}
              </Row>
              <Row label="Duyệt lúc">
                {v.approvedAt ? (
                  <span className="figures">{formatDateTime(v.approvedAt)}</span>
                ) : (
                  <Missing />
                )}
              </Row>
              <Row label="Baseline">
                {v.baselineAt ? (
                  <span className="figures">{formatDateTime(v.baselineAt)}</span>
                ) : (
                  <Missing>Chưa</Missing>
                )}
              </Row>
            </dl>
            {v.returnComment && (
              <Note icon={MessageSquareWarning}>
                <p className="font-medium">
                  Nhận xét của GVHD{v.status !== 'Draft' && ' (lần trả lại trước)'}
                </p>
                <p className="mt-1 whitespace-pre-line">{v.returnComment}</p>
              </Note>
            )}
            {v.sequence === 1 && (
              <Note dismissible icon={Lock}>
                Phiếu v1.0 là bản đã đăng ký với Nhà trường — không bao giờ sửa được.
              </Note>
            )}
            {canWrite && v.isEditable ? (
              <DraftEditor key={v.id + v.createdAt + v.changeCount} detail={d} />
            ) : (
              <ReadOnlyDetail detail={d} />
            )}
            {canReview && (
              <SupervisorActions
                version={v}
                baselineDeadline={baselineDeadline}
                hasBaseline={hasBaseline}
                review2Open={review2Open}
              />
            )}
          </div>
        );
      }}
    </Loaded>
  );
}

/** FR-REG-01 · PM hoặc GVHD nạp phiếu gốc v1.0 — vào thẳng Đã duyệt, không sửa được sau đó. */
function InitialUpload({ teamId }: { teamId: number }) {
  const upload = useUploadInitialVersion(teamId);
  const [sent, trackUpload] = useUploadProgress();
  const [file, setFile] = useState<File | null>(null);
  return (
    <div className="space-y-4">
      <Note icon={Info}>
        Nhóm chưa có phiếu gốc. Nạp file phiếu v1.0 đã đăng ký — bản này vào thẳng Đã duyệt và không
        sửa được. Trưởng nhóm khai tính năng ở phiên bản sau.
      </Note>
      <label htmlFor="v1-file" className="block text-sm font-medium">
        File phiếu v1.0
      </label>
      <RegistrationFileInput id="v1-file" onChange={setFile} />
      {upload.error && <ProblemNotice flash error={upload.error} messages={REG_MESSAGES} />}
      <InlineConfirm
        variant="create"
        label={
          <>
            <FilePlus2 aria-hidden="true" />
            Nạp phiếu v1.0
          </>
        }
        confirmLabel="Nạp phiếu"
        disabled={!file}
        consequence={`Nạp ${file?.name ?? 'file'} làm phiếu gốc v1.0. Mỗi nhóm chỉ nạp một lần, sau đó không thay file được.`}
        pending={upload.isPending}
        sent={sent}
        onConfirm={() => upload.mutateAsync({ file: file!, onUploadProgress: trackUpload() })}
      />
    </div>
  );
}

/**
 * Chuỗi phiên bản phiếu đăng ký của một nhóm — dùng chung cho SCR-33 (GVHD, PM) và SCR-50 (nhóm).
 * Nút nào hiện tuỳ phân công với chính nhóm này; server kiểm lại mọi thao tác.
 */
export function RegistrationScreen({ teamId }: { teamId: number }) {
  const access = useTeamAccess(teamId);
  const versions = useRegistrationVersions(teamId);
  const create = useCreateVersion(teamId);
  const team = useTeam(teamId);
  const terms = useTerms();
  const baselineDeadline = terms.data?.find((t) => t.id === team.data?.termId)?.baselineDeadline;
  const rounds = useRounds(team.data?.termId);
  const review2Open = !!rounds.data?.some(
    (r) => r.milestoneType === 'DesignReview' && r.status !== 'Closed',
  );
  const [selected, setSelected] = useState<number | null>(null);

  return (
    <Loaded
      query={versions}
      rows={6}
      messages={{ FORBIDDEN_ASSIGNMENT: 'Bạn không thuộc nhóm này và không phải GVHD của nhóm.' }}
    >
      {(list) => {
        const current = list.some((v) => v.id === selected) ? selected : (list[0]?.id ?? null);
        const pending = list.find((v) => v.status === 'Draft' || v.status === 'Submitted');
        const baseline = list.find((v) => v.status === 'Baseline');
        const isMemberOnly = !access.isLeader && !access.isSupervisor && !access.isPm;
        return (
          <div className="space-y-6">
            {isMemberOnly && (
              <div className="note">
                <Lock className="lucide shrink-0" aria-hidden="true" />
                <p className="text-sm font-medium">
                  Bạn là Member — chỉ Leader ghi được ở màn này. Bạn có quyền xem toàn bộ các phiên
                  bản và tiến độ duyệt của nhóm.
                </p>
              </div>
            )}
            <div className="grid grid-cols-1 items-start gap-6 xl:grid-cols-[minmax(21.5rem,1fr)_minmax(0,3fr)]">
              <Section
                id="versions"
                title="Phiên bản"
                aside={baseline ? `baseline v${baseline.versionLabel}` : 'chưa có baseline'}
              >
                {list.length === 0 ? (
                  access.isPm || access.isSupervisor ? (
                    <p className="text-muted-foreground text-sm">
                      Chưa có phiên bản nào. Nạp phiếu gốc ở bên cạnh.
                    </p>
                  ) : (
                    <p className="text-muted-foreground text-sm">
                      Nhóm chưa có phiếu gốc v1.0 — Program Manager hoặc GVHD sẽ nạp.
                    </p>
                  )
                ) : (
                  <Timeline versions={list} selected={current} onSelect={setSelected} />
                )}
                {(access.isLeader || access.isMember) && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    {access.isLeader && list.length > 0 && (
                      <Button
                        type="button"
                        variant="create"
                        size="sm"
                        disabled={!!pending || !!baseline || create.isPending}
                        onClick={() =>
                          void create.mutateAsync().then(
                            (d) => setSelected(d.version.id),
                            () => undefined,
                          )
                        }
                      >
                        <FilePlus2 aria-hidden="true" />
                        Tạo phiên bản mới
                      </Button>
                    )}
                    <a
                      href={`${import.meta.env.BASE_URL}templates/mau-phieu-dang-ky.docx`}
                      download="mau-phieu-dang-ky.docx"
                      className={buttonVariants({ variant: 'outline', size: 'sm' })}
                    >
                      <Download aria-hidden="true" />
                      Tải phiếu mẫu
                    </a>
                  </div>
                )}
                {access.isLeader && list.length > 0 && (
                  <div className="mt-2 space-y-2">
                    <p className="text-muted-foreground text-xs">
                      {baseline
                        ? `Đã chốt baseline v${baseline.versionLabel} — phạm vi đã đóng.`
                        : pending
                          ? `v${pending.versionLabel} đang ${pending.status === 'Draft' ? 'là nháp' : 'chờ GVHD'} — mỗi lúc chỉ một bản chưa chốt.`
                          : 'Tính năng được chép từ bản gần nhất; Record of Changes bắt đầu rỗng.'}
                    </p>
                    {create.error && (
                      <ProblemNotice flash error={create.error} messages={REG_MESSAGES} />
                    )}
                  </div>
                )}
              </Section>
              <Section
                id="version"
                title={
                  current ? `v${list.find((v) => v.id === current)?.versionLabel}` : 'Phiếu gốc'
                }
                className="min-w-0"
              >
                {current ? (
                  <VersionPanel
                    id={current}
                    canWrite={access.isLeader}
                    canReview={access.isSupervisor}
                    baselineDeadline={baselineDeadline}
                    hasBaseline={!!baseline}
                    review2Open={review2Open}
                  />
                ) : access.isPm || access.isSupervisor ? (
                  <InitialUpload teamId={teamId} />
                ) : (
                  <p className="text-muted-foreground text-sm">Chưa có gì để xem.</p>
                )}
              </Section>
            </div>
          </div>
        );
      }}
    </Loaded>
  );
}
