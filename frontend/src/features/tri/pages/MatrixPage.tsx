import { useParams } from 'react-router';

import { Page } from '@/components/common/Page';
import { ROUTES } from '@/constants/routes';

import { useTriangulationMatrix } from '../api/tri-api';
import { MatrixTab } from '../components/MatrixTab';

/** SCR-42 của Program Manager: chỉ có quyền đọc ma trận (SRS §3.1.3), nên là một màn riêng không có tab chấm. */
export function MatrixPage() {
  const sessionId = Number(useParams().sessionId);
  const matrix = useTriangulationMatrix(sessionId).data;
  return (
    <Page
      title={matrix ? `Ma trận đối chiếu · ${matrix.teamCode}` : 'Ma trận đối chiếu'}
      description={matrix?.roundName}
      back={
        matrix && { to: ROUTES.pmScheduleBoard(matrix.roundId), label: 'Bảng xếp lịch' }
      }
    >
      <MatrixTab sessionId={sessionId} readOnly />
    </Page>
  );
}
