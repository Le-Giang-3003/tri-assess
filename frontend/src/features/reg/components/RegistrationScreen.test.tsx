import { fireEvent, render, screen } from '@testing-library/react';
import { expect, it, vi } from 'vitest';

import type { RegistrationVersion } from '../types';
import { SupervisorActions } from './RegistrationScreen';

vi.mock('../api/reg-api', () => ({ useReviewVersion: () => ({}) }));

const version = {
  id: 3,
  versionLabel: '1.1',
  status: 'Approved',
  featureCount: 2,
} as RegistrationVersion;

it.each([true, false])('cảnh báo chốt baseline sớm khi Review 2 chưa đóng: %s', (review2Open) => {
  render(
    <SupervisorActions
      version={version}
      baselineDeadline="2026-12-31T00:00:00Z"
      hasBaseline={false}
      review2Open={review2Open}
    />,
  );
  fireEvent.click(screen.getByRole('button', { name: 'Chốt baseline' }));
  expect(screen.queryAllByText(/Review 2 chưa đóng/)).toHaveLength(review2Open ? 1 : 0);
});
