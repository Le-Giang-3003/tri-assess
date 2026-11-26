import { Note } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { OUTCOME_LABEL } from '@/features/tri/labels';
import { useRoundPicker } from '@/hooks/useRoundPicker';
import { formatCount, formatDateTime } from '@/lib/format';

import { useRoundProgress } from '../api/rpt-api';
import { ExportPanel } from '../components/ExportPanel';
import { RPT_MESSAGES } from '../labels';
import type { RoundProgress } from '../types';

function Stat({ label, value, strong }: { label: string; value: number; strong?: boolean }) {
  return (
    <div className="border-border border-b py-2">
      <dt className="text-muted-foreground text-sm">{label}</dt>
      <dd className={`figures ${strong ? 'text-2xl font-semibold' : 'text-lg'}`}>
        {formatCount(value)}
      </dd>
    </div>
  );
}

function Group({ id, title, children }: { id: string; title: string; children: React.ReactNode }) {
  return (
    <Section id={id} title={title} className="scroll-mt-24">
      <dl className="grid grid-cols-2 gap-x-6 sm:grid-cols-3">{children}</dl>
    </Section>
  );
}

function Body({ p }: { p: RoundProgress }) {
  const { slots: s, submissions: b, observations: o, conflicts: c, decisions: d } = p;
  return (
    <div className="space-y-8">
      <p className="text-muted-foreground text-sm">
        {formatCount(p.totalTeams)} nhóm · cập nhật {formatDateTime(p.generatedAt)}
      </p>
      <section
        aria-labelledby="progress-attention"
        className="border-border bg-muted/30 rounded-lg border p-4 sm:p-6"
      >
        <h2 id="progress-attention" className="text-lg font-semibold">
          Cần xử lý
        </h2>
        <dl className="mt-2 grid grid-cols-2 gap-x-5 lg:grid-cols-4">
          <Stat label="Nhóm chưa xếp lượt" value={s.teamsUnscheduled} strong />
          <Stat label="Nhóm thiếu minh chứng" value={b.missing} strong />
          <Stat label="Nhận định xung đột" value={c.conflict} strong />
          <Stat label="Quyết định chờ ký" value={d.pendingApproval} strong />
        </dl>
      </section>
      <div className="border-border rounded-lg border p-4 sm:p-6">
        <h2 className="text-lg font-semibold">Theo dõi theo giai đoạn</h2>
        <nav aria-label="Giai đoạn đánh giá" className="mt-3 flex flex-wrap gap-2">
          {[
            ['schedule', 'Xếp lịch'],
            ['evidence', 'Minh chứng'],
            ['evaluation', 'Đánh giá'],
            ['publication', 'Công bố'],
          ].map(([id, title]) => (
            <a
              key={id}
              href={'#' + id}
              className="border-border hover:bg-accent rounded-md border px-3 py-2 text-sm"
            >
              {title}
            </a>
          ))}
        </nav>
        {p.totalTeams > 0 && (
          <>
            <label htmlFor="scheduled-teams" className="mt-4 block text-sm">
              Đã xếp lịch cho {formatCount(s.teamsScheduled)}/{formatCount(p.totalTeams)} nhóm
            </label>
            <progress
              id="scheduled-teams"
              className="accent-primary mt-2 w-full max-w-xl"
              value={s.teamsScheduled}
              max={p.totalTeams}
            />
          </>
        )}
      </div>
      <Group id="schedule" title="Lịch hội đồng">
        <Stat label="Nhóm chưa xếp lượt" value={s.teamsUnscheduled} strong />
        <Stat label="Nhóm đã xếp" value={s.teamsScheduled} />
        <Stat label="Slot hội đồng" value={s.councilSlots} />
        <Stat label="Lượt đã lên lịch" value={s.sessionsScheduled} />
        <Stat label="Đang diễn ra" value={s.sessionsInProgress} />
        <Stat label="Đã xong" value={s.sessionsCompleted} />
        <Stat label="Đã huỷ" value={s.sessionsCancelled} />
      </Group>
      <Group id="evidence" title="Bộ minh chứng">
        <Stat label="Chưa có bộ nào" value={b.missing} strong />
        <Stat label="Nháp" value={b.draft} />
        <Stat label="Đã chốt" value={b.finalized} />
        <Stat label="Đã niêm phong" value={b.sealed} />
      </Group>
      <Group id="evaluation" title="Quan sát theo trụ">
        <Stat label="Internal" value={o.internal} />
        <Stat label="External" value={o.external} />
        <Stat label="Industry" value={o.industry} />
      </Group>
      <Group id="claims" title="Nhận định">
        <Stat label="Xung đột" value={c.conflict} strong />
        <Stat label="Chờ nguồn" value={c.pending} />
        <Stat label="Một nguồn" value={c.singleSource} />
        <Stat label="Đồng thuận" value={c.consistent} />
        <Stat label="Đã chốt" value={c.resolved} />
        <Stat label="Thiếu bằng chứng" value={c.insufficientEvidence} />
      </Group>
      <Group id="publication" title="Quyết định">
        <Stat label="Chưa soạn" value={d.missing} strong />
        <Stat label="Nháp" value={d.draft} />
        <Stat label="Chờ ký" value={d.pendingApproval} />
        <Stat label="Đã duyệt" value={d.approved} />
        <Stat label="Đã công bố" value={d.published} />
        <Stat label="Công bố trễ" value={d.publishedLate} />
        <Stat label="Mục bắt buộc còn mở" value={d.openMandatoryActionItems} />
      </Group>
      <Group id="outcomes" title="Kết luận đã công bố">
        {p.outcomes.map((x) => (
          <Stat key={x.outcome} label={OUTCOME_LABEL[x.outcome]} value={x.teams} />
        ))}
      </Group>
    </div>
  );
}

/** SCR-27 — tiến độ của một mốc (FR-RPT-01) và xuất tổng hợp mốc (FR-RPT-02). */
export function ProgressPage() {
  const { roundId, picker } = useRoundPicker(['Reviewing', 'Scheduling']);
  const progress = useRoundProgress(roundId);
  return (
    <Page title="Tiến độ mốc" actions={picker}>
      {roundId ? (
        <div className="space-y-10">
          <Loaded query={progress} messages={RPT_MESSAGES}>
            {(p) => <Body p={p} />}
          </Loaded>
          <Section
            id="export"
            title="Xuất tổng hợp mốc"
            hint="Chỉ gồm quyết định đã công bố; nhóm chưa công bố không có dòng."
          >
            <ExportPanel type="RoundSummary" scope={{ roundId }} />
          </Section>
        </div>
      ) : (
        <Note>Chưa có mốc nào.</Note>
      )}
    </Page>
  );
}
