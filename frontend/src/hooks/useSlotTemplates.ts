import { useQuery } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

export interface SlotTemplateSummary {
  slotNumber: number;
  startTime: string;
  endTime: string;
  isActive: boolean;
}

export function useSlotTemplatesSummary() {
  return useQuery({
    queryKey: ['sch', 'slot-templates'],
    queryFn: () => apiRequest<SlotTemplateSummary[]>({ method: 'GET', url: '/slot-templates' }),
  });
}
