export type Season = 'spring' | 'summer' | 'autumn' | 'winter';

/** Lịch nhóm đã chốt: xuân 1–3, hè 4–6, thu 7–9, đông 10–12. `month` tính từ 1. */
export function seasonOfMonth(month: number): Season {
  if (month <= 3) return 'spring';
  if (month <= 6) return 'summer';
  if (month <= 9) return 'autumn';
  return 'winter';
}
