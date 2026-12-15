// progress-store.js (T5.3) — NƠI DUY NHẤT đọc/ghi localStorage (RULES §5).
// Tiến độ chế độ khách: server tính toán (XP, streak, SRS), trình duyệt chỉ lưu và gộp kết quả API (ARCHITECTURE §6).

export const STORAGE_KEY = 'hanbit.progress.v1';
export const SETTINGS_KEY = 'hanbit.settings.v1';
export const BACKUP_PREFIX = 'hanbit.progress.backup.';
export const SCHEMA_VERSION = 2; // 2 (T12.5): thêm games — thành tích trò chơi ôn từ
export const CHANGED_EVENT = 'hanbit:progress-changed';

let memoryFallback = null; // localStorage bị chặn/đầy → giữ trong bộ nhớ trang
let cached = null;
let lastIssue = null; // 'corrupt' | 'version' | 'unavailable' | null

/** Tiến độ trống (giống LearnerProgress.Empty ở C#). */
export function emptyProgress(now = new Date()) {
  return { schemaVersion: SCHEMA_VERSION, createdAt: now.toISOString(), lessons: {}, cards: {}, activity: [], totalXp: 0, games: {} };
}

const isObject = (v) => v !== null && typeof v === 'object' && !Array.isArray(v);

/** Kiểm tra cấu trúc tối thiểu — giá trị chi tiết do server validate khi nhập file (T5.5). */
export function isValidProgress(value) {
  return isObject(value)
    && value.schemaVersion === SCHEMA_VERSION
    && typeof value.createdAt === 'string'
    && isObject(value.lessons)
    && isObject(value.cards)
    && Array.isArray(value.activity)
    && Number.isFinite(value.totalXp)
    && isObject(value.games);
}

/**
 * Đưa dữ liệu schema cũ lên bản hiện tại (giống ProgressImporter.Migrations ở C#). Không đổi → trả lại chính đối tượng đó.
 * 1 → 2: thêm games rỗng.
 */
export function migrate(value) {
  if (isObject(value) && value.schemaVersion === 1) {
    return { ...value, schemaVersion: 2, games: isObject(value.games) ? value.games : {} };
  }
  return value;
}

function storage() {
  try {
    const s = window.localStorage;
    const probe = '__hanbit_probe__';
    s.setItem(probe, '1');
    s.removeItem(probe);
    return s;
  } catch {
    lastIssue = 'unavailable';
    return null;
  }
}

function backup(raw) {
  try {
    window.localStorage.setItem(`${BACKUP_PREFIX}${Date.now()}`, raw);
  } catch {
    // không sao lưu được → bỏ qua, vẫn không làm hỏng trang
  }
}

/**
 * Đọc tiến độ. JSON hỏng hoặc khác SchemaVersion → cất bản gốc vào khóa sao lưu, dùng tiến độ trống,
 * <see cref="issue"/> cho biết lý do (trang hiện thông báo). Không bao giờ ném lỗi.
 */
export function load() {
  if (cached) {
    return cached;
  }

  const s = storage();
  if (!s) {
    cached = memoryFallback ?? emptyProgress();
    return cached;
  }

  const raw = s.getItem(STORAGE_KEY);
  if (raw === null) {
    cached = emptyProgress();
    return cached;
  }

  try {
    const original = JSON.parse(raw);
    const parsed = migrate(original);
    if (isValidProgress(parsed)) {
      cached = parsed;
      if (parsed !== original) {
        try {
          s.setItem(STORAGE_KEY, JSON.stringify(parsed)); // lưu bản đã migrate (không phát sự kiện khi đang đọc)
        } catch {
          // không ghi được → lần sau migrate lại
        }
      }
      return cached;
    }
    lastIssue = isObject(parsed) && parsed.schemaVersion !== SCHEMA_VERSION ? 'version' : 'corrupt';
  } catch {
    lastIssue = 'corrupt';
  }

  backup(raw);
  cached = emptyProgress();
  save(cached);
  return cached;
}

/** Ghi tiến độ + phát sự kiện thay đổi. Trả về false nếu chỉ lưu được trong bộ nhớ. */
export function save(progress) {
  cached = progress;
  let persisted = false;
  const s = storage();
  if (s) {
    try {
      s.setItem(STORAGE_KEY, JSON.stringify(progress));
      persisted = true;
    } catch {
      lastIssue = 'unavailable';
    }
  }
  if (!persisted) {
    memoryFallback = progress;
  }
  window.dispatchEvent(new CustomEvent(CHANGED_EVENT, { detail: progress }));
  return persisted;
}

/** Lý do lần đọc gần nhất phải bỏ dữ liệu cũ / không lưu được: 'corrupt' | 'version' | 'unavailable' | null. */
export function issue() {
  return lastIssue;
}

/** Xóa bộ nhớ đệm (test / sau khi nhập file). */
export function reset() {
  cached = null;
  lastIssue = null;
}

/**
 * Gộp kết quả POST /api/lessons/{c}/{l}/complete: bản ghi bài, thẻ mới (ghi đè theo itemId),
 * hoạt động (thay toàn bộ), cộng XP. Hàm thuần — không ghi storage.
 */
export function mergeLessonResult(progress, result) {
  const cards = { ...progress.cards };
  for (const card of result.newCards ?? []) {
    cards[card.itemId] = card;
  }
  return {
    ...progress,
    lessons: { ...progress.lessons, [result.lessonKey]: result.lessonRecord },
    cards,
    activity: result.activity ?? progress.activity,
    totalXp: progress.totalXp + Math.max(0, result.xp ?? 0),
  };
}

/** Gộp + lưu kết quả hoàn thành bài; trả về tiến độ mới. */
export function applyLessonResult(result) {
  const next = mergeLessonResult(load(), result);
  save(next);
  return next;
}

/** Tập key "course/lesson" đã hoàn thành. */
export function completedLessons(progress = load()) {
  return new Set(Object.entries(progress.lessons).filter(([, r]) => r?.status === 'completed').map(([k]) => k));
}

/** Phần tiến độ gửi kèm khi hoàn thành bài (server không lưu gì). */
export function lessonContext(lessonKey, progress = load()) {
  return {
    previous: progress.lessons[lessonKey] ?? null,
    cards: Object.values(progress.cards),
    activity: progress.activity,
  };
}

// ── Cài đặt (chế độ sáng/tối) — chốt 2026-11-23: lưu qua progress-store.js ──

export function loadSettings() {
  const s = storage();
  try {
    const parsed = JSON.parse(s?.getItem(SETTINGS_KEY) ?? '{}');
    return isObject(parsed) ? parsed : {};
  } catch {
    return {};
  }
}

export function saveSettings(patch) {
  const next = { ...loadSettings(), ...patch };
  try {
    storage()?.setItem(SETTINGS_KEY, JSON.stringify(next));
  } catch {
    // bỏ qua — chỉ mất lựa chọn giao diện
  }
  return next;
}

// ── Sao lưu / khôi phục (T5.5) ──

/** Tên file sao lưu: hanbit-backup-YYYYMMDD.json (ARCHITECTURE §6). */
export function backupFileName(date = new Date()) {
  const pad = (n) => String(n).padStart(2, '0');
  return `hanbit-backup-${date.getFullYear()}${pad(date.getMonth() + 1)}${pad(date.getDate())}.json`;
}

/** Nội dung file sao lưu (JSON thụt lề cho dễ đọc). */
export function exportJson(progress = load()) {
  return JSON.stringify(progress, null, 2);
}

/** Thay toàn bộ tiến độ bằng bản đã được server kiểm tra (POST /api/progress/validate). */
export function replaceProgress(progress) {
  if (!isValidProgress(progress)) {
    throw new Error('Tiến độ không hợp lệ.');
  }
  lastIssue = null;
  markReplace(); // đã đăng nhập → thay bản trên tài khoản, không gộp
  return save(progress);
}

/** Xóa tiến độ (bắt đầu lại từ đầu). */
export function clearProgress() {
  lastIssue = null;
  markReplace();
  return save(emptyProgress());
}

// ── Ôn tập (T6.3) ──

/** Gộp kết quả POST /api/reviews/grade: ghi đè thẻ, thay hoạt động, cộng XP. Hàm thuần. */
export function mergeReviewResult(progress, result) {
  return {
    ...progress,
    cards: { ...progress.cards, [result.card.itemId]: result.card },
    activity: result.activity ?? progress.activity,
    totalXp: progress.totalXp + Math.max(0, result.xp ?? 0),
  };
}

/** Gộp + lưu kết quả chấm một thẻ. */
export function applyReviewResult(result) {
  const next = mergeReviewResult(load(), result);
  save(next);
  return next;
}

// ── Đồng bộ tài khoản (T8.3) — trạng thái do progress-sync.js dùng ──

export const SYNC_KEY = 'hanbit.sync.v1';

/**
 * Trạng thái đồng bộ: tiến độ trên máy thuộc tài khoản nào (`userId`; không có = dữ liệu khách), XP ngay sau lần đồng bộ
 * trước (`baseXp` — server chỉ cộng phần XP kiếm thêm), `replace` = lần gửi tới phải THAY bản trên tài khoản (nhập file / xóa).
 * @returns {{ userId?: string, baseXp?: number, syncedAt?: string, replace?: boolean }}
 */
export function loadSyncState() {
  try {
    const parsed = JSON.parse(storage()?.getItem(SYNC_KEY) ?? '{}');
    return isObject(parsed) ? parsed : {};
  } catch {
    return {};
  }
}

export function saveSyncState(state) {
  try {
    const s = storage();
    if (state) {
      s?.setItem(SYNC_KEY, JSON.stringify(state));
    } else {
      s?.removeItem(SYNC_KEY);
    }
  } catch {
    // bỏ qua — lần sau đồng bộ lại theo chế độ gộp
  }
}

/** Đánh dấu thay hẳn bản trên tài khoản ở lần đồng bộ tới (chỉ khi tiến độ trên máy đã gắn với tài khoản). */
function markReplace() {
  const state = loadSyncState();
  if (state.userId) {
    saveSyncState({ ...state, replace: true });
  }
}

/** Cất bản hiện tại vào khóa sao lưu (trước khi thay bằng tiến độ của tài khoản khác). */
export function backupCurrent() {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw !== null) {
      backup(raw);
    }
  } catch {
    // không sao lưu được → bỏ qua
  }
}

/** Sau khi đăng xuất (đã đồng bộ): xóa tiến độ + trạng thái đồng bộ trên máy — tiến độ vẫn nằm trên tài khoản. */
export function forgetAccountProgress() {
  lastIssue = null;
  saveSyncState(null);
  try {
    storage()?.removeItem(SUMMARY_KEY); // số liệu offline của tài khoản
  } catch {
    // bỏ qua
  }
  return save(emptyProgress());
}

// ── Số liệu tóm tắt lần trước (giai đoạn 10 — xem offline) ──

export const SUMMARY_KEY = 'hanbit.summary.v1';

/** Lưu phản hồi /api/progress/summary gần nhất (server đã tính) để dashboard hiện khi mất mạng. */
export function saveLastSummary(summary) {
  try {
    storage()?.setItem(SUMMARY_KEY, JSON.stringify({ savedAt: new Date().toISOString(), summary }));
  } catch {
    // bỏ qua — chỉ mất số liệu offline
  }
}

/** Số liệu tóm tắt lần trước: { savedAt, summary } hoặc null. */
export function loadLastSummary() {
  try {
    const parsed = JSON.parse(storage()?.getItem(SUMMARY_KEY) ?? 'null');
    return isObject(parsed) && isObject(parsed.summary) ? parsed : null;
  } catch {
    return null;
  }
}

// ── Thành tích trò chơi ôn từ (T12.5) — server chấm sao (POST /api/vocab/result), trình duyệt lưu ──

/** Các trò theo thứ tự trên trang chủ đề (key trong games["{chủ đề}/{trò}"]). */
export const VOCAB_GAMES = Object.freeze(['flashcard', 'match', 'build', 'write', 'speak']);

/** Thành tích một trò trong chủ đề: { stars, bestTimeMs, plays, lastPlayedAt } hoặc null. */
export function gameRecord(topic, game, progress = load()) {
  return progress.games?.[`${topic}/${game}`] ?? null;
}

/** Tổng sao của chủ đề (tối đa 3 × số trò). */
export function topicStars(topic, progress = load()) {
  return VOCAB_GAMES.reduce((sum, game) => sum + (gameRecord(topic, game, progress)?.stars ?? 0), 0);
}

/** Gộp kết quả POST /api/vocab/result ({ key, record }): ghi đè thành tích. Hàm thuần. */
export function mergeGameResult(progress, result) {
  return { ...progress, games: { ...(progress.games ?? {}), [result.key]: result.record } };
}

/** Gộp + lưu kết quả một lượt chơi. */
export function applyGameResult(result) {
  const next = mergeGameResult(load(), result);
  save(next);
  return next;
}
