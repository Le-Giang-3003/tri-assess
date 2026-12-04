// ⚠ FILE NÀY ĐƯỢC SINH RA bởi docs/plans/apidog/build.mjs — đừng sửa tay.
//
// Dán vào ApiDog khi import không giữ được script cấp collection:
//   Project Settings → Pre/Post Processors → Custom Script.
// Xem docs/plans/apidog/README.md §3.

// TỰ GÁN TOKEN — phần 1/2: giữ cho MỌI token còn sống.
//
// Access token sống 15 phút (FR-AUTH-02). Bộ ApiDog này ghim token theo vai ở các ca deny của
// NFR-05 (`{{tokenStudent}}` gọi endpoint của PM để lấy 403 FORBIDDEN_ROLE), nên một token hết
// hạn không làm ca đó đỏ — nó làm ca đó trả 401 TOKEN_EXPIRED, tức là PASS/FAIL theo đồng hồ.
// Vì vậy script xoay vòng CẢ TÁM cặp token, không chỉ cặp đang hoạt động.
// Ghi biến. Viết vào environment TRƯỚC (ApiDog và Postman đều cho environment thắng),
// rồi thử collection scope cho trường hợp bộ này chạy mà không chọn environment nào.
const triSave = (k, v) => {
    if (!k || v === undefined || v === null || v === "") return;
    const s = String(v);
    try { pm.environment.set(k, s); } catch (e) { /* không có environment đang chọn */ }
    try { pm.collectionVariables.set(k, s); } catch (e) { /* ApiDog: module variable */ }
};
const triGet = (k) => {
    try { const v = pm.variables.get(k); if (v) return String(v); } catch (e) { /* bỏ qua */ }
    try { const v = pm.environment.get(k); if (v) return String(v); } catch (e) { /* bỏ qua */ }
    return "";
};

function triJwtExpiry(value) {
    try {
        const payload = value.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
        const json = typeof atob === "function"
            ? atob(payload)
            : require("buffer").Buffer.from(payload, "base64").toString("utf8");
        const exp = JSON.parse(json).exp;
        return typeof exp === "number" ? exp * 1000 : null;
    } catch (e) {
        return null; // không phải JWT đọc được — để backend tự từ chối
    }
}

const url = pm.request.url.toString();

// Request xác thực tự lo token của chúng — refresh ở đây sẽ thành đệ quy.
if (/\/auth\/(login|refresh|google)/.test(url)) return;

const PAIRS = [["token","refreshToken"],["tokenAdmin","refreshTokenAdmin"],["tokenPm","refreshTokenPm"],["tokenLecturer","refreshTokenLecturer"],["tokenStudent","refreshTokenStudent"],["tokenCouncil","refreshTokenCouncil"],["tokenOtherLecturer","refreshTokenOtherLecturer"],["tokenOtherStudent","refreshTokenOtherStudent"]];

PAIRS.forEach(function (pair) {
    const tokenVar = pair[0];
    const refreshVar = pair[1];

    const token = triGet(tokenVar);
    if (!token) return;                         // vai này chưa đăng nhập lần nào

    const expiresAt = triJwtExpiry(token);
    if (expiresAt === null) return;             // không đọc được exp — để server từ chối
    if (expiresAt - Date.now() > 60000) return; // còn > 60 giây

    const refreshToken = triGet(refreshVar);
    if (!refreshToken) {
        console.warn("⚠ {{" + tokenVar + "}} hết hạn và không có {{" + refreshVar + "}} — đăng nhập lại vai đó.");
        return;
    }

    console.log("↻ " + tokenVar + " hết hạn — đang tự refresh…");

    pm.sendRequest({
        url: pm.variables.replaceIn("{{baseUrl}}/auth/refresh"),
        method: "POST",
        header: { "Content-Type": "application/json" },
        body: { mode: "raw", raw: JSON.stringify({ refreshToken: refreshToken }) },
    }, function (err, res) {
        if (err || !res || res.code !== 200) {
            console.warn("⚠ Refresh " + tokenVar + " thất bại — đăng nhập lại vai đó.");
            return;
        }

        try {
            const data = res.json().data;
            triSave(tokenVar, data.accessToken);
            triSave(refreshVar, data.refreshToken);
            // Cặp đang hoạt động cũng là {{token}} — giữ cho hai chỗ không lệch.
            if (tokenVar === "token") triSave("refreshToken", data.refreshToken);
            console.log("✓ Đã refresh " + tokenVar);
        } catch (e) {
            console.warn("⚠ Không đọc được response của /auth/refresh.");
        }
    });
});
