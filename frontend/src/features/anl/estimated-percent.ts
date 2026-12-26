/** Phần trăm ƯỚC LƯỢNG: nhanh lúc đầu, chậm dần rồi đứng ở 95% cho tới khi đồng bộ thật sự xong. */
export function estimatedPercent(elapsedMs: number) {
  return Math.max(1, Math.round(95 * (1 - Math.exp(-elapsedMs / 3000))));
}
