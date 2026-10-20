/**
 * Trang tạm của bộ khung — CHƯA phải màn hình thật.
 *
 * Nó tồn tại để `npm run dev` chạy được và để kiểm nhanh Tailwind + design token
 * của shadcn đã nạp đúng. Người làm màn hình đầu tiên hãy thay toàn bộ file này
 * bằng `<RouterProvider>` (xem `src/app/router/`) và xoá phần nội dung dưới đây.
 */
export default function App() {
  return (
    <main className="bg-background text-foreground flex min-h-svh items-center justify-center p-6">
      <div className="bg-card w-full max-w-md rounded-xl border p-8 shadow-sm">
        <h1 className="text-2xl font-semibold tracking-tight">TriAssess</h1>
        <p className="text-muted-foreground mt-2 text-sm">
          Bộ khung frontend đã dựng xong. Chưa có màn hình nào được hiện thực.
        </p>
        <p className="text-muted-foreground mt-6 border-t pt-4 text-sm">
          Đọc <code className="bg-muted rounded px-1 py-0.5 text-xs">frontend/README.md</code> để
          biết code của bạn thuộc thư mục nào.
        </p>
      </div>
    </main>
  );
}
