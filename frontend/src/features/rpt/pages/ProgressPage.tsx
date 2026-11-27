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
      <dd className={`figures ${strong ? 'text-2xl font-semibold' : 'text-lg'}`}>{formatCount(value)}</dd>
    </div>
  );
}

function Group({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <Section id={title} title={title}>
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
      {s.teamsUnscheduled > 0 && (
        <Note dismissible>{s.teamsUnscheduled} nhóm chưa có lượt hội đồng — việc cần làm trước.</Note>
      )}
      <Group title="Lịch hội đồng">
        <Stat label="Nhóm chưa xếp lượt" value={s.teamsUnscheduled} strong />
        <Stat label="Nhóm đã xếp" value={s.teamsScheduled} />
        <Stat label="Slot hội đồng" value={s.councilSlots} />
        <Stat label="Lượt đã lên lịch" value={s.sessionsScheduled} />
        <Stat label="Đang diễn ra" value={s.sessionsInProgress} />
        <Stat label="Đã xong" value={s.sessionsCompleted} />
        <Stat label="Đã huỷ" value={s.sessionsCancelled} />
      </Group>
      <Group title="Bộ minh chứng">
        <Stat label="Chưa có bộ nào" value={b.missing} strong />
        <Stat label="Nháp" value={b.draft} />
        <Stat label="Đã chốt" value={b.finalized} />
        <Stat label="Đã niêm phong" value={b.sealed} />
      </Group>
      <Group title="Quan sát theo trụ">
        <Stat label="Internal" value={o.internal} />
        <Stat label="External" value={o.external} />
        <Stat label="Industry" value={o.industry} />
      </Group>
      <Group title="Nhận định">
        <Stat label="Xung đột" value={c.conflict} strong />
        <Stat label="Chờ nguồn" value={c.pending} />
        <Stat label="Một nguồn" value={c.singleSource} />
        <Stat label="Đồng thuận" value={c.consistent} />
        <Stat label="Đã chốt" value={c.resolved} />
        <Stat label="Thiếu bằng chứng" value={c.insufficientEvidence} />
      </Group>
      <Group title="Quyết định">
        <Stat label="Chưa soạn" value={d.missing} strong />
        <Stat label="Nháp" value={d.draft} />
        <Stat label="Chờ ký" value={d.pendingApproval} />
        <Stat label="Đã duyệt" value={d.approved} />
        <Stat label="Đã công bố" value={d.published} />
        <Stat label="Công bố trễ" value={d.publishedLate} />
        <Stat label="Mục bắt buộc còn mở" value={d.openMandatoryActionItems} />
      </Group>
      <Group title="Kết luận đã công bố">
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
          <Section id="export" title="Xuất tổng hợp mốc" hint="Chỉ gồm quyết định đã công bố; nhóm chưa công bố không có dòng.">
            <ExportPanel type="RoundSummary" scope={{ roundId }} />
          </Section>
        </div>
      ) : (
        <Note>Chưa có mốc nào.</Note>
      )}
    </Page>
  );
}
