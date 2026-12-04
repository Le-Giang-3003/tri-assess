// ⚠ FILE NÀY ĐƯỢC SINH RA bởi docs/plans/apidog/build.mjs — đừng sửa tay.
//
// Dán vào ApiDog khi import không giữ được script cấp collection:
//   Project Settings → Pre/Post Processors → Custom Script.
// Xem docs/plans/apidog/README.md §3.

// TỰ GÁN TOKEN — phần 2/2: bắt mọi response có phiên đăng nhập.
//
// Chạy sau MỌI ca, nên bất kỳ response nào mang `data.accessToken` — /auth/login, /auth/refresh,
// /auth/google/callback — đều ghi lại {{token}} và cặp refresh của nó. Đổi tài khoản = đăng nhập
// lại, không dán tay vào đâu.
//
// Token theo VAI được điền thêm theo `data.user.roles`, và ba biến "người ngoài phân công"
// (tokenCouncil, tokenOtherLecturer, tokenOtherStudent) điền theo EMAIL — vì "ở hội đồng của lượt
// này" và "không phải GVHD của nhóm này" là PHÂN CÔNG, không phải role, nên không đọc được từ JWT.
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

let session = null;
try {
    const body = pm.response.json();
    if (body && body.data && body.data.accessToken) session = body.data;
} catch (e) {
    session = null; // response không phải JSON (file tải về, 204, ProblemDetails)
}

if (session) {
    triSave("token", session.accessToken);
    triSave("refreshToken", session.refreshToken);

    const user = session.user || {};
    const roles = Array.isArray(user.roles) ? user.roles : [];
    const email = String(user.email || "").toLowerCase();

    triSave("activeEmail", user.email);
    triSave("activeRoles", roles.join(","));
    triSave("userId", user.id);

    const pin = function (variable) {
        triSave(variable, session.accessToken);
        triSave("refresh" + variable.charAt(0).toUpperCase() + variable.slice(1), session.refreshToken);
    };

    // Một tài khoản có thể kiêm nhiều vai (PM thường kiêm Lecturer) — điền hết.
    const byRole = {
        Admin: "tokenAdmin",
        ProgramManager: "tokenPm",
        Lecturer: "tokenLecturer",
        Student: "tokenStudent",
    };
    roles.forEach(function (role) { if (byRole[role]) pin(byRole[role]); });

    // Ba biến theo EMAIL — phân công, không phải role.
    const byEmail = {
        councilEmail: "tokenCouncil",
        otherLecturerEmail: "tokenOtherLecturer",
        otherStudentEmail: "tokenOtherStudent",
    };
    Object.keys(byEmail).forEach(function (inputVar) {
        const want = String(triGet(inputVar) || "").toLowerCase();
        if (!want || !email || want !== email) return;
        pin(byEmail[inputVar]);
    });

    console.log("🔑 Token đã gán cho " + user.email + " [" + roles.join(", ") + "]");
}
