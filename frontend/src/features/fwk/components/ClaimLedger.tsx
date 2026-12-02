import { Eye, Pencil } from 'lucide-react';
import type { ReactNode } from 'react';

import { Missing, StatusTag } from '@/components/common/DataList';
import { PillarLabel } from '@/components/common/PillarLabel';
import { Button } from '@/components/ui/button';
import { useMediaQuery } from '@/hooks/useMediaQuery';
import { cn } from '@/lib/utils';

import {
  CEILING_LABEL,
  CLAIM_CATEGORY_LABEL,
  COMPARATOR_LABEL,
  CONSEQUENCE_LABEL,
  ORIGIN_LABEL,
  PILLAR_NOTE,
  PILLARS,
  SCOPE_LABEL,
  VALUE_TYPE_LABEL,
} from '../labels';
import type { Claim, ClaimSourcePillar, Framework } from '../types';

/** Ngưỡng bằng chữ. YesNo / Number thiếu ngưỡng là "chưa chốt" — chặn publish, nên nói to. */
function Threshold({ claim }: { claim: Claim }) {
  if (claim.valueType === 'Level') return <Missing>theo mức</Missing>;
  if (claim.threshold === null) return <StatusTag tone="alert">chưa chốt</StatusTag>;
  return (
    <span className="figures whitespace-nowrap">
      {claim.comparator ? COMPARATOR_LABEL[claim.comparator] : '?'} {claim.threshold}
    </span>
  );
}

/** Ngưỡng và dung sai chung một ô — dung sai 0 thì không nhắc. */
function ThresholdCell({ claim }: { claim: Claim }) {
  return (
    <span className="block">
      <Threshold claim={claim} />
      {claim.tolerance > 0 && (
        <span className="figures text-muted-foreground block text-xs whitespace-nowrap">
          dung sai {claim.tolerance}
        </span>
      )}
    </span>
  );
}

function SourceCell({ claim, pillar }: { claim: Claim; pillar: ClaimSourcePillar }) {
  const s = claim.sources.find((x) => x.source === pillar);
  if (!s) return <Missing>Không dùng</Missing>;
  return (
    <span className="block min-w-0">
      <span className="block">
        {s.isRequired ? 'Bắt buộc' : 'Tuỳ chọn'} · {ORIGIN_LABEL[s.origin].toLowerCase()}
      </span>
      {s.origin === 'Derived' &&
        (s.checkKey ? (
          <span className="figures text-muted-foreground block truncate text-xs" title={s.checkKey}>
            {s.checkKey}
          </span>
        ) : (
          <StatusTag tone="alert">thiếu khoá đo</StatusTag>
        ))}
    </span>
  );
}

function Ceilings({ claim }: { claim: Claim }) {
  const parts =
    claim.valueType === 'Level'
      ? [
          claim.ceilingOnNeedsRevision &&
            `Cần sửa → ${CEILING_LABEL[claim.ceilingOnNeedsRevision]}`,
          claim.ceilingOnFail && `Không đạt → ${CEILING_LABEL[claim.ceilingOnFail]}`,
        ]
      : [claim.ceilingOnNotMet && `Không đạt → ${CEILING_LABEL[claim.ceilingOnNotMet]}`];
  const list = parts.filter(Boolean);
  return (
    <span className="block space-y-0.5">
      {claim.isCritical && <StatusTag>Trọng yếu</StatusTag>}
      {list.length ? (
        list.map((p) => (
          <span key={p as string} className="block">
            {p}
          </span>
        ))
      ) : (
        <Missing>Không đặt</Missing>
      )}
    </span>
  );
}

function EditButton({
  claim,
  open,
  editable,
  onToggle,
}: {
  claim: Claim;
  open: boolean;
  editable: boolean;
  onToggle: () => void;
}) {
  return (
    <Button
      type="button"
      variant="ghost"
      aria-expanded={open}
      title={`${editable ? 'Sửa' : 'Xem'} ${claim.code}`}
      onClick={onToggle}
      className="h-8 px-2"
    >
      {editable ? <Pencil aria-hidden="true" /> : <Eye aria-hidden="true" />}
      <span className="sr-only">
        {editable ? 'Sửa' : 'Xem'} {claim.code}
      </span>
    </Button>
  );
}

/**
 * Bộ nhận định của một khung — SCR-18. "Đánh giá ở" và "Trần áp lên" đứng cạnh nhau với chữ khác
 * hẳn nhau: nhầm hai cột này là sai nghiệp vụ (docs/api/fwk.md). Ba trụ chỉ mang màu ở vạch tuyến
 * của tiêu đề cột; ô dữ liệu là chữ. Nhận định đang mở hiện `editor` ngay dưới dòng của nó.
 */
export function ClaimLedger({
  framework,
  claims,
  openCode,
  onToggle,
  editor,
}: {
  framework: Framework;
  claims: Claim[];
  openCode: string | null;
  onToggle: (code: string) => void;
  editor: (claim: Claim) => ReactNode;
}) {
  const wide = useMediaQuery('(min-width: 640px)');
  const ceilings = framework.allowsClaimCeilings;

  // Dưới sm: danh sách hai tầng — bảng mười cột không vừa 360px (NFR-16).
  if (!wide) {
    return (
      <ul className="divide-border border-border divide-y border-y">
        {claims.map((c) => (
          <li key={c.id} id={`claim-${c.code}`} className="scroll-mt-20 space-y-2 py-3 text-sm">
            <div className="flex items-start justify-between gap-3">
              <p className="min-w-0">
                <span className="figures font-semibold">{c.code}</span> {c.title}
              </p>
              <EditButton
                claim={c}
                open={openCode === c.code}
                editable={framework.isEditable}
                onToggle={() => onToggle(c.code)}
              />
            </div>
            <p className="text-muted-foreground text-xs">
              Đánh giá ở {SCOPE_LABEL[c.scope].toLowerCase()} · trần áp lên{' '}
              {CONSEQUENCE_LABEL[c.consequenceScope].toLowerCase()}
            </p>
            <p className="flex flex-wrap items-center gap-2 text-xs">
              Ngưỡng <Threshold claim={c} />
            </p>
            <p className="text-muted-foreground text-xs">
              Nguồn:{' '}
              {c.sources.length ? (
                c.sources.map((s) => `${s.source}${s.isRequired ? '' : ' (tuỳ chọn)'}`).join(' · ')
              ) : (
                <span className="text-destructive">chưa có nguồn</span>
              )}
            </p>
            {openCode === c.code && <div className="pt-2">{editor(c)}</div>}
          </li>
        ))}
      </ul>
    );
  }

  const columns = ceilings ? 9 : 8;
  // Cột sửa dính mép phải: bảng rộng hơn khung ở laptop 1100–1366px, mà đây là lối duy nhất vào
  // editor. Nền đặc (pha sẵn màu hover của dòng) để chữ cuộn qua bên dưới không lộ ra.
  // Không có lề phải trong khung cuộn: lề đó nằm ngoài vùng dính, chữ cuộn qua sẽ lộ ra. `pr-1` chừa
  // chỗ cho vòng focus của nút.
  const stickyCell = 'bg-background sticky right-0 pr-1';
  // Cố ý KHÔNG dùng `.ledger` dù tên là "ledger": bảng này có cột rộng cố định, một cột dính mép
  // PHẢI pha màu hover của dòng, và dòng editor mở ra giữa bảng. Nền hover của `.ledger` nằm ở
  // `td` nên sẽ đá nhau với ba thứ đó, còn tiêu đề dính của nó thì cần một trần chiều cao — mà
  // trần đó lại bóp đúng dòng editor đang mở.
  // `@container`: form đang mở rộng đúng bằng khung cuộn và dính mép trái, nên vẫn đọc trọn khi
  // bảng rộng hơn màn hình và đang cuộn ngang.
  return (
    <div
      className="fwk-claim-scroll usr-table-scroll"
      role="region"
      aria-label="Bảng nhận định, cuộn ngang để xem đầy đủ"
      tabIndex={0}
    >
      <table className={cn('w-full text-sm', ceilings ? 'min-w-[1060px]' : 'min-w-[900px]')}>
        <caption className="sr-only">
          Nhận định của khung, ba nguồn bằng chứng mỗi nhận định
        </caption>
        <thead>
          <tr className="border-border text-muted-foreground border-b text-left align-bottom text-xs">
            <th scope="col" className="min-w-64 py-2 pr-3 font-medium">
              Nhận định
            </th>
            <th scope="col" className="w-24 px-3 py-2 font-medium">
              Đánh giá ở
            </th>
            <th scope="col" className="w-24 px-3 py-2 font-medium">
              Trần áp lên
            </th>
            <th scope="col" className="w-24 px-3 py-2 font-medium">
              Ngưỡng
            </th>
            {PILLARS.map((p) => (
              <th key={p} scope="col" className="w-28 px-3 py-2 font-medium">
                <PillarLabel pillar={p} note={PILLAR_NOTE[p]} />
              </th>
            ))}
            {ceilings && (
              <th scope="col" className="w-40 px-3 py-2 font-medium">
                Mức trần
              </th>
            )}
            <th scope="col" className={cn('w-12 py-2', stickyCell)}>
              <span className="sr-only">{framework.isEditable ? 'Sửa' : 'Xem'}</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {claims.map((c) => {
            const open = openCode === c.code;
            return [
              <tr
                key={c.id}
                id={`claim-${c.code}`}
                className={cn(
                  'group border-border scroll-mt-8 border-b align-top',
                  open ? 'bg-accent/60' : 'hover:bg-accent/60',
                )}
              >
                <td className="py-2.5 pr-3">
                  <span className="block">
                    <span className="figures font-semibold">{c.code}</span> {c.title}
                  </span>
                  <span className="text-muted-foreground block text-xs">
                    {CLAIM_CATEGORY_LABEL[c.category]} · {VALUE_TYPE_LABEL[c.valueType]}
                  </span>
                </td>
                <td className="px-3 py-2.5">{SCOPE_LABEL[c.scope]}</td>
                <td className="px-3 py-2.5">{CONSEQUENCE_LABEL[c.consequenceScope]}</td>
                <td className="px-3 py-2.5">
                  <ThresholdCell claim={c} />
                </td>
                {PILLARS.map((p) => (
                  <td key={p} className="max-w-0 px-3 py-2.5">
                    <SourceCell claim={c} pillar={p} />
                  </td>
                ))}
                {ceilings && (
                  <td className="px-3 py-2.5 text-xs">
                    <Ceilings claim={c} />
                  </td>
                )}
                <td
                  className={cn(
                    'py-1.5 text-right',
                    stickyCell,
                    open
                      ? 'bg-[color-mix(in_oklab,var(--accent)_60%,var(--background))]'
                      : 'group-hover:bg-[color-mix(in_oklab,var(--accent)_60%,var(--background))]',
                  )}
                >
                  <EditButton
                    claim={c}
                    open={open}
                    editable={framework.isEditable}
                    onToggle={() => onToggle(c.code)}
                  />
                </td>
              </tr>,
              open && (
                <tr key={`${c.id}-editor`} className="border-border border-b">
                  <td colSpan={columns} className="py-3">
                    <div className="fwk-claim-editor sticky left-3">{editor(c)}</div>
                  </td>
                </tr>
              ),
            ];
          })}
        </tbody>
      </table>
    </div>
  );
}
