import { useParams } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { SEVERITY_LABEL } from '@/features/ai/labels';
import type { AiFindingSeverity } from '@/features/ai/types';
import { useSubmission } from '@/features/evd/api/evd-api';
import { formatShortDateTime } from '@/lib/format';

import { useDossier, useExternalJudgments } from '../api/obs-api';
import { OBS_MESSAGES, REASON_LABEL } from '../labels';
import type { DossierIndustry } from '../types';

/**
 * SCR-41 — hồ sơ minh chứng đọc trước buổi (FR-OBS-08), chỉ bản đã niêm phong. Phần Industry chưa khoá
 * thì server trả `null`: hiện lời chờ, không có gì để che (BR-31).
 */
export function DossierPage() {
  const sessionId = Number(useParams().sessionId);
  const session = useExternalJudgments(sessionId);
  const submission = useSubmission(session.data?.roundId, session.data?.teamId);
  const dossier = useDossier(submission.data?.id);

  return (
    <Page
      title="Hồ sơ minh chứng"
      back={{ to: ROUTES.cncSession(sessionId), label: 'Phiên hội đồng' }}
      description="Sinh ra một lần sau niêm phong để mọi thành viên hội đồng đọc cùng một bản."
    >
      <Loaded query={dossier} rows={8} messages={OBS_MESSAGES}>
        {(d) => (
          <div className="space-y-10">
            <p className="text-sm">
              Nhóm {d.projectCode} · niêm phong {formatShortDateTime(d.sealedAt)}
              {d.commitSha && ` · commit ${d.commitSha.slice(0, 7)}`}
            </p>
            {d.isIncomplete && <Note dismissible>Bộ minh chứng chưa đủ tài liệu bắt buộc khi niêm phong.</Note>}

            <Section id="use-cases" title="Use case">
              <p className="text-sm">
                Đã khai {d.useCases.registeredCount} · hoàn thành {d.useCases.completedCount}
                {d.useCases.completionRate !== null && ` (${d.useCases.completionRate}%)`} · độ phức tạp
                trung bình trở lên {d.useCases.mediumCompletedCount} · khai hoàn thành nhưng chưa kiểm chứng{' '}
                {d.useCases.claimedButNotVerifiedCount}
              </p>
            </Section>

            <Section id="contributions" title="Bảng đóng góp">
              <ul className="divide-border divide-y text-sm">
                {d.contributions.map((r) => (
                  <li key={r.studentId} className="flex justify-between gap-4 py-2">
                    <span>
                      {r.studentName} — {r.roleTitle}
                    </span>
                    <span className="tabular-nums">{r.sharePercent}%</span>
                  </li>
                ))}
              </ul>
            </Section>

            <Section id="observations" title="Nhận định đã ghi">
              <ul className="divide-border divide-y text-sm">
                {d.observations.map((o, i) => (
                  <li key={i} className="py-2">
                    {o.claimCode} · {o.title} — {o.level ?? o.value ?? o.status}
                    {o.note && <span className="text-muted-foreground"> ({o.note})</span>}
                  </li>
                ))}
              </ul>
            </Section>

            <Section id="eligibility" title="Điều kiện cá nhân">
              <ul className="divide-border divide-y text-sm">
                {d.individualEligibility.map((s) => (
                  <li key={s.studentId} className="py-2">
                    {s.studentName} — {s.isEligible ? 'Đủ điều kiện' : 'Chưa đủ điều kiện'}
                    {s.reasonCodes.length > 0 && ` (${s.reasonCodes.map((c) => REASON_LABEL[c]).join('; ')})`}
                  </li>
                ))}
              </ul>
            </Section>

            <Section id="industry" title="Bằng chứng Industry">
              {d.industry === null ? (
                <Note>Được mở sau khi hội đồng khoá đánh giá.</Note>
              ) : (
                <div className="space-y-4">
                  {/* Ghi chú, không phải lỗi: chỉ nói phần nào trống, phần còn lại vẫn hiện. */}
                  {d.industry.unavailableReason && <Note>{d.industry.unavailableReason}</Note>}
                  {d.industry.observations.length > 0 && (
                    <ul className="divide-border divide-y text-sm">
                      {d.industry.observations.map((o, i) => (
                        <li key={i} className="py-2">
                          {o.claimCode} · {o.title} — {o.level ?? o.value ?? o.status}
                        </li>
                      ))}
                    </ul>
                  )}
                  <AiFindings findings={d.industry.aiFindings} />
                </div>
              )}
            </Section>
          </div>
        )}
      </Loaded>
    </Page>
  );
}

/**
 * FR-AI-03 qua FR-OBS-08: `[]` = AI đã chạy và không nêu gì; `null` = chưa có lần chạy thành công
 * (lý do ở `unavailableReason`). Gộp hai thứ là nói với hội đồng điều AI chưa từng kiểm (BR-34).
 */
function AiFindings({ findings }: { findings: DossierIndustry['aiFindings'] }) {
  if (findings === null) return null;
  return (
    <div className="space-y-2">
      <p className="text-sm font-medium">
        Phát hiện của AI{' '}
        <span className="text-muted-foreground text-xs font-normal">
          · do AI sinh, lần chạy thành công gần nhất
        </span>
      </p>
      {findings.length === 0 ? (
        <p className="text-muted-foreground text-sm">AI đã chạy và không nêu vấn đề nào.</p>
      ) : (
        <ul className="divide-border divide-y text-sm">
          {findings.map((f, i) => (
            <li key={i} className="flex gap-3 py-2">
              <StatusTag tone={f.severity === 'High' ? 'alert' : 'neutral'}>
                {SEVERITY_LABEL[f.severity as AiFindingSeverity] ?? f.severity}
              </StatusTag>
              <span className="min-w-0">
                <span className="figures text-muted-foreground">{f.checkKey}</span> · {f.summary}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
