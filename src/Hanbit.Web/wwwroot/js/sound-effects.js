// Âm thanh trò chơi ôn từ (T12.8): tổng hợp bằng Web Audio (không cần file âm thanh, không tải thêm gì).
// correct = "ting" · wrong = âm trầm ngắn · complete = chuỗi nốt khi xong lượt. Bật/tắt lưu trong cài đặt
// (progress-store.js → hanbit.settings.v1, khóa "sound"); mặc định bật.
import { loadSettings, saveSettings } from './progress-store.js';

/** Sự kiện phát mỗi khi thật sự phát âm thanh (test E2E lắng nghe; detail = tên âm). */
export const SFX_EVENT = 'hanbit:sfx';

const VOLUME = 0.18;

/** Các nốt của từng âm: [tần số Hz, bắt đầu (giây), độ dài (giây), kiểu sóng]. */
export const SOUNDS = Object.freeze({
  correct: [
    [1318.5, 0, 0.35, 'sine'], // E6
    [1975.5, 0.07, 0.45, 'sine'], // B6 — "ting"
  ],
  wrong: [
    [220, 0, 0.18, 'triangle'],
    [174.6, 0.1, 0.25, 'triangle'],
  ],
  complete: [
    [523.3, 0, 0.18, 'sine'], // C5
    [659.3, 0.12, 0.18, 'sine'], // E5
    [784, 0.24, 0.18, 'sine'], // G5
    [1046.5, 0.36, 0.5, 'sine'], // C6
  ],
});

let context = null;

function audioContext() {
  const AudioContextClass = window.AudioContext ?? window.webkitAudioContext;
  if (!AudioContextClass) {
    return null;
  }
  context ??= new AudioContextClass();
  if (context.state === 'suspended') {
    context.resume().catch(() => {});
  }
  return context;
}

/** Âm thanh đang bật? (mặc định bật) */
export function soundEnabled() {
  return loadSettings().sound !== false;
}

export function setSoundEnabled(enabled) {
  saveSettings({ sound: !!enabled });
}

/**
 * Phát một âm (bỏ qua nếu đang tắt hoặc trình duyệt không hỗ trợ). Không bao giờ ném lỗi.
 * @param {'correct'|'wrong'|'complete'} name
 */
export function playSound(name) {
  const notes = SOUNDS[name];
  if (!notes || !soundEnabled()) {
    return;
  }
  try {
    const ctx = audioContext();
    if (!ctx) {
      return;
    }
    const start = ctx.currentTime + 0.01;
    for (const [frequency, offset, duration, type] of notes) {
      const oscillator = ctx.createOscillator();
      const gain = ctx.createGain();
      oscillator.type = type;
      oscillator.frequency.value = frequency;
      // bật nhanh rồi tắt dần (tiếng chuông, không "lụp bụp")
      gain.gain.setValueAtTime(0.0001, start + offset);
      gain.gain.exponentialRampToValueAtTime(VOLUME, start + offset + 0.01);
      gain.gain.exponentialRampToValueAtTime(0.0001, start + offset + duration);
      oscillator.connect(gain).connect(ctx.destination);
      oscillator.start(start + offset);
      oscillator.stop(start + offset + duration + 0.02);
    }
    window.dispatchEvent(new CustomEvent(SFX_EVENT, { detail: name }));
  } catch {
    // không phát được âm thanh → bỏ qua, trò chơi vẫn chạy
  }
}

document.addEventListener('alpine:init', () => {
  // Nút loa trên đầu mỗi trò chơi
  window.Alpine.store('sound', {
    enabled: soundEnabled(),
    toggle() {
      this.enabled = !this.enabled;
      setSoundEnabled(this.enabled);
      if (this.enabled) {
        playSound('correct'); // nghe thử
      }
    },
  });
});
