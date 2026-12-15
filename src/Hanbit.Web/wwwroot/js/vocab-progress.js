// Sao & kỷ lục trò chơi ôn từ (T12.5): gửi kết quả lượt chơi cho server chấm (POST /api/vocab/result),
// lưu thành tích qua progress-store.js, hiện sao trên trang danh sách chủ đề + trang chủ đề.
import { apiFetch } from './api.js';
import { playSound } from './sound-effects.js';
import { applyGameResult, CHANGED_EVENT, gameRecord, load, topicStars, VOCAB_GAMES } from './progress-store.js';

export const MAX_STARS = 3;

/** 12345 → "12,3 giây"; 75400 → "1 phút 15,4 giây". */
export function formatDuration(ms) {
  const tenths = Math.floor(ms / 100);
  const minutes = Math.floor(tenths / 600);
  const seconds = (tenths % 600) / 10;
  const secondsText = `${seconds.toFixed(1).replace('.', ',')} giây`;
  return minutes > 0 ? `${minutes} phút ${secondsText}` : secondsText;
}

/** "★★☆" — chuỗi sao cho người đọc màn hình đi kèm aria-label riêng. */
export function starText(stars, max = MAX_STARS) {
  const filled = Math.max(0, Math.min(max, stars | 0));
  return '★'.repeat(filled) + '☆'.repeat(max - filled);
}

/**
 * Gửi kết quả một lượt và lưu thành tích mới.
 * @param {string} topic
 * @param {'flashcard'|'match'|'build'|'write'} game
 * @param {{ correct: number, total: number, hinted?: number, mistakes?: number, timeMs?: number }} run
 * @returns {Promise<{ key: string, record: object, stars: number, newBestStars: boolean, newBestTime: boolean } | null>}
 *   null nếu không gửi được (mất mạng…) — lượt chơi vẫn xong, chỉ không lưu sao.
 */
export async function submitGameResult(topic, game, run) {
  try {
    const response = await apiFetch('/api/vocab/result', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ topic, game, ...run, previous: gameRecord(topic, game) }),
    });
    if (!response.ok) {
      return null;
    }
    const result = await response.json();
    applyGameResult(result);
    return result;
  } catch {
    return null;
  }
}

/**
 * Phần dùng chung cho màn "xong lượt" của các trò (trộn vào component bằng `...resultState()`): gửi kết quả + sao.
 * Chỉ gồm trường + phương thức (spread không giữ getter).
 */
export function resultState() {
  return {
    outcome: null, // phản hồi /api/vocab/result
    saving: false,
    saveFailed: false,

    async saveResult(topic, game, run) {
      setTimeout(() => playSound('complete'), 350); // sau tiếng "ting" của câu cuối
      this.outcome = null;
      this.saveFailed = false;
      this.saving = true;
      this.outcome = await submitGameResult(topic, game, run);
      this.saveFailed = this.outcome === null;
      this.saving = false;
    },
    starText,
    starsLabel(stars) {
      return `${stars} trên ${MAX_STARS} sao`;
    },
  };
}

document.addEventListener('alpine:init', () => {
  // Thẻ chủ đề ở /tu-vung: tổng sao của chủ đề.
  window.Alpine.data('topicStarsBadge', ({ topic }) => ({
    stars: 0,
    max: MAX_STARS * VOCAB_GAMES.length,
    init() {
      const refresh = () => {
        this.stars = topicStars(topic, load());
      };
      refresh();
      window.addEventListener(CHANGED_EVENT, refresh);
    },
  }));

  // Thẻ trò chơi ở /tu-vung/{chủ đề}: sao tốt nhất + số lượt (+ kỷ lục với ghép cặp).
  window.Alpine.data('gameStars', ({ topic, game }) => ({
    record: null,
    init() {
      const refresh = () => {
        this.record = gameRecord(topic, game, load());
      };
      refresh();
      window.addEventListener(CHANGED_EVENT, refresh);
    },
    get text() {
      return starText(this.record?.stars ?? 0);
    },
    get label() {
      return this.record ? `Tốt nhất ${this.record.stars} trên ${MAX_STARS} sao` : 'Chưa chơi';
    },
    get bestTime() {
      return this.record?.bestTimeMs ? formatDuration(this.record.bestTimeMs) : null;
    },
    get plays() {
      return this.record?.plays ?? 0;
    },
  }));
});
