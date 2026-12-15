import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

import type {
  AssignCouncilSlotRoomRequest,
  CancelReviewSessionRequest,
  Council,
  CouncilSlot,
  CreateCouncilRequest,
  CreateRoomRequest,
  GenerateTimeSlotsRequest,
  LecturerAvailability,
  MoveReviewSessionRequest,
  MyScheduleItem,
  ReplaceAvailabilityRequest,
  ReplaceCouncilMemberRequest,
  ReplaceSlotTemplatesRequest,
  ReviewSessionChange,
  Room,
  SchedulePublishResult,
  ScheduleRun,
  ScheduleRunType,
  SlotTemplate,
  StartScheduleRunRequest,
  TeamAvailability,
  TimeSlot,
  UpdateCouncilRequest,
  UpdateRoomRequest,
} from '../types';

// Gốc query key của module SCH — docs/api/sch.md
const SCH = ['sch'] as const;

function useSchMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: SCH }),
  });
}

// ---- Khuôn slot trong ngày — FR-SCH-01 ----

export function useSlotTemplates() {
  return useQuery({
    queryKey: [...SCH, 'slot-templates'],
    queryFn: () => apiRequest<SlotTemplate[]>({ method: 'GET', url: '/slot-templates' }),
  });
}

export const useReplaceSlotTemplates = () =>
  useSchMutation((body: ReplaceSlotTemplatesRequest) =>
    apiRequest<SlotTemplate[]>({ method: 'PUT', url: '/slot-templates', data: body }),
  );

// ---- Sinh slot cho mốc — FR-SCH-02 ----

/** Slot của nhiều mốc một lượt (dải timeline ở thanh bên) — cùng query key với `useRoundTimeSlots` nên chung cache. */
export function useRoundsTimeSlots(roundIds: number[]) {
  return useQueries({
    queries: roundIds.map((roundId) => ({
      queryKey: [...SCH, 'time-slots', roundId],
      queryFn: () =>
        apiRequest<TimeSlot[]>({ method: 'GET', url: `/rounds/${roundId}/time-slots` }),
    })),
  });
}

export function useRoundTimeSlots(roundId: number | undefined) {
  return useQuery({
    queryKey: [...SCH, 'time-slots', roundId],
    queryFn: () => apiRequest<TimeSlot[]>({ method: 'GET', url: `/rounds/${roundId}/time-slots` }),
    enabled: !!roundId,
  });
}

export const useGenerateTimeSlots = (roundId: number) =>
  useSchMutation((body: GenerateTimeSlotsRequest) =>
    apiRequest<TimeSlot[]>({
      method: 'POST',
      url: `/rounds/${roundId}/time-slots`,
      data: body,
    }),
  );

// ---- Lịch rảnh giảng viên — FR-SCH-03 ----

export function useMyAvailability(roundId: number | undefined) {
  return useQuery({
    queryKey: [...SCH, 'my-availability', roundId],
    queryFn: () =>
      apiRequest<LecturerAvailability>({
        method: 'GET',
        url: `/rounds/${roundId}/my-availability`,
      }),
    enabled: !!roundId,
  });
}

export const useReplaceMyAvailability = (roundId: number) =>
  useSchMutation((body: ReplaceAvailabilityRequest) =>
    apiRequest<LecturerAvailability>({
      method: 'PUT',
      url: `/rounds/${roundId}/my-availability`,
      data: body,
    }),
  );

// ---- Lịch rảnh nhóm — FR-SCH-04 ----

export function useTeamAvailability(roundId: number | undefined, teamId: number | undefined) {
  return useQuery({
    queryKey: [...SCH, 'team-availability', roundId, teamId],
    queryFn: () =>
      apiRequest<TeamAvailability>({
        method: 'GET',
        url: `/rounds/${roundId}/teams/${teamId}/availability`,
      }),
    enabled: !!roundId && !!teamId,
  });
}

export const useReplaceTeamAvailability = (roundId: number, teamId: number) =>
  useSchMutation((body: ReplaceAvailabilityRequest) =>
    apiRequest<TeamAvailability>({
      method: 'PUT',
      url: `/rounds/${roundId}/teams/${teamId}/availability`,
      data: body,
    }),
  );

// ---- Lần chạy xếp lịch & gán phòng — FR-SCH-05, FR-SCH-06, FR-SCH-09 ----

export function useScheduleRuns(roundId: number | undefined, runType?: ScheduleRunType) {
  return useQuery({
    queryKey: [...SCH, 'schedule-runs', roundId, runType],
    queryFn: () =>
      apiRequest<ScheduleRun[]>({
        method: 'GET',
        url: `/rounds/${roundId}/schedule-runs`,
        params: runType ? { runType } : undefined,
      }),
    enabled: !!roundId,
  });
}

export const useStartScheduleRun = (roundId: number) =>
  useSchMutation((body?: StartScheduleRunRequest) =>
    apiRequest<ScheduleRun>({
      method: 'POST',
      url: `/rounds/${roundId}/schedule-runs`,
      data: body ?? {},
    }),
  );

export const useStartRoomAssignmentRun = (roundId: number) =>
  useSchMutation((body?: StartScheduleRunRequest) =>
    apiRequest<ScheduleRun>({
      method: 'POST',
      url: `/rounds/${roundId}/room-assignment-runs`,
      data: body ?? {},
    }),
  );

const POLL_INTERVAL_MS = 1500;

/** Poll một lần chạy xếp lịch tới khi rời `Running`. */
export function useScheduleRun(id: number | null | undefined) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: [...SCH, 'schedule-run', id],
    queryFn: async () => {
      const run = await apiRequest<ScheduleRun>({
        method: 'GET',
        url: `/schedule-runs/${id}`,
      });
      if (run.status !== 'Running') {
        void queryClient.invalidateQueries({ queryKey: [...SCH, 'schedule-runs'] });
        void queryClient.invalidateQueries({ queryKey: [...SCH, 'councils'] });
      }
      return run;
    },
    enabled: !!id,
    refetchInterval: (query) => (query.state.data?.status === 'Running' ? POLL_INTERVAL_MS : false),
  });
}

export const useApplyScheduleRun = (id: number) =>
  useSchMutation(() =>
    apiRequest<ScheduleRun>({
      method: 'POST',
      url: `/schedule-runs/${id}/apply`,
    }),
  );

// ---- Hội đồng & lượt review — FR-SCH-05, FR-SCH-07, FR-SCH-12, FR-SCH-13 ----

export function useRoundCouncils(roundId: number | undefined) {
  return useQuery({
    queryKey: [...SCH, 'councils', roundId],
    queryFn: () => apiRequest<Council[]>({ method: 'GET', url: `/rounds/${roundId}/councils` }),
    enabled: !!roundId,
  });
}

export const useCreateCouncil = (roundId: number) =>
  useSchMutation((body: CreateCouncilRequest) =>
    apiRequest<Council>({
      method: 'POST',
      url: `/rounds/${roundId}/councils`,
      data: body,
    }),
  );

export function useCouncil(id: number | undefined) {
  return useQuery({
    queryKey: [...SCH, 'council', id],
    queryFn: () => apiRequest<Council>({ method: 'GET', url: `/councils/${id}` }),
    enabled: !!id,
  });
}

export const useUpdateCouncil = (id: number) =>
  useSchMutation((body: UpdateCouncilRequest) =>
    apiRequest<Council>({
      method: 'PATCH',
      url: `/councils/${id}`,
      data: body,
    }),
  );

export const useDeleteCouncil = () =>
  useSchMutation((id: number) =>
    apiRequest<void>({
      method: 'DELETE',
      url: `/councils/${id}`,
    }),
  );

export const useReplaceCouncilMember = (councilId: number) =>
  useSchMutation(
    ({ lecturerId, body }: { lecturerId: number; body: ReplaceCouncilMemberRequest }) =>
      apiRequest<Council>({
        method: 'PUT',
        url: `/councils/${councilId}/members/${lecturerId}`,
        data: body,
      }),
  );

export const useAssignCouncilSlotRoom = (councilSlotId: number) =>
  useSchMutation((body: AssignCouncilSlotRoomRequest) =>
    apiRequest<CouncilSlot>({
      method: 'PUT',
      url: `/council-slots/${councilSlotId}/room`,
      data: body,
    }),
  );

export const useMoveReviewSession = (sessionId: number) =>
  useSchMutation((body: MoveReviewSessionRequest) =>
    apiRequest<ReviewSessionChange>({
      method: 'PUT',
      url: `/review-sessions/${sessionId}/slot`,
      data: body,
    }),
  );

export const useCancelReviewSession = (sessionId: number) =>
  useSchMutation((body: CancelReviewSessionRequest) =>
    apiRequest<ReviewSessionChange>({
      method: 'POST',
      url: `/review-sessions/${sessionId}/cancel`,
      data: body,
    }),
  );

// ---- Công bố lịch — FR-SCH-10 ----

export const usePublishSchedule = (roundId: number) =>
  useSchMutation(() =>
    apiRequest<SchedulePublishResult>({
      method: 'POST',
      url: `/rounds/${roundId}/schedule/publish`,
    }),
  );

// ---- Danh mục phòng — FR-SCH-08 ----

export function useRooms(includeInactive = false) {
  return useQuery({
    queryKey: [...SCH, 'rooms', includeInactive],
    queryFn: () =>
      apiRequest<Room[]>({
        method: 'GET',
        url: '/rooms',
        params: includeInactive ? { includeInactive: true } : undefined,
      }),
  });
}

export const useCreateRoom = () =>
  useSchMutation((body: CreateRoomRequest) =>
    apiRequest<Room>({
      method: 'POST',
      url: '/rooms',
      data: body,
    }),
  );

export const useUpdateRoom = (id: number) =>
  useSchMutation((body: UpdateRoomRequest) =>
    apiRequest<Room>({
      method: 'PATCH',
      url: `/rooms/${id}`,
      data: body,
    }),
  );

// ---- Lịch cá nhân — FR-SCH-11 (một endpoint chung cho mọi role) ----

export interface MyScheduleQuery {
  roundId?: number;
  includeCancelled?: boolean;
}

export function useMySchedule(params?: MyScheduleQuery) {
  return useQuery({
    queryKey: [...SCH, 'my-schedule', params],
    queryFn: () =>
      apiRequest<MyScheduleItem[]>({
        method: 'GET',
        url: '/me/schedule',
        params: params
          ? {
              roundId: params.roundId,
              includeCancelled: params.includeCancelled,
            }
          : undefined,
      }),
  });
}
