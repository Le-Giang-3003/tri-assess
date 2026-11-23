import { Field, Select } from '@/components/common/Field';

import type { useTeamRound } from '../hooks/useTeamRound';

export function RoundPicker({ round }: { round: ReturnType<typeof useTeamRound> }) {
  return (
    <Field label="Mốc" className="max-w-sm">
      {(a) => (
        <Select {...a} value={round.roundId ?? ''} onChange={(e) => round.setRound(e.target.value)}>
          {round.list.map((r) => (
            <option key={r.id} value={r.id}>
              {r.name}
            </option>
          ))}
        </Select>
      )}
    </Field>
  );
}
