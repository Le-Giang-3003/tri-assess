import { act, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { Loaded } from './Page';

const query = (data?: string) => ({ data, error: null, refetch: vi.fn() });

describe('Loaded', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });
  afterEach(() => vi.useRealTimers());

  const mount = (a?: string, b?: string) => (
    <div>
      <p>trước</p>
      <Loaded query={query(a)}>{(text) => <p>{text}</p>}</Loaded>
      <Loaded query={query(b)}>{(text) => <p>{text}</p>}</Loaded>
      <p>sau</p>
    </div>
  );
  const fading = () => [...document.querySelectorAll('.handoff-in')].map((el) => el.textContent);
  const leaving = () => document.querySelectorAll('.handoff-out');

  it('fades in only the content that replaced a skeleton, then removes the skeleton', () => {
    const { rerender } = render(mount());
    rerender(mount('một'));
    expect(fading()).toEqual(['một']);
    expect(leaving()).toHaveLength(1);
    expect(leaving()[0]?.nextElementSibling).toBe(screen.getByText('một'));

    act(() => {
      vi.advanceTimersByTime(300);
    });
    expect(leaving()).toHaveLength(0);
    rerender(mount('một', 'hai'));
    expect(fading()).toEqual(['một', 'hai']);
  });

  it('handles two neighbours that finish together without touching the rest of the page', () => {
    const { rerender } = render(mount());
    rerender(mount('một', 'hai'));
    expect(fading()).toEqual(['một', 'hai']);
    expect(leaving()).toHaveLength(2);
  });

  it('does not animate data that was already there', () => {
    const { rerender } = render(mount('một', 'hai'));
    rerender(mount('một mới', 'hai'));
    expect(fading()).toEqual([]);
    expect(leaving()).toHaveLength(0);
  });
});
