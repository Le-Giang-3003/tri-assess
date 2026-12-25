import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';

import { useDownloadDecisionFile } from '../api/tri-api';
import { TRI_MESSAGES } from '../labels';

/** FR-TRI-09, FR-TRI-13: tải biên bản (Word) và phiếu điểm (Excel) của quyết định đã công bố. */
export function DecisionFiles({
  decisionId,
  hasScores,
}: {
  decisionId: number;
  hasScores: boolean;
}) {
  const minutes = useDownloadDecisionFile(decisionId, 'minutes');
  const scores = useDownloadDecisionFile(decisionId, 'scores');
  const error = minutes.error ?? scores.error;
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap gap-2">
        <Button variant="outline" disabled={minutes.isPending} onClick={() => minutes.mutate()}>
          Tải biên bản (Word)
        </Button>
        {hasScores && (
          <Button variant="outline" disabled={scores.isPending} onClick={() => scores.mutate()}>
            Tải phiếu điểm (Excel)
          </Button>
        )}
      </div>
      {error && <ProblemNotice flash error={error} messages={TRI_MESSAGES} />}
    </div>
  );
}
