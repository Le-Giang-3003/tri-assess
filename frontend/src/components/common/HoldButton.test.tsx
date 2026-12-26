import { act, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { HoldButton } from './HoldButton';

const wait = (ms: number) => {
  act(() => {
    vi.advanceTimersByTime(ms);
  });
};

describe('HoldButton', () => {
  const onConfirm = vi.fn();
  beforeEach(() => {
    vi.useFakeTimers();
    onConfirm.mockClear();
  });
  afterEach(() => vi.useRealTimers());

  const button = () => screen.getByRole('button', { name: 'Giữ để xoá' });
  const mount = (disabled = false) => (
    <HoldButton disabled={disabled} onConfirm={onConfirm}>
      Giữ để xoá
    </HoldButton>
  );

  it('ignores a quick press and any release before the end', () => {
    render(mount());
    fireEvent.pointerDown(button(), { button: 0 });
    wait(500);
    fireEvent.pointerUp(button());
    fireEvent.click(button(), { detail: 1 });
    wait(5000);
    expect(onConfirm).not.toHaveBeenCalled();
  });

  it.each(['pointerLeave', 'pointerCancel', 'blur'] as const)('stops on %s', (event) => {
    render(mount());
    fireEvent.pointerDown(button(), { button: 0 });
    fireEvent[event](button());
    wait(5000);
    expect(onConfirm).not.toHaveBeenCalled();
  });

  it('confirms once after a full hold, not again on the click that follows', () => {
    render(mount());
    fireEvent.pointerDown(button(), { button: 0 });
    wait(1000);
    fireEvent.pointerUp(button());
    fireEvent.click(button(), { detail: 1 });
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it.each(['Enter', ' '])('holds with the keyboard key "%s"', (key) => {
    render(mount());
    fireEvent.keyDown(button(), { key });
    wait(500);
    fireEvent.keyDown(button(), { key, repeat: true });
    wait(500);
    fireEvent.keyDown(button(), { key, repeat: true });
    wait(5000);
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it('confirms on a click sent by assistive technology', () => {
    render(mount());
    fireEvent.click(button(), { detail: 0 });
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it('stops when it becomes disabled or leaves the page mid-hold', () => {
    const { rerender, unmount } = render(mount());
    fireEvent.pointerDown(button(), { button: 0 });
    rerender(mount(true));
    wait(5000);
    rerender(mount());
    fireEvent.pointerDown(button(), { button: 0 });
    unmount();
    wait(5000);
    expect(onConfirm).not.toHaveBeenCalled();
  });
});
