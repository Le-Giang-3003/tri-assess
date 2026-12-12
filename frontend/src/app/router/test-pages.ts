import type { ComponentType } from 'react';

// Loaded only by Vitest. Excluding test files prevents their suites from being imported twice.
export const pages = import.meta.glob<{ default: ComponentType }>(
  '/src/features/**/pages/*Page.tsx',
  { eager: true },
);
