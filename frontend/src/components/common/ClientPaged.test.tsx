import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { ClientPaged } from './ClientPaged';

const items = Array.from({ length: 23 }, (_, i) => i + 1);

function show() {
  render(
    <ClientPaged items={items} initialPageSize={10}>
      {(rows) => <p data-testid="rows">{rows.join(',')}</p>}
    </ClientPaged>,
  );
  return () => screen.getByTestId('rows').textContent;
}

describe('ClientPaged', () => {
  it('slices pages and goes back to page 1 when the page size changes', () => {
    const rows = show();
    expect(rows()).toBe('1,2,3,4,5,6,7,8,9,10');

    fireEvent.click(screen.getByRole('button', { name: /Trang sau/ }));
    fireEvent.click(screen.getByRole('button', { name: /Trang sau/ }));
    expect(rows()).toBe('21,22,23');
    expect(screen.getByRole('button', { name: /Trang sau/ })).toBeDisabled();

    fireEvent.change(screen.getByLabelText('Số dòng'), { target: { value: '5' } });
    expect(rows()).toBe('1,2,3,4,5');
  });

  it('scrolls the list back to the top on a new page or page size, not on other updates', () => {
    const view = (rows: number[]) => (
      <ClientPaged items={rows} initialPageSize={10}>
        {(page) => (
          <ul className="record-scroll" data-testid="list">
            {page.map((n) => (
              <li key={n}>{n}</li>
            ))}
          </ul>
        )}
      </ClientPaged>
    );
    const { rerender } = render(view(items));
    const list = screen.getByTestId('list');

    list.scrollTop = 120;
    rerender(view([...items, 24]));
    expect(list.scrollTop).toBe(120);

    fireEvent.click(screen.getByRole('button', { name: /Trang sau/ }));
    expect(list.scrollTop).toBe(0);

    list.scrollTop = 120;
    fireEvent.change(screen.getByLabelText('Số dòng'), { target: { value: '5' } });
    expect(list.scrollTop).toBe(0);
  });

  it('hides the pager when the list fits the smallest page size', () => {
    render(<ClientPaged items={[1, 2, 3]}>{(rows) => <p>{rows.length}</p>}</ClientPaged>);
    expect(screen.queryByRole('navigation', { name: 'Phân trang' })).toBeNull();
  });
});
