import { afterEach, expect, test, vi } from 'vitest';

import { isVisibleColor, readContent } from './content';

afterEach(() => {
  vi.restoreAllMocks();
  document.body.innerHTML = '';
});

test.each([
  ['rgb(20, 20, 20)', true],
  ['rgba(20, 20, 20, 0.5)', true],
  ['rgba(0, 0, 0, 0)', false],
  ['oklch(0.7 0.1 250)', true],
  ['oklch(0.7 0.1 250 / 0)', false],
  ['transparent', false],
])('isVisibleColor(%s)', (color, visible) => {
  expect(isVisibleColor(color)).toBe(visible);
});

test('phiếu, khối có nền và chữ trần đều được né; khung bọc trang, chữ ẩn thì không', () => {
  document.body.innerHTML = `
    <div id="shell">
      <div data-season="winter"><canvas></canvas></div>
      <main style="background-color: rgb(245, 246, 248)">
        <h2>Tiêu đề trần</h2>
        <section style="background-color: rgb(255, 255, 255); border: 1px solid rgb(200, 200, 200)">
          <p>Chữ trong phiếu</p>
        </section>
        <span class="chip" style="background-color: rgb(0, 0, 255)">Nhãn</span>
        <span class="hidden-text">Chỉ đọc</span>
        <p style="display: none">Không hiện</p>
      </main>
    </div>`;
  // jsdom không dàn trang: khung `main` chiếm cả màn, chữ ẩn 1x1, còn lại cỡ thường.
  vi.spyOn(Element.prototype, 'getBoundingClientRect').mockImplementation(function (this: Element) {
    if (this.tagName === 'MAIN') return new DOMRect(0, 0, innerWidth, innerHeight * 2);
    return this.className === 'hidden-text' ? new DOMRect(0, 0, 1, 1) : new DOMRect(0, 0, 200, 80);
  });

  const { blocks, texts } = readContent(document.querySelector('#shell')!);

  expect(blocks.map((b) => [b.element.tagName, b.card])).toEqual([
    ['SECTION', true],
    ['SPAN', false],
  ]);
  expect(texts.map(String)).toEqual(['Tiêu đề trần']);
});
