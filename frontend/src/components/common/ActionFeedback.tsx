import { CircleCheck } from 'lucide-react';
import type { ReactNode } from 'react';

export function ActionSuccess({ children }: { children: ReactNode }) {
  return (
    <div
      role="status"
      className="flex items-start gap-2 rounded-md border border-green-600/30 bg-green-500/10 px-3 py-2 text-sm text-green-800 dark:text-green-300"
    >
      <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
      <div>{children}</div>
    </div>
  );
}
