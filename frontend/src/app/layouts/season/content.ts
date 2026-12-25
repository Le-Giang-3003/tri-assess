/** Dò nội dung đang có trên trang để hiệu ứng né chữ và biết phiếu nào có mép để đọng. */
export interface Block {
  element: Element;
  /** Phiếu có viền và có nền: tuyết, cánh hoa và lá đọng trên mép trên. */
  card: boolean;
  radius: number;
}
export interface Content {
  blocks: Block[];
  /** Chữ nằm trần trên nền trang. */
  texts: Range[];
}

const SIDES = ['top', 'right', 'bottom', 'left'] as const;
const PICTURE = /^(svg|img|canvas|input|select|textarea)$/i;

/** Màu computed luôn ở dạng `rgba(r, g, b, a)` hoặc `fn(... / a)`; không ghi alpha nghĩa là đặc. */
export function isVisibleColor(color: string) {
  const alpha = /(?:^rgba\(.*, |\/ )([\d.]+)\)$/.exec(color);
  return color !== 'transparent' && (!alpha || Number(alpha[1]) > 0.05);
}

export function readContent(root: Element): Content {
  const content: Content = { blocks: [], texts: [] };

  const visit = (element: Element) => {
    const style = getComputedStyle(element);
    if (style.display === 'none' || style.visibility === 'hidden') return;
    const { width, height } = element.getBoundingClientRect();
    // Chữ `sr-only` chỉ dành cho trình đọc màn hình, không cần né.
    if (width === 1 && height === 1) return;
    const filled = isVisibleColor(style.backgroundColor);
    const bordered =
      SIDES.filter(
        (side) =>
          parseFloat(style.getPropertyValue(`border-${side}-width`)) > 0 &&
          isVisibleColor(style.getPropertyValue(`border-${side}-color`)),
      ).length > 2;
    // Khung bọc cả trang cũng có nền nhưng không phải nội dung.
    const wrapsPage = !bordered && width > innerWidth * 0.6 && height >= innerHeight * 0.98;
    if (PICTURE.test(element.tagName) || bordered || (filled && !wrapsPage)) {
      content.blocks.push({
        element,
        card: bordered && filled,
        radius: parseFloat(style.borderTopLeftRadius) || 0,
      });
      return;
    }
    for (const node of element.childNodes) {
      if (node instanceof Element) visit(node);
      else if (node instanceof Text && node.data.trim()) {
        const range = document.createRange();
        range.selectNodeContents(node);
        content.texts.push(range);
      }
    }
  };
  for (const child of root.children) if (!child.hasAttribute('data-season')) visit(child);
  return content;
}
