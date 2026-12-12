const STATUS_TONE: Record<string, 'success' | 'info' | 'warning' | 'alert'> = {
  Active: 'success',
  Completed: 'success',
  Closed: 'success',
  Published: 'success',
  Approved: 'success',
  Baseline: 'success',
  Verified: 'success',
  Resolved: 'success',
  Passed: 'success',
  Pass: 'success',
  Upcoming: 'info',
  SlotRegistration: 'info',
  Scheduling: 'info',
  Scheduled: 'info',
  Submission: 'info',
  Submitted: 'info',
  Reviewing: 'info',
  InProgress: 'info',
  Draft: 'warning',
  Open: 'warning',
  Pending: 'warning',
  Suspended: 'warning',
  PassWithRevisions: 'warning',
  RetakeDefense2: 'warning',
  Failed: 'alert',
  Rejected: 'alert',
  Redo: 'alert',
  Dropped: 'alert',
  Cancelled: 'alert',
};

/** Màu của một giá trị enum trạng thái / kết luận — dùng chung để một trạng thái một màu mọi nơi. */
export function statusTone(value: string | null | undefined) {
  return (value && STATUS_TONE[value]) || 'neutral';
}
