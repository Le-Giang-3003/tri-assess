// Hợp đồng TypeScript của module SCH — docs/api/sch.md (phần TypeScript).

import type { ApiProblem } from '@/types/api';

// ── Enum ────────────────────────────────────────────────────────────────────────
export type ScheduleRunType = 'TeamScheduling' | 'RoomAssignment';
export type ScheduleAlgorithm = 'Greedy' | 'ILP' | 'GA' | 'Hybrid';
export type ScheduleRunStatus = 'Running' | 'Succeeded' | 'Infeasible' | 'Failed';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';
export type ReviewSessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type ScheduleRole = CouncilRole | 'TeamLeader' | 'TeamMember';
export type HardConstraint = 'H1' | 'H2' | 'H3' | 'H4' | 'H5' | 'H6' | 'H7' | 'H8' | 'H9';

// ── Object ──────────────────────────────────────────────────────────────────────
export interface SlotTemplate {
  slotNumber: number;
  startTime: string; // "HH:mm", giờ địa phương
  endTime: string;
  isActive: boolean;
}

export interface TimeSlot {
  id: number;
  slotNumber: number;
  startAt: string;
  endAt: string;
}

export interface SlotAvailability extends TimeSlot {
  timeSlotId: number;
  isAvailable: boolean;
}

export interface LecturerAvailability {
  roundId: number;
  roundName: string;
  roundStatus: string;
  deadline: string | null;
  isOpen: boolean;
  selectedCount: number;
  slots: SlotAvailability[];
}

export interface TeamAvailability extends LecturerAvailability {
  teamId: number;
  projectCode: string;
  requiredSlotCount: number;
  registeredByStudentId: number | null;
  registeredAt: string | null;
}

export interface ScheduleRun {
  id: number;
  roundId: number;
  runType: ScheduleRunType;
  algorithm: ScheduleAlgorithm;
  status: ScheduleRunStatus;
  objectiveValue: number | null;
  unscheduledTeams: number | null;
  roomChanges: number | null;
  log: string | null;
  isApplied: boolean;
  appliedAt: string | null;
  triggeredByUserId: number;
  startedAt: string;
  finishedAt: string | null;
  councilCount: number;
  sessionCount: number;
}

export interface CouncilMember {
  lecturerId: number;
  lecturerCode: string;
  fullName: string;
  councilRole: CouncilRole;
}

export interface ReviewSession {
  id: number;
  roundId: number;
  teamId: number;
  projectCode: string;
  councilSlotId: number;
  position: number;
  startAt: string;
  endAt: string;
  status: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  cancellationReason: string | null;
}

export interface CouncilSlot {
  id: number;
  timeSlotId: number;
  slotNumber: number;
  startAt: string;
  endAt: string;
  roomId: number | null;
  roomCode: string | null;
  building: string | null;
  meetingUrl: string | null;
  sessions: ReviewSession[];
}

export interface Council {
  id: number;
  roundId: number;
  code: string;
  scheduleRunId: number | null;
  members: CouncilMember[];
  slots: CouncilSlot[];
}

export interface ReviewSessionChange {
  session: ReviewSession;
  lockAt: string | null;
  submissionKeptSealed: boolean;
  notifiedUserCount: number;
}

export interface Room {
  id: number;
  code: string;
  building: string | null;
  isActive: boolean;
}

export interface MyScheduleItem {
  roundId: number;
  roundName: string;
  milestoneType: string;
  role: ScheduleRole;
  councilId: number;
  councilCode: string;
  reviewSessionId: number;
  teamId: number;
  projectCode: string;
  startAt: string;
  endAt: string;
  roomCode: string | null;
  building: string | null;
  meetingUrl: string | null;
  status: ReviewSessionStatus;
  councilMembers: CouncilMember[];
}

export interface SchedulePublishResult {
  roundId: number;
  roundStatus: string;
  publishedAt: string;
  sessionCount: number;
  notifiedLecturerCount: number;
  notifiedStudentCount: number;
  councilSlotsWithoutRoom: number;
  submissionsWithLockAt: number;
}

// ── Field phụ của envelope lỗi ──────────────────────────────────────────────────
export interface ScheduleBlocker {
  constraint: HardConstraint | 'SCHEDULE_MISSING' | 'TEAMS_WITHOUT_SESSION';
  message: string;
}

/** `SCHEDULE_CONSTRAINT_VIOLATED` và `SCHEDULE_NOT_READY_TO_PUBLISH`. */
export interface ScheduleConstraintProblem extends ApiProblem {
  blockers: ScheduleBlocker[];
}

// ── Request ─────────────────────────────────────────────────────────────────────
export interface ReplaceSlotTemplatesRequest {
  slots: SlotTemplate[];
}

export interface GenerateTimeSlotsRequest {
  reviewDates: string[];
}

export interface ReplaceAvailabilityRequest {
  timeSlotIds: number[];
}

export interface StartScheduleRunRequest {
  workloadBalanceWeight?: number;
  slotFillWeight?: number;
  consecutiveSlotWeight?: number;
  reviewDaySpreadWeight?: number;
  roomChangeWeight?: number;
  sameBuildingWeight?: number;
}

export interface CreateCouncilRequest {
  code?: string;
  members: { lecturerId: number; councilRole: CouncilRole }[];
  assignments: { timeSlotId: number; teamIds: number[] }[];
}

export interface UpdateCouncilRequest {
  code?: string;
  members?: { lecturerId: number; councilRole: CouncilRole }[];
}

export interface ReplaceCouncilMemberRequest {
  newLecturerId: number;
  reason: string;
}

export interface MoveReviewSessionRequest {
  councilId: number;
  timeSlotId: number;
}

export interface CancelReviewSessionRequest {
  reason: string;
}

export interface AssignCouncilSlotRoomRequest {
  roomId?: number;
  clearRoom?: boolean;
  meetingUrl?: string;
  clearMeetingUrl?: boolean;
}

export interface CreateRoomRequest {
  code: string;
  building?: string;
}

export interface UpdateRoomRequest {
  code?: string;
  building?: string;
  clearBuilding?: boolean;
  isActive?: boolean;
}
