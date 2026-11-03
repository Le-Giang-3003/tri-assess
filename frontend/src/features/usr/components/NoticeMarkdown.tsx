import { Fragment, type ReactNode } from 'react';

/**
 * Hiển thị `contentMarkdown` của thông báo xử lý dữ liệu. Nội dung do backend ghép từ năm mục
 * với tiêu đề `##` (PrivacyNoticeVersion.ComposeMarkdown); trong mỗi mục Admin viết đoạn văn
 * và danh sách gạch đầu dòng.
 *
 * shortcut: chỉ hiểu tiêu đề `#`, đoạn văn, danh sách `-`/`*`/`1.` và **đậm**; mọi thứ khác hiện
 * nguyên văn (không render HTML — an toàn trước XSS). Thay bằng một thư viện Markdown khi Admin
 * cần bảng, link hay ảnh.
 */
export function NoticeMarkdown({ source }: { source: string }) {
  const blocks = source.replace(/\r\n/g, '\n').split(/\n{2,}/);
  return (
    <div className="space-y-3 text-[0.95rem] leading-relaxed">
      {blocks.map((block, i) => {
        const text = block.trim();
        if (!text) return null;
        const heading = /^(#{1,6})\s+(.*)$/.exec(text);
        if (heading) {
          return (
            <h2 key={i} className="pt-3 text-base font-semibold first:pt-0">
              {inline(heading[2]!)}
            </h2>
          );
        }
        const lines = text.split('\n');
        if (lines.every((l) => /^\s*([-*]|\d+\.)\s+/.test(l))) {
          const ordered = /^\s*\d+\./.test(lines[0]!);
          const List = ordered ? 'ol' : 'ul';
          return (
            <List
              key={i}
              className={ordered ? 'list-decimal space-y-1 pl-5' : 'list-disc space-y-1 pl-5'}
            >
              {lines.map((l, j) => (
                <li key={j}>{inline(l.replace(/^\s*([-*]|\d+\.)\s+/, ''))}</li>
              ))}
            </List>
          );
        }
        return (
          <p key={i}>
            {lines.map((l, j) => (
              <Fragment key={j}>
                {j > 0 && <br />}
                {inline(l)}
              </Fragment>
            ))}
          </p>
        );
      })}
    </div>
  );
}

function inline(text: string): ReactNode[] {
  return text
    .split(/(\*\*[^*]+\*\*)/g)
    .map((part, i) =>
      part.startsWith('**') && part.endsWith('**') && part.length > 4 ? (
        <strong key={i}>{part.slice(2, -2)}</strong>
      ) : (
        part
      ),
    );
}
