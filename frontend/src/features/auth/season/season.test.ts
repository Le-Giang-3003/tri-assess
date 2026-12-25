import { expect, test } from 'vitest';

import { seasonOfMonth } from './season';

test.each([
  ['spring', [1, 2, 3]],
  ['summer', [4, 5, 6]],
  ['autumn', [7, 8, 9]],
  ['winter', [10, 11, 12]],
] as const)('%s', (season, months) => {
  expect(months.map(seasonOfMonth)).toEqual(months.map(() => season));
});
