import { Download, ExternalLink } from 'lucide-react';
import { useMemo, useState } from 'react';

import { Missing, Row, StatusTag } from '@/components/common/DataList';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { formatCount, formatDateTime } from '@/lib/format';

import { downloadArtifactFile } from '../api/evd-api';
import { SUBMISSION_STATUS_LABEL } from '../labels';
import type { Submission, SubmissionArtifact } from '../types';

/** Phần chỉ đọc của một bộ minh chứng — dùng chung bởi màn của nhóm (SCR-53) và của GVHD. */
export function SubmissionStatusList({ data }: { data: Submission }) {
  return (
    <dl className="border-border border-t">
      <Row label="Trạng thái">
        <span className="flex flex-wrap items-center gap-2">
          <StatusTag tone={data.status === 'Draft' ? 'strong' : 'neutral'}>
            {SUBMISSION_STATUS_LABEL[data.status]}
          </StatusTag>
          {/* Thuộc tính của bản đã niêm phong, không phải một trạng thái (SRS §3.1.5). */}
          {data.isIncomplete && <StatusTag tone="alert">Thiếu tài liệu bắt buộc</StatusTag>}
        </span>
      </Row>
      <Row label="Hạn nộp">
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
  );
}

const handleDownload = async (artifact: SubmissionArtifact) => {
  try {
    await downloadArtifactFile(artifact.id, artifact.downloadFileName);
  } catch {
    // apiDownload handles Blob reading or alert
  }
};

/** Mọi phiên bản tài liệu của bộ, lọc theo tag (FR-EVD-02), tải về bằng tên do hệ thống sinh (FR-EVD-03). */
export function SubmissionArtifactsSection({ data }: { data: Submission }) {
  const [selectedTag, setSelectedTag] = useState<string>('ALL');

  const filteredArtifacts = useMemo(() => {
    if (selectedTag === 'ALL') return data.artifacts;
    return data.artifacts.filter((a) => a.artifactTypeCode === selectedTag);
  }, [data.artifacts, selectedTag]);

  return (
    <Section
      id="artifacts"
      title="Danh sách tài liệu đã nộp"
      aside={
        <div className="flex items-center gap-2">
          <span className="text-muted-foreground text-xs">Lọc theo tag:</span>
          <select
            value={selectedTag}
            onChange={(e) => setSelectedTag(e.target.value)}
            aria-label="Lọc theo tag"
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
                {artifact.fileName && <span className="figures">File: {artifact.fileName}</span>}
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
  );
}
