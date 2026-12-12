import type { ReactNode } from 'react';
import { Link } from 'react-router';

/** Ô tóm tắt bấm được: một con số, một dòng giải thích, bấm là mở phần đó. */
export function Tile({
  to,
  title,
  value,
  note,
}: {
  to: string;
  title: string;
  value: ReactNode;
  note: ReactNode;
}) {
  return (
    <Link to={to} className="lift border-border hover:border-primary block rounded-lg border p-3">
      <span className="text-muted-foreground block text-xs">{title}</span>
      <span className="figures block text-lg font-semibold">{value}</span>
      <span className="text-muted-foreground block text-xs">{note}</span>
    </Link>
  );
}
