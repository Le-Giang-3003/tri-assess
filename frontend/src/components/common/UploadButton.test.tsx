import { act, render, renderHook, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { type OnUploadProgress, useUploadProgress } from '@/hooks/useUploadProgress';

import { UploadButton } from './UploadButton';

const event = (progress: number) => ({ progress }) as Parameters<OnUploadProgress>[0];

describe('UploadButton', () => {
  const mount = (pending: boolean, sent: number) => (
    <UploadButton pending={pending} sent={sent}>
      Tải lên
    </UploadButton>
  );

  it('shows the real percentage, then processing — never a finished 100%', () => {
    const { rerender } = render(mount(false, 0));
    expect(screen.getByRole('button', { name: 'Tải lên' })).toBeEnabled();
    rerender(mount(true, 0.996));
    expect(screen.getByRole('button')).toHaveTextContent('Đang gửi 99%');
    expect(screen.getByRole('button')).toBeDisabled();
    rerender(mount(true, 1));
    expect(screen.getByRole('button')).toHaveTextContent('Đang xử lý…');
    expect(screen.getByRole('status')).toHaveTextContent('Đã gửi xong, đang xử lý');
  });

  it('starts a second upload from zero again', () => {
    const { result } = renderHook(() => useUploadProgress());
    act(() => result.current[1]()(event(1)));
    expect(result.current[0]).toBe(1);
    act(() => void result.current[1]());
    expect(result.current[0]).toBe(0);
  });
});
