import { createContext, useContext } from 'react';

/**
 * Thời điểm dashboard được tải (ms). Panel nào tính khoảng thời gian ("7 ngày gần nhất") đọc mốc
 * này thay vì `Date.now()`, để nút "Tải lại" của trang dời khoảng đó cùng lúc cho mọi panel.
 */
export const DashboardClock = createContext<number>(Date.now());

export const useDashboardClock = () => useContext(DashboardClock);
