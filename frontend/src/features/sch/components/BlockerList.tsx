import { ApiError, toApiError } from '@/lib/problem-details';

import { HARD_CONSTRAINT_LABEL } from '../labels';
import type { HardConstraint, ScheduleBlocker } from '../types';

/** `blockers` của SCHEDULE_CONSTRAINT_VIOLATED / SCHEDULE_NOT_READY_TO_PUBLISH — hiện nguyên văn. */
export function BlockerList({ error }: { error: unknown }) {
  if (!error) return null;
  const problem = (error instanceof ApiError ? error : toApiError(error)).problem as {
    blockers?: ScheduleBlocker[];
  };
  if (!problem.blockers?.length) return null;
  return (
    <ul className="mt-2 list-disc space-y-1 pl-5 text-sm">
      {problem.blockers.map((b, i) => (
        <li key={i}>
          <span className="figures font-medium">{b.constraint}</span>
          {' — '}
          {b.message || HARD_CONSTRAINT_LABEL[b.constraint as HardConstraint]}
        </li>
      ))}
    </ul>
  );
}
