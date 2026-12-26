import { readFileSync } from 'node:fs';
import { join } from 'node:path';

import ts from 'typescript';
import type { Plugin } from 'vite';

/**
 * Đổi ngôn ngữ giao diện mà KHÔNG phải bọc tay `t()` quanh từng câu: mã nguồn viết tiếng Việt như
 * thường, lúc build mọi câu tiếng Việt được thay bằng lời gọi tra `src/locales/en.json` (khoá là
 * chính câu tiếng Việt). Cách thêm câu mới: README §11.
 */

type Dictionary = Record<string, string>;

const DICTIONARY = join(import.meta.dirname, '../src/locales/en.json');
export const readDictionary = () => JSON.parse(readFileSync(DICTIONARY, 'utf8')) as Dictionary;

// Bỏ `×` và `÷` — nằm giữa dải chữ có dấu nhưng không phải chữ.
const ACCENTED = /[À-ÖØ-öø-ỹ]/;
/** Phần tử nằm trong dòng chữ: gộp vào câu để bản dịch đổi được trật tự từ. */
const INLINE = new Set(['a', 'b', 'code', 'em', 'i', 'kbd', 'span', 'strong', 'Link']);
const ENTITIES: Dictionary = { ldquo: '“', rdquo: '”', quot: '"', amp: '&', nbsp: '\u00a0' };

const decode = (text: string) =>
  text.replace(/&(\w+);/g, (whole, name: string) => ENTITIES[name] ?? whole);

/** Quy tắc khoảng trắng của JSX: bỏ thụt dòng, nối các dòng có chữ bằng một dấu cách. */
const jsxText = (raw: string) => {
  const lines = raw.split(/\r?\n/);
  return decode(
    lines
      .map((line, i) => {
        const start = i ? line.replace(/^[ \t]+/, '') : line;
        return i < lines.length - 1 ? start.replace(/[ \t]+$/, '') : start;
      })
      .filter(Boolean)
      .join(' '),
  );
};

/** Trả mã đã thay và danh sách khoá; `code` là `null` khi file không có câu nào. */
export function translateSource(source: string, fileName: string, dictionary: Dictionary) {
  const keys = new Set<string>();
  const file = ts.createSourceFile(
    fileName,
    source,
    ts.ScriptTarget.Latest,
    true,
    fileName.endsWith('x') ? ts.ScriptKind.TSX : ts.ScriptKind.TS,
  );
  // Câu không dấu ("Xem", "Xong") chỉ nhận ra được khi đã có trong từ điển.
  const isUiText = (text: string) => ACCENTED.test(text) || Object.hasOwn(dictionary, text.trim());

  const call = (fn: '__t' | '__x', text: string, args: string[], original: string) => {
    const key = text.trim();
    keys.add(key);
    const [before, after] = text.split(key) as [string, string];
    const result = `${fn}(${[JSON.stringify(key), ...args].join(', ')})`;
    const spaced =
      fn === '__x'
        ? `${before && `{${JSON.stringify(before)}}`}{${result}}${after && `{${JSON.stringify(after)}}`}`
        : [before && JSON.stringify(before), result, after && JSON.stringify(after)]
            .filter(Boolean)
            .join(' + ');
    // Giữ nguyên số dòng, để vị trí lỗi trong DevTools vẫn đúng dòng mà không cần source map riêng.
    const lines = (s: string) => s.split('\n').length - 1;
    const padding = '\n'.repeat(Math.max(0, lines(original) - lines(spaced)));
    return fn === '__x' ? spaced.replace(/\}$/, () => `${padding}}`) : `(${spaced}${padding})`;
  };

  const emit = (node: ts.Node): string => {
    if (ts.isImportDeclaration(node) || ts.isTypeNode(node)) return node.getFullText();
    const leading = source.slice(node.getFullStart(), node.getStart());

    if (ts.isStringLiteralLike(node) && isUiText(node.text)) {
      const attribute = ts.isJsxAttribute(node.parent);
      const text = attribute ? decode(node.text) : node.text;
      const result = call('__t', text, [], node.getText());
      return leading + (attribute ? `{${result}}` : result);
    }
    if (ts.isTemplateExpression(node)) {
      const text = node.templateSpans.reduce(
        (all, span, i) => `${all}{${i}}${span.literal.text}`,
        node.head.text,
      );
      if (isUiText(text)) {
        const args = node.templateSpans.map((span) => emit(span.expression));
        return leading + call('__t', text, args, node.getText());
      }
    }
    if (ts.isJsxElement(node) || ts.isJsxFragment(node)) {
      const [open, close] = ts.isJsxElement(node)
        ? [node.openingElement, node.closingElement]
        : [node.openingFragment, node.closingFragment];
      return emit(open) + emitChildren(node.children) + close.getFullText();
    }

    let result = '';
    let at = node.getFullStart();
    ts.forEachChild(node, (child) => {
      result += source.slice(at, child.getFullStart()) + emit(child);
      at = child.getEnd();
    });
    return result + source.slice(at, node.getEnd());
  };

  /** Gộp chữ, `{biểu thức}` và phần tử trong dòng đứng liền nhau thành MỘT câu `{0} … {1}`. */
  const emitChildren = (children: readonly ts.JsxChild[]) => {
    let result = '';
    let run: ts.JsxChild[] = [];
    const flush = () => {
      const args: string[] = [];
      let literal = '';
      let text = '';
      for (const child of run) {
        if (ts.isJsxText(child)) {
          literal += jsxText(child.text);
          text += jsxText(child.text);
        } else if (ts.isJsxExpression(child)) {
          if (!child.expression) continue;
          if (ts.isStringLiteralLike(child.expression)) {
            literal += child.expression.text;
            text += child.expression.text;
          } else {
            text += `{${args.length}}`;
            args.push(emit(child.expression));
          }
        } else {
          text += `{${args.length}}`;
          args.push(emit(child));
        }
      }
      const original = run.map((child) => child.getFullText()).join('');
      result +=
        isUiText(literal) || (literal.trim() && isUiText(text))
          ? call('__x', text, args, original)
          : run.map(emit).join('');
      run = [];
    };
    for (const child of children) {
      const tag = ts.isJsxElement(child) ? child.openingElement.tagName.getText() : '';
      if (ts.isJsxText(child) || ts.isJsxExpression(child) || INLINE.has(tag)) run.push(child);
      else {
        flush();
        result += emit(child);
      }
    }
    flush();
    return result;
  };

  const code = emit(file);
  return {
    keys,
    code: keys.size ? `import { t as __t, x as __x } from '@/lib/i18n';${code}` : null,
  };
}

export function i18nPlugin(): Plugin {
  return {
    name: 'triassess-i18n',
    enforce: 'pre',
    transform(source, id) {
      const path = id.split('?')[0].replaceAll('\\', '/');
      if (id.includes('?raw') || !/\/frontend\/src\/.*\.tsx?$/.test(path)) return;
      if (/\.test\.tsx?$|\/src\/test\/|\/lib\/i18n\.ts$/.test(path)) return;
      const { code } = translateSource(source, path, readDictionary());
      return code === null ? undefined : { code, map: null };
    },
  };
}
