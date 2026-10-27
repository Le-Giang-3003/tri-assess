import { useSearchParams } from 'react-router';

import { useTerms } from '../api/acd-api';
import type { Term } from '../types';

/**
 * Kỳ đang làm việc của các màn PM. Nằm trên URL (`?term=`) để chuyển giữa SCR-15/20/21/22 vẫn giữ
 * đúng kỳ; mặc định là kỳ đang diễn ra, không có thì kỳ mới nhất.
 */
export function useSelectedTerm() {
  const terms = useTerms();
  const [params, setParams] = useSearchParams();
  const wanted = Number(params.get('term'));
  const list = terms.data ?? [];
  const term: Term | undefined =
    list.find((t) => t.id === wanted) ?? list.find((t) => t.status === 'Active') ?? list[0];
  const setTerm = (id: number) => {
    const next = new URLSearchParams(params);
    next.set('term', String(id));
    next.delete('page');
    setParams(next);
  };
  return { terms, term, setTerm };
}
