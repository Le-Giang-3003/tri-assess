import { globSync, readFileSync } from 'node:fs';

import { expect, it } from 'vitest';

import { readDictionary, translateSource } from './plugin';

const dictionary = readDictionary();
const keys = new Set<string>();
for (const file of globSync('src/**/*.{ts,tsx}')) {
  if (/\.test\.tsx?$|[\\/]test[\\/]|[\\/]i18n\.ts$/.test(file)) continue;
  for (const key of translateSource(readFileSync(file, 'utf8'), file, dictionary).keys)
    keys.add(key);
}

it('mọi câu trên giao diện đều có bản tiếng Anh trong src/locales/en.json', () => {
  expect([...keys].filter((key) => !dictionary[key])).toEqual([]);
});

it('en.json không còn câu nào đã bị xoá khỏi mã nguồn', () => {
  expect(Object.keys(dictionary).filter((key) => !keys.has(key))).toEqual([]);
});

it('bản dịch giữ đủ tham số của câu gốc', () => {
  const slots = (text: string) => [...new Set(text.match(/\{\d+/g))].sort().join();
  expect(Object.entries(dictionary).filter(([vi, en]) => slots(vi) !== slots(en))).toEqual([]);
});
