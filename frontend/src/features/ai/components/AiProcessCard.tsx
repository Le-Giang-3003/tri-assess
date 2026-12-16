import { StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';

import { useAiRunProcess } from '../api/ai-api';
import { AI_MESSAGES, CODE_EVIDENCE_LABEL, DROPPED_REASON_LABEL } from '../labels';
import type { AiCodeEvidence } from '../types';

const EVIDENCE_TONE: Record<AiCodeEvidence, 'success' | 'alert' | 'neutral'> = {
  Found: 'success',
  NotFound: 'alert',
  Unknown: 'neutral',
};

/**
 * FR-AI-05 — "AI đã làm gì" của một lần chạy: dữ liệu đã gửi, kiểm được hỏi hoặc bị bỏ, và kết luận code
 * của từng use case. Trả lời câu hỏi người xét hay hỏi: AI đọc những gì và dựa vào đâu.
 * `visible` theo BR-31: GVHD luôn; hội đồng chỉ sau khi khoá đánh giá.
 */
export function AiProcessCard({ runId, visible }: { runId: number; visible: boolean }) {
  const process = useAiRunProcess(runId, visible);
  if (!visible) return null;
  return (
    <Loaded query={process} messages={AI_MESSAGES}>
      {(p) => (
        <details className="border-border rounded-lg border px-4 py-3 text-sm">
          <summary className="cursor-pointer font-medium">
            AI đã làm gì · {p.useCaseCount} use case · {p.codeFileCount} file code ·{' '}
            {p.documents.length} tài liệu
          </summary>
          <div className="mt-3 space-y-4">
            <p className="text-muted-foreground">
              AI chỉ thấy <b>tên file</b> của mã nguồn, không thấy nội dung code. Với tài liệu, AI đọc được
              .docx, .pdf và .md (có giới hạn độ dài). AI không đánh giá cá nhân nào — email và mã sinh
              viên bị bỏ khỏi dữ liệu gửi đi.
            </p>

            {p.documents.length > 0 && (
              <section aria-label="Tài liệu đã gửi">
                <h4 className="mb-1 font-medium">Tài liệu</h4>
                <ul className="flex flex-wrap gap-2">
                  {p.documents.map((d) => (
                    <li key={d.type}>
                      <StatusTag tone={d.contentRead ? 'success' : 'neutral'}>
                        {d.type}: {d.contentRead ? 'đã đọc nội dung' : 'chưa đọc được'}
                      </StatusTag>
                    </li>
                  ))}
                </ul>
              </section>
            )}

            {(p.droppedChecks.length > 0 || p.askedChecks.some((c) => c.skipped)) && (
              <section aria-label="Kiểm không có kết quả">
                <h4 className="mb-1 font-medium">Kiểm chưa có kết quả</h4>
                <ul className="space-y-1">
                  {p.droppedChecks.map((c) => (
                    <li key={c.claimCode}>
                      <b>{c.claimCode}</b>: không hỏi AI vì {DROPPED_REASON_LABEL[c.reason]}.
                    </li>
                  ))}
                  {p.askedChecks
                    .filter((c) => c.skipped)
                    .map((c) => (
                      <li key={c.claimCode}>
                        <b>{c.claimCode}</b>: AI không kết luận được từ dữ liệu có sẵn.
                      </li>
                    ))}
                </ul>
                <p className="text-muted-foreground mt-1">
                  Những kiểm này hiện là &ldquo;thiếu bằng chứng&rdquo;, không phải lỗi của nhóm.
                </p>
              </section>
            )}

            {p.useCases.length > 0 && (
              <section aria-label="Code theo từng use case">
                <h4 className="mb-1 font-medium">Code theo từng use case</h4>
                {!p.useCases.some((u) => u.judgedByThisRun) && (
                  <p className="text-muted-foreground mb-1">
                    Lần chạy này không kết luận về use case nào; trạng thái dưới đây (nếu có) là kết quả của lần
                    chạy trước.
                  </p>
                )}
                <ul
                  className="record-scroll divide-border divide-y"
                  aria-label="Trạng thái code của từng use case"
                  tabIndex={0}
                >
                  {p.useCases.map((u) => (
                    <li key={u.code} className="flex flex-wrap items-center gap-2 py-1.5">
                      <b>{u.code}</b>
                      <span className="min-w-0 flex-1">{u.name}</span>
                      <StatusTag tone={EVIDENCE_TONE[u.codeEvidence]}>
                        {CODE_EVIDENCE_LABEL[u.codeEvidence]}
                      </StatusTag>
                      {p.useCases.some((x) => x.judgedByThisRun) && !u.judgedByThisRun && u.codeEvidence !== 'Unknown' && (
                        <span className="text-muted-foreground">(từ lần chạy khác)</span>
                      )}
                    </li>
                  ))}
                </ul>
                <p className="text-muted-foreground mt-1">
                  &ldquo;Chưa đủ căn cứ&rdquo; khác &ldquo;Không thấy code&rdquo;: AI chưa có đủ dữ liệu để
                  nói có hay không.
                </p>
              </section>
            )}
          </div>
        </details>
      )}
    </Loaded>
  );
}
