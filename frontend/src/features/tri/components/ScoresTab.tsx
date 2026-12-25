import { useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { statusTone } from '@/lib/status-tone';

import { useDefenseScores, useSaveDefenseScores, useScoreAggregate } from '../api/tri-api';
import { OUTCOME_LABEL, TRI_MESSAGES } from '../labels';
import type { DefenseScoreAggregate, DefenseScoreMatrix } from '../types';

const keyOf = (componentId: number, studentId: number | null) =>
  `${componentId}:${studentId ?? 'team'}`;

/** Ô điểm của CHÍNH người xem: server chỉ trả điểm của họ trừ Chủ tịch, nên cells đã là phạm vi đúng. */
function ScoreForm({
  matrix,
  save,
}: {
  matrix: DefenseScoreMatrix;
  save: ReturnType<typeof useSaveDefenseScores>;
}) {
  const [values, setValues] = useState<Record<string, string>>({});
  const mine = (c: number, s: number | null) =>
    matrix.cells.find((x) => x.scoreComponentId === c && x.studentId === s)?.score;
  const targets = (scope: 'Team' | 'Individual') =>
    scope === 'Team'
      ? [{ id: null, name: 'Cả nhóm' }]
      : matrix.students.map((s) => ({ id: s.studentId, name: s.fullName }));

  const submit = () => {
    const scores = Object.entries(values)
      .filter(([, v]) => v !== '')
      .map(([k, v]) => {
        const [c, s] = k.split(':');
        return {
          scoreComponentId: Number(c),
          studentId: s === 'team' ? null : Number(s),
          score: Number(v),
          note: null,
        };
      });
    save.mutate(scores);
  };

  return (
    <div className="space-y-3">
      {matrix.missingCellCount > 0 && (
        <Note>
          Còn {matrix.missingCellCount} ô chưa đủ điểm — nút gửi ký duyệt bị khoá tới khi đủ.
        </Note>
      )}
      {matrix.components.map((comp) => (
        <fieldset key={comp.id} className="border-border space-y-2 border-t pt-3">
          <legend className="text-sm font-medium">
            {comp.name}{' '}
            <span className="text-muted-foreground font-normal">
              · tối đa {comp.maxScore} · {comp.weightPercent}%
            </span>
          </legend>
          {targets(comp.scoreScope).map((t) => {
            const k = keyOf(comp.id, t.id);
            return (
              <label key={k} className="flex items-center gap-3 text-sm">
                <span className="w-44 truncate">{t.name}</span>
                <Input
                  type="number"
                  min={0}
                  max={comp.maxScore}
                  step="0.25"
                  className="w-24"
                  defaultValue={mine(comp.id, t.id)}
                  onChange={(e) => setValues((v) => ({ ...v, [k]: e.target.value }))}
                />
              </label>
            );
          })}
        </fieldset>
      ))}
      {save.isSuccess && <ActionSuccess onClose={save.reset}>Đã lưu điểm.</ActionSuccess>}
      <Button disabled={save.isPending || Object.keys(values).length === 0} onClick={submit}>
        Lưu điểm
      </Button>
      {save.error && <ProblemNotice flash error={save.error} messages={TRI_MESSAGES} />}
    </div>
  );
}

/** Tổng hợp điểm — chỉ Chủ tịch và PM đọc được; người khác nhận 403 nên chỉ bật khi `showAggregate`. */
/** Kết quả tổng hợp theo sinh viên — dùng cho tổng hợp trực tiếp lẫn bảng điểm đã chụp lúc công bố. */
export function AggregateView({ a, title }: { a: DefenseScoreAggregate; title: string }) {
  return (
    <div className="space-y-2">
      <h3 className="text-sm font-medium">{title}</h3>
      {a.passScoreThreshold == null && (
        <Note dismissible>{TRI_MESSAGES.PASS_THRESHOLD_NOT_CONFIGURED}</Note>
      )}
      <ul className="space-y-1 text-sm">
        {a.students.map((s) => (
          <li key={s.studentId}>
            {s.fullName}: <b>{s.totalScore ?? 'chưa đủ điểm'}</b>
            {s.finalResult && (
              <>
                {' · '}
                <StatusTag tone={statusTone(s.finalResult)}>{OUTCOME_LABEL[s.finalResult]}</StatusTag>
              </>
            )}
            {s.componentsBelowFloor.length > 0 &&
              ` · dưới sàn: ${s.componentsBelowFloor.join(', ')}`}
          </li>
        ))}
      </ul>
    </div>
  );
}

function Aggregate({ sessionId }: { sessionId: number }) {
  const query = useScoreAggregate(sessionId, true);
  if (query.error) return null;
  return (
    <Loaded query={query} messages={TRI_MESSAGES}>
      {(a) => <AggregateView a={a} title="Tổng hợp" />}
    </Loaded>
  );
}

/**
 * Tab Điểm của SCR-42 (FR-TRI-13) — chỉ Council 1.2 / 2 (ScoreMatrix). Trước khoá đánh giá server trả
 * FORBIDDEN_BEFORE_JUDGMENT_LOCK: hiện như "chưa tới lúc", không phải lỗi.
 */
export function ScoresTab({ sessionId }: { sessionId: number }) {
  const query = useDefenseScores(sessionId, true);
  // Lưu xong form gắn lại theo `key`: giữ mutation ở đây để báo "đã lưu" không mất theo.
  const save = useSaveDefenseScores(sessionId);
  return (
    <Loaded query={query} messages={TRI_MESSAGES} waiting={['FORBIDDEN_BEFORE_JUDGMENT_LOCK']}>
      {(m) => (
        <div className="space-y-6">
          <ScoreForm key={m.cells.length} matrix={m} save={save} />
          {m.councilRole === 'Chair' && <Aggregate sessionId={sessionId} />}
        </div>
      )}
    </Loaded>
  );
}
