import {
  Check,
  ChevronDown,
  ChevronRight,
  Download,
  ExternalLink,
  FileText,
  Link2,
} from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';

import { Missing, StatusTag } from '@/components/common/DataList';
import { Select } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
// ⚠ DEV-ONLY — gỡ dòng này cùng <DevSealButton> bên dưới: docs/dev-only-crud-endpoints.md
import { DevSealButton } from '@/dev/DevSealButton';
import { formatCount, formatDateTime, formatShortDateTime } from '@/lib/format';

import { downloadArtifactFile } from '../api/evd-api';
import { EVD_MESSAGES, SUBMISSION_STATUS_LABEL } from '../labels';
import type { Submission, SubmissionArtifact } from '../types';

function formatLockRemaining(lockAt: string, nowMs: number) {
  const diffMs = Date.parse(lockAt) - nowMs;
  if (Number.isNaN(diffMs)) return null;
  if (diffMs <= 0) {
    return { label: 'Đã quá hạn nộp', tone: 'alert' as const };
  }
  const totalMinutes = Math.floor(diffMs / 60_000);
  const days = Math.floor(totalMinutes / (60 * 24));
  const hours = Math.floor((totalMinutes % (60 * 24)) / 60);
  const minutes = totalMinutes % 60;

  if (days >= 1) {
    return {
      label: `Còn ${days} ngày ${hours} giờ`,
      tone: 'neutral' as const,
    };
  }
  if (hours >= 1) {
    return {
      label: `Còn ${hours} giờ ${minutes} phút`,
      tone: 'warning' as const,
    };
  }
  return {
    label: `Còn ${Math.max(1, minutes)} phút`,
    tone: 'alert' as const,
  };
}

/** Phần chỉ đọc của một bộ minh chứng — dùng chung bởi màn của nhóm (SCR-53) và của GVHD. */
export function SubmissionStatusList({ data, columns = 4 }: { data: Submission; columns?: 2 | 4 }) {
  const missingSet = useMemo(() => new Set(data.missingRequiredTags), [data.missingRequiredTags]);
  const [nowMs, setNowMs] = useState(() => Date.now());

  useEffect(() => {
    if (!data.lockAt || data.status === 'Sealed') return;
    const id = window.setInterval(() => setNowMs(Date.now()), 60_000);
    return () => window.clearInterval(id);
  }, [data.lockAt, data.status]);

  const countdown =
    data.lockAt && data.status !== 'Sealed' ? formatLockRemaining(data.lockAt, nowMs) : null;

  const totalRequired = data.requiredTags.length;
  const submittedRequired = Math.max(0, totalRequired - data.missingRequiredTags.length);
  const progressPct = totalRequired > 0 ? Math.round((submittedRequired / totalRequired) * 100) : 0;

  return (
    <div className="@container space-y-4">
      <div
        className={
          columns === 2
            ? 'grid grid-cols-1 gap-3 @sm:grid-cols-2'
            : 'grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4'
        }
      >
        <div className="border-border bg-muted/25 min-w-0 space-y-1.5 rounded-lg border p-3.5">
          <span className="text-muted-foreground block text-xs">Trạng thái</span>
          <div className="flex flex-wrap items-center gap-1.5">
            <StatusTag tone={data.status === 'Draft' ? 'warning' : 'success'}>
              {SUBMISSION_STATUS_LABEL[data.status]}
            </StatusTag>
            {/* Thuộc tính của bản đã niêm phong, không phải một trạng thái (SRS §3.1.5). */}
            {data.isIncomplete && <StatusTag tone="alert">Thiếu tài liệu</StatusTag>}
          </div>
          {data.finalizedAt && (
            <p className="figures text-muted-foreground text-xs">
              Chốt: {formatShortDateTime(data.finalizedAt)}
            </p>
          )}
        </div>

        <div className="border-border bg-muted/25 min-w-0 space-y-1.5 rounded-lg border p-3.5">
          <span className="text-muted-foreground block text-xs">Hạn nộp</span>
          {data.lockAt ? (
            <>
              <p className="figures text-sm font-medium">{formatDateTime(data.lockAt)}</p>
              {countdown && (
                <StatusTag tone={countdown.tone} className="figures">
                  {countdown.label}
                </StatusTag>
              )}
            </>
          ) : (
            <p className="text-sm">
              <Missing>Chưa chốt hạn</Missing>
            </p>
          )}
        </div>

        <div className="border-border bg-muted/25 min-w-0 space-y-1.5 rounded-lg border p-3.5">
          <span className="text-muted-foreground block text-xs">Tag bắt buộc</span>
          {totalRequired > 0 ? (
            <>
              <div className="flex items-baseline justify-between gap-2">
                <span className="figures text-sm font-semibold">
                  {formatCount(submittedRequired)}/{formatCount(totalRequired)} tag
                </span>
                <span className="figures text-muted-foreground text-xs">{progressPct}%</span>
              </div>
              <div
                className="bg-muted h-1.5 w-full overflow-hidden rounded-full"
                role="progressbar"
                aria-valuenow={submittedRequired}
                aria-valuemin={0}
                aria-valuemax={totalRequired}
                aria-label="Tiến độ tag bắt buộc"
              >
                <div
                  className="bg-primary h-full rounded-full transition-[width] duration-200"
                  style={{ width: `${progressPct}%` }}
                />
              </div>
            </>
          ) : (
            <p className="text-sm">
              <Missing>Không yêu cầu</Missing>
            </p>
          )}
        </div>

        <div className="border-border bg-muted/25 min-w-0 space-y-1.5 rounded-lg border p-3.5">
          <span className="text-muted-foreground block text-xs">Commit niêm phong</span>
          {data.commitSha ? (
            <details className="min-w-0">
              <summary className="figures cursor-pointer text-sm font-medium hover:underline">
                {data.commitSha.slice(0, 10)}…
              </summary>
              <code className="figures mt-1 block text-xs break-all">{data.commitSha}</code>
            </details>
          ) : (
            <p className="text-sm">
              <Missing>Chưa chụp commit</Missing>
            </p>
          )}
        </div>
      </div>

      {data.missingRequiredTags.length > 0 && (
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <span className="text-muted-foreground">Checklist:</span>
          <ul className="flex flex-wrap gap-1.5" aria-label="Danh sách tag bắt buộc">
            {data.requiredTags.map((tag) => {
              const isMissing = missingSet.has(tag);
              return (
                <li key={tag}>
                  <StatusTag tone={isMissing ? 'alert' : 'neutral'}>
                    {!isMissing && <Check className="size-3" aria-hidden="true" />}
                    {tag}
                  </StatusTag>
                </li>
              );
            })}
          </ul>
        </div>
      )}

      {/* ⚠ DEV-ONLY — chỉ có trong bản build dev, gỡ cùng bộ công cụ backend. */}
      <DevSealButton submissionId={data.id} isSealed={data.status === 'Sealed'} />
    </div>
  );
}

function ArtifactItem({
  artifact,
  showLatestBadge,
  showFinalBadge,
  compact = false,
  onDownload,
}: {
  artifact: SubmissionArtifact;
  showLatestBadge: boolean;
  showFinalBadge: boolean;
  compact?: boolean;
  onDownload: (artifact: SubmissionArtifact) => void;
}) {
  const Icon = artifact.hasFile ? FileText : Link2;

  return (
    <div
      className={
        compact ? 'min-w-0 space-y-1.5 py-2.5 text-sm' : 'min-w-0 space-y-2 py-3.5 text-sm'
      }
    >
      <div className="flex flex-wrap items-start justify-between gap-3 sm:flex-nowrap">
        <div className="flex min-w-0 flex-1 flex-wrap items-center gap-2">
          {!compact && (
            <Icon className="text-muted-foreground size-4 shrink-0" aria-hidden="true" />
          )}
          {!compact && (
            <span className="font-semibold break-words">{artifact.artifactTypeName}</span>
          )}
          {(compact || artifact.version > 1) && (
            <span className="figures bg-muted/60 rounded px-2 py-0.5 text-xs font-medium">
              v{artifact.version}
            </span>
          )}
          {showLatestBadge && <StatusTag tone="info">Mới nhất</StatusTag>}
          {showFinalBadge && <StatusTag tone="neutral">Bản chấm</StatusTag>}
        </div>

        <div className="flex shrink-0 flex-wrap items-center gap-2">
          {artifact.hasFile && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onDownload(artifact)}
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
              Mở liên kết
              <ExternalLink className="size-3" aria-hidden="true" />
            </a>
          )}
        </div>
      </div>

      <div className="text-muted-foreground flex flex-wrap items-center gap-x-3 gap-y-1 text-xs">
        <span>
          {artifact.uploadedByFullName} ·{' '}
          <span className="figures">{formatShortDateTime(artifact.createdAt)}</span>
        </span>
        {artifact.hasFile && (
          <details className="open:basis-full">
            <summary className="cursor-pointer hover:underline">Chi tiết tệp</summary>
            <p className="figures mt-1 break-all">
              {artifact.fileName}
              {artifact.sizeBytes !== null &&
                artifact.sizeBytes > 0 &&
                ` · ${
                  artifact.sizeBytes < 1024 * 1024
                    ? `${Math.max(1, Math.round(artifact.sizeBytes / 1024))} KB`
                    : `${(artifact.sizeBytes / (1024 * 1024)).toFixed(2)} MB`
                }`}
            </p>
            {artifact.sha256 && <code className="figures block break-all">{artifact.sha256}</code>}
          </details>
        )}
      </div>

      {artifact.changeNote && (
        <p className="text-muted-foreground text-xs break-words">
          <span className="text-foreground font-medium">Ghi chú:</span> {artifact.changeNote}
        </p>
      )}
    </div>
  );
}

/** Mọi phiên bản tài liệu của bộ, lọc theo tag (FR-EVD-02), tải về bằng tên do hệ thống sinh (FR-EVD-03). */
export function SubmissionArtifactsSection({ data }: { data: Submission }) {
  const [selectedTag, setSelectedTag] = useState<string>('ALL');
  const [expandedTags, setExpandedTags] = useState<Record<string, boolean>>({});
  const [downloadError, setDownloadError] = useState<unknown>(null);

  const filteredArtifacts = useMemo(() => {
    if (selectedTag === 'ALL') return data.artifacts;
    return data.artifacts.filter((a) => a.artifactTypeCode === selectedTag);
  }, [data.artifacts, selectedTag]);

  // Ở chế độ "Tất cả tag", gom nhóm theo tag để mỗi tag chỉ hiện 1 dòng mới nhất, bản cũ thu gọn.
  const groupedByTag = useMemo(() => {
    const map = new Map<string, SubmissionArtifact[]>();
    for (const item of data.artifacts) {
      const list = map.get(item.artifactTypeCode);
      if (list) list.push(item);
      else map.set(item.artifactTypeCode, [item]);
    }
    return Array.from(map.entries()).map(([code, list]) => {
      const sorted = [...list].sort((a, b) => b.version - a.version);
      return { code, latest: sorted[0]!, history: sorted.slice(1) };
    });
  }, [data.artifacts]);

  const handleDownload = async (artifact: SubmissionArtifact) => {
    setDownloadError(null);
    try {
      await downloadArtifactFile(artifact.id, artifact.downloadFileName);
    } catch (error) {
      setDownloadError(error);
    }
  };

  const toggleHistory = (code: string) =>
    setExpandedTags((prev) => ({ ...prev, [code]: !prev[code] }));

  const isSealed = data.status === 'Sealed';

  return (
    <Section
      id="artifacts"
      title={`Tài liệu đã nộp (${formatCount(data.artifacts.length)})`}
      aside={
        <div className="flex flex-wrap items-center gap-2">
          <label htmlFor="evd-tag-filter" className="text-muted-foreground text-xs">
            Lọc tag:
          </label>
          <Select
            id="evd-tag-filter"
            value={selectedTag}
            onChange={(e) => setSelectedTag(e.target.value)}
            className="h-9 w-auto min-w-[11rem] text-xs"
          >
            <option value="ALL">Tất cả tag ({data.artifacts.length})</option>
            {data.requiredTags.map((tag) => (
              <option key={tag} value={tag}>
                {tag}
              </option>
            ))}
            {Array.from(new Set(data.artifacts.map((a) => a.artifactTypeCode)))
              .filter((tag) => !data.requiredTags.includes(tag))
              .map((tag) => (
                <option key={tag} value={tag}>
                  {tag}
                </option>
              ))}
          </Select>
        </div>
      }
    >
      {downloadError !== null && (
        <ProblemNotice flash error={downloadError} messages={EVD_MESSAGES} className="mb-4" />
      )}
      {filteredArtifacts.length === 0 ? (
        <p className="text-muted-foreground border-border border-t py-6 text-sm">
          {selectedTag === 'ALL'
            ? 'Chưa có tài liệu nào được tải lên.'
            : `Chưa có tài liệu nào cho tag ${selectedTag}.`}
        </p>
      ) : selectedTag === 'ALL' ? (
        <div className="divide-border border-border divide-y border-y">
          {groupedByTag.map(({ code, latest, history }) => {
            const isExpanded = !!expandedTags[code];
            const hasMultiple = history.length > 0;
            return (
              <div key={code} className="min-w-0">
                <ArtifactItem
                  artifact={latest}
                  showLatestBadge={!isSealed && hasMultiple && latest.isLatestOfTag}
                  showFinalBadge={isSealed && latest.isFinal}
                  onDownload={(a) => void handleDownload(a)}
                />
                {hasMultiple && (
                  <div className="pb-3">
                    <button
                      type="button"
                      onClick={() => toggleHistory(code)}
                      aria-expanded={isExpanded}
                      className="text-muted-foreground hover:text-foreground inline-flex items-center gap-1 text-xs font-medium"
                    >
                      {isExpanded ? (
                        <ChevronDown className="size-3.5" aria-hidden="true" />
                      ) : (
                        <ChevronRight className="size-3.5" aria-hidden="true" />
                      )}
                      {isExpanded
                        ? 'Ẩn phiên bản cũ'
                        : `Xem ${formatCount(history.length)} phiên bản trước`}
                    </button>
                    {isExpanded && (
                      <div className="border-border divide-border mt-2 ml-3 divide-y border-l pl-4">
                        {history.map((oldItem) => (
                          <ArtifactItem
                            key={oldItem.id}
                            artifact={oldItem}
                            compact
                            showLatestBadge={false}
                            showFinalBadge={isSealed && oldItem.isFinal}
                            onDownload={(a) => void handleDownload(a)}
                          />
                        ))}
                      </div>
                    )}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      ) : (
        <div className="divide-border border-border divide-y border-y">
          {filteredArtifacts.map((artifact) => (
            <ArtifactItem
              key={artifact.id}
              artifact={artifact}
              showLatestBadge={!isSealed && artifact.isLatestOfTag}
              showFinalBadge={isSealed && artifact.isFinal}
              onDownload={(a) => void handleDownload(a)}
            />
          ))}
        </div>
      )}
    </Section>
  );
}
