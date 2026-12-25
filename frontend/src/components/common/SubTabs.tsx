import { Tabs } from 'radix-ui';
import type { ReactNode } from 'react';

export interface SubTab {
  value: string;
  label: string;
  /** Việc còn dang dở ở tab đó — để trống thì không hiện gì. */
  badge?: string;
  content: ReactNode;
}

/** Chia một màn dài thành vài phần chuyển qua lại. */
export function SubTabs({ label, tabs }: { label: string; tabs: SubTab[] }) {
  return (
    <Tabs.Root defaultValue={tabs[0]?.value} className="space-y-4">
      <Tabs.List
        aria-label={label}
        className="pill-glide before:border-primary before:bg-primary/10 flex flex-wrap gap-1.5 before:rounded-lg before:border"
      >
        {tabs.map((t) => (
          <Tabs.Trigger
            key={t.value}
            value={t.value}
            className="border-border text-muted-foreground hover:text-foreground data-[state=active]:border-primary data-[state=active]:bg-primary/10 data-[state=active]:text-foreground rounded-lg border px-3 py-2 text-sm font-medium"
          >
            {t.label}
            {t.badge && <span className="text-status-warning ml-2 text-xs">{t.badge}</span>}
          </Tabs.Trigger>
        ))}
      </Tabs.List>
      {tabs.map((t) => (
        // forceMount: chuyển tab không được làm mất thứ đang gõ dở.
        <Tabs.Content
          key={t.value}
          value={t.value}
          forceMount
          className="data-[state=inactive]:hidden"
        >
          {t.content}
        </Tabs.Content>
      ))}
    </Tabs.Root>
  );
}
