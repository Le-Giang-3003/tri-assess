/**
 * SCR-01 · Tác phẩm đồ họa Tam giác hóa Đánh giá (Triangulation Graphic)
 * Tái tạo hình học tam giác đều chuẩn mực 100%:
 * - Bo tròn 3 đầu cực mượt (R=36, tiếp tuyến liên tục không bị phẳng hay cắt góc).
 * - Vòng tròn trắng ở tâm nằm CHÍNH GIỮA tuyệt đối, cách đều cả 3 đỉnh và 3 cạnh.
 * - 3 khe rãnh trắng 120 độ có chiều dài và tỷ lệ đối xứng hoàn hảo.
 * - 3 Sector đa màu: Internal (Cam), External (Xanh dương), Industry (Tím).
 * - Tâm tròn trắng chứa nón tốt nghiệp viền cam sắc nét.
 */
export function AssessmentTriangle() {
  return (
    <div className="relative mx-auto flex w-full max-w-[420px] items-center justify-center select-none">
      {/* Vệt hào quang ấm áp lan toả nhẹ phía sau */}
      <div
        className="pointer-events-none absolute inset-0 -m-5 rounded-full opacity-45 blur-2xl"
        style={{
          background:
            'radial-gradient(circle at 50% 50%, rgba(251,146,60,0.35) 0%, rgba(59,130,246,0.18) 45%, rgba(168,85,247,0.18) 70%, transparent 100%)',
        }}
        aria-hidden="true"
      />

      <svg
        viewBox="0 0 400 370"
        className="relative z-10 w-full drop-shadow-[0_18px_30px_rgba(234,88,12,0.16)]"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
      >
        <defs>
          {/* Gradient màu cho 3 Sector */}
          <linearGradient id="gradOrangeSector" x1="200" y1="60" x2="200" y2="205" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#FFA06A" />
            <stop offset="30%" stopColor="#FB8133" />
            <stop offset="100%" stopColor="#FA6400" />
          </linearGradient>

          <linearGradient id="gradBlueSector" x1="70" y1="205" x2="200" y2="285" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#60A5FA" />
            <stop offset="45%" stopColor="#3B82F6" />
            <stop offset="100%" stopColor="#2563EB" />
          </linearGradient>

          <linearGradient id="gradPurpleSector" x1="330" y1="205" x2="200" y2="285" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#BA7BF8" />
            <stop offset="45%" stopColor="#9333EA" />
            <stop offset="100%" stopColor="#7C3AED" />
          </linearGradient>

          {/* Đổ bóng cho vòng tròn trung tâm */}
          <filter id="centerHubShadow" x="-30%" y="-30%" width="160%" height="160%">
            <feDropShadow dx="0" dy="4" stdDeviation="6" floodColor="#0F172A" floodOpacity="0.16" />
          </filter>

          {/* Khung cắt tam giác đều đầu nhọn sắc sảo (R=6) */}
          <clipPath id="roundedTriangleClip">
            <path
              d="M 194.80 59.00
                 A 6 6 0 0 1 205.20 59.00
                 L 329.03 273.50
                 A 6 6 0 0 1 323.84 282.50
                 L 76.16 282.50
                 A 6 6 0 0 1 70.97 273.50
                 Z"
            />
          </clipPath>
        </defs>

        {/* ================= QUỸ ĐẠO VÀ CÁC HẠT NODE TRANG TRÍ ================= */}
        <circle
          cx="200"
          cy="205"
          r="160"
          stroke="#FDBA74"
          strokeWidth="1.2"
          strokeDasharray="4 6"
          strokeOpacity="0.5"
        />
        {/* Node trái */}
        <circle cx="40" cy="205" r="7" fill="#F97316" />
        <circle cx="40" cy="205" r="12" stroke="#FDBA74" strokeWidth="1" strokeOpacity="0.4" />
        {/* Node phải */}
        <circle cx="360" cy="180" r="6" fill="#F97316" />
        <circle cx="360" cy="180" r="11" stroke="#FDBA74" strokeWidth="1" strokeOpacity="0.4" />

        {/* ================= KHỐI TAM GIÁC CHÍNH (ĐỒNG TÂM TẠI (200, 205)) ================= */}
        <g clipPath="url(#roundedTriangleClip)">
          {/* 1. Sector Top: INTERNAL (Cam) */}
          <path
            d="M 200 205 L -50 61 L -50 -50 L 450 -50 L 450 61 Z"
            fill="url(#gradOrangeSector)"
          />

          {/* 2. Sector Bottom-Left: EXTERNAL (Xanh dương) */}
          <path
            d="M 200 205 L -50 61 L -50 450 L 200 450 Z"
            fill="url(#gradBlueSector)"
          />

          {/* 3. Sector Bottom-Right: INDUSTRY (Tím) */}
          <path
            d="M 200 205 L 450 61 L 450 450 L 200 450 Z"
            fill="url(#gradPurpleSector)"
          />

          {/* 3 Khe rãnh trắng phân tách 120 độ cân xứng tuyệt đối */}
          {/* Rãnh 1: Thẳng đứng xuống chia đôi External và Industry */}
          <line x1="200" y1="205" x2="200" y2="330" stroke="#FFFFFF" strokeWidth="7" strokeLinecap="round" />
          {/* Rãnh 2: Nghiêng lên trái chia Internal và External */}
          <line x1="200" y1="205" x2="50" y2="118" stroke="#FFFFFF" strokeWidth="7" strokeLinecap="round" />
          {/* Rãnh 3: Nghiêng lên phải chia Internal và Industry */}
          <line x1="200" y1="205" x2="350" y2="118" stroke="#FFFFFF" strokeWidth="7" strokeLinecap="round" />
        </g>

        {/* ================= ICON VÀ NHÃN CỦA TỪNG KHỐI ================= */}

        {/* --- 1. INTERNAL (ĐỈNH TRÊN - CAM) --- */}
        <g transform="translate(200, 116)">
          {/* Icon nhóm 3 người */}
          <g stroke="#FFFFFF" strokeWidth="2.3" strokeLinecap="round" strokeLinejoin="round" fill="none">
            {/* Người ở giữa */}
            <circle cx="0" cy="-14" r="6" />
            <path d="M -9 3 C -9 -2, -5 -6, 0 -6 C 5 -6, 9 -2, 9 3" />
            {/* Người bên trái */}
            <circle cx="-13" cy="-10" r="4.5" />
            <path d="M -19 4 C -19 0.5, -17 -2.5, -13 -2.5 C -11.5 -2.5, -10.2 -1.8, -9 -0.5" />
            {/* Người bên phải */}
            <circle cx="13" cy="-10" r="4.5" />
            <path d="M 9 -0.5 C 10.2 -1.8, 11.5 -2.5, 13 -2.5 C 17 -2.5, 19 0.5, 19 4" />
          </g>
          {/* Chữ Internal */}
          <text
            x="0"
            y="23"
            textAnchor="middle"
            fill="#FFFFFF"
            fontSize="15"
            fontWeight="500"
            fontFamily="var(--font-sans), system-ui, sans-serif"
            letterSpacing="-0.2px"
          >
            Internal
          </text>
        </g>

        {/* --- 2. EXTERNAL (ĐÁY TRÁI - XANH DƯƠNG) --- */}
        <g transform="translate(140, 246)">
          {/* Icon Toà nhà Hội đồng / Landmark */}
          <g stroke="#FFFFFF" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" fill="none">
            {/* Mái tam giác */}
            <path d="M -16 -11 L 0 -21 L 16 -11 Z" />
            {/* Thanh đà ngang trên */}
            <line x1="-16" y1="-9" x2="16" y2="-9" />
            {/* 4 Cột trụ */}
            <line x1="-12" y1="-9" x2="-12" y2="4" />
            <line x1="-4" y1="-9" x2="-4" y2="4" />
            <line x1="4" y1="-9" x2="4" y2="4" />
            <line x1="12" y1="-9" x2="12" y2="4" />
            {/* Bậc thềm đáy */}
            <line x1="-17" y1="4" x2="17" y2="4" />
            <line x1="-19" y1="8" x2="19" y2="8" />
          </g>
          {/* Chữ External */}
          <text
            x="0"
            y="26"
            textAnchor="middle"
            fill="#FFFFFF"
            fontSize="15"
            fontWeight="500"
            fontFamily="var(--font-sans), system-ui, sans-serif"
            letterSpacing="-0.2px"
          >
            External
          </text>
        </g>

        {/* --- 3. INDUSTRY (ĐÁY PHẢI - TÍM) --- */}
        <g transform="translate(260, 246)">
          {/* Icon Chiếc cặp Briefcase */}
          <g stroke="#FFFFFF" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" fill="none">
            {/* Thân cặp */}
            <rect x="-16" y="-12" width="32" height="21" rx="4" />
            {/* Quai xách */}
            <path d="M -6 -12 V -17 C -6 -18.5 -4.5 -20 -3 -20 H 3 C 4.5 -20 6 -18.5 6 -17 V -12" />
            {/* Khoá và đường ngang */}
            <path d="M -16 -3 H -5" />
            <path d="M 5 -3 H 16" />
            <rect x="-4.5" y="-5" width="9" height="5.5" rx="1.5" />
          </g>
          {/* Chữ Industry */}
          <text
            x="0"
            y="26"
            textAnchor="middle"
            fill="#FFFFFF"
            fontSize="15"
            fontWeight="500"
            fontFamily="var(--font-sans), system-ui, sans-serif"
            letterSpacing="-0.2px"
          >
            Industry
          </text>
        </g>

        {/* ================= TÂM TRÒN TRẮNG CHÍNH TÂM (200, 205) ================= */}
        <circle cx="200" cy="205" r="44" fill="#FFFFFF" filter="url(#centerHubShadow)" />

        {/* Icon Nón tốt nghiệp Graduation Cap viền cam nổi bật ở tâm */}
        <g transform="translate(200, 205)">
          <g stroke="#FA6400" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" fill="none">
            {/* Mũ chóp hình thoi */}
            <path d="M 0 -13 L 20 -4 L 0 5 L -20 -4 Z" />
            {/* Thân mũ bên dưới */}
            <path d="M -13 0 V 9 C -13 13, 0 16, 0 16 C 0 16, 13 13, 13 9 V 0" />
            {/* Dây tua mũ bên phải */}
            <path d="M 13 -1 V 10" />
            <circle cx="13" cy="11.5" r="1.5" fill="#FA6400" />
          </g>
        </g>
      </svg>
    </div>
  );
}
