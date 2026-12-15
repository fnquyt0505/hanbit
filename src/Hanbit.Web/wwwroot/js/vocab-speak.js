// Trò 5 — Phát âm (T12.6): từ lấy từ GET /api/vocab/{topic}/speak. Người chơi đọc to → trình duyệt nhận dạng giọng nói
// (Web Speech API, ko-KR) → gửi các câu nghe được tới POST /api/vocab/pronounce → server chấm % + nhận xét.
// Dưới 70% phải phát âm lại (sau 3 lần chưa đạt được phép bỏ qua). Âm thanh không gửi tới server Hanbit.
import { apiFetch } from './api.js';
import { playSound } from './sound-effects.js';
import { speak } from './speech.js';
import { resultState } from './vocab-progress.js';

export const PASS_PERCENT = 70;
export const SKIP_AFTER_ATTEMPTS = 3;
export const LISTEN_TIMEOUT_MS = 10000;

/** Kết quả mỗi từ: đạt ngay lần đầu / đạt sau khi nói lại / bỏ qua. */
export const OUTCOME = Object.freeze({ first: 'first', retry: 'retry', skipped: 'skipped' });

/** Lớp nhận dạng giọng nói của trình duyệt (null = không hỗ trợ, VD Firefox). */
export function recognitionClass() {
  return window.SpeechRecognition ?? window.webkitSpeechRecognition ?? null;
}

/** Lỗi nhận dạng → câu tiếng Việt (null = coi như không nghe thấy gì, vẫn chấm 0%). */
export function listenErrorMessage(code) {
  switch (code) {
    case 'not-allowed':
    case 'service-not-allowed':
      return 'Chưa có quyền dùng micro. Bấm biểu tượng ổ khóa cạnh địa chỉ trang → cho phép Micro, rồi thử lại.';
    case 'audio-capture':
      return 'Không tìm thấy micro trên thiết bị.';
    case 'network':
      return 'Nhận giọng nói cần kết nối mạng. Kiểm tra kết nối rồi thử lại.';
    case 'language-not-supported':
      return 'Trình duyệt chưa hỗ trợ nhận giọng nói tiếng Hàn.';
    default:
      return null; // no-speech, aborted…
  }
}

/**
 * Nghe một lần. Trả về các khả năng (tốt nhất trước), [] nếu không nghe thấy gì.
 * Lỗi cần báo người dùng → ném Error có `code`.
 * @returns {{ promise: Promise<string[]>, stop: () => void }}
 */
export function listenOnce(Recognition, { lang = 'ko-KR', maxAlternatives = 5, timeoutMs = LISTEN_TIMEOUT_MS } = {}) {
  const recognition = new Recognition();
  recognition.lang = lang;
  recognition.interimResults = false;
  recognition.continuous = false;
  recognition.maxAlternatives = maxAlternatives;

  let timer = null;
  const promise = new Promise((resolve, reject) => {
    let transcripts = [];
    recognition.onresult = (event) => {
      const result = event.results[0];
      transcripts = Array.from({ length: result?.length ?? 0 }, (_, i) => result[i].transcript).filter((t) => t && t.trim());
    };
    recognition.onerror = (event) => {
      if (listenErrorMessage(event.error)) {
        const error = new Error(event.error);
        error.code = event.error;
        reject(error);
      }
    };
    recognition.onend = () => {
      clearTimeout(timer);
      resolve(transcripts);
    };
  });
  recognition.start();
  timer = setTimeout(() => recognition.stop(), timeoutMs);
  return { promise, stop: () => recognition.stop() };
}

document.addEventListener('alpine:init', () => {
  window.Alpine.data('vocabSpeak', ({ topic }) => ({
    ...resultState(),
    phase: 'loading', // loading | playing | done | error | unsupported
    queue: [],
    total: 0,
    outcomes: {}, // id → OUTCOME
    best: {}, // id → % cao nhất
    attempts: 0, // số lần thử của từ hiện tại
    listening: false,
    checking: false,
    stopListening: null,
    assessment: null, // { percent, passed, heard, verdict, hints }
    micError: '',
    announce: '',

    init() {
      if (!recognitionClass()) {
        this.phase = 'unsupported';
        return;
      }
      this.load();
    },
    async load() {
      this.outcome = null;
      this.saveFailed = false;
      this.phase = 'loading';
      try {
        const response = await apiFetch(`/api/vocab/${encodeURIComponent(topic)}/speak`);
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        const data = await response.json();
        this.queue = data.questions;
        this.total = data.questions.length;
      } catch {
        this.phase = 'error';
        return;
      }
      this.outcomes = {};
      this.best = {};
      this.words = {};
      this.resetWord();
      this.phase = 'playing';
    },
    resetWord() {
      this.attempts = 0;
      this.assessment = null;
      this.micError = '';
    },

    get current() {
      return this.queue[0] ?? null;
    },
    get answered() {
      return Object.keys(this.outcomes).length;
    },
    get percent() {
      return this.total ? Math.round((this.answered / this.total) * 100) : 0;
    },
    get passed() {
      return !!this.assessment?.passed;
    },
    get canSkip() {
      return !this.passed && this.attempts >= SKIP_AFTER_ATTEMPTS;
    },
    count(outcome) {
      return Object.values(this.outcomes).filter((o) => o === outcome).length;
    },
    get practice() {
      return Object.entries(this.outcomes)
        .filter(([, o]) => o !== OUTCOME.first)
        .map(([id, o]) => ({ ...this.words[id], outcome: o, best: this.best[id] ?? 0 }));
    },
    words: {}, // id → câu hỏi (cho danh sách cần luyện thêm)

    sayModel() {
      if (this.current) {
        speak(this.current.ko).catch(() => window.Alpine.store('toast')?.show('Thiết bị chưa đọc được tiếng Hàn.', 'danger'));
      }
    },

    async record() {
      if (this.listening) {
        this.stopListening?.();
        return;
      }
      if (!this.current || this.checking || this.passed) {
        return;
      }
      this.micError = '';
      this.listening = true;
      this.announce = 'Đang nghe… hãy đọc to từ trên màn hình.';
      let transcripts = [];
      try {
        const session = listenOnce(recognitionClass());
        this.stopListening = session.stop;
        transcripts = await session.promise;
      } catch (error) {
        this.micError = listenErrorMessage(error.code) ?? 'Không nghe được. Thử lại nhé.';
        this.announce = this.micError;
        return;
      } finally {
        this.listening = false;
        this.stopListening = null;
      }
      await this.assess(transcripts);
    },

    async assess(transcripts) {
      const word = this.current;
      this.checking = true;
      try {
        const response = await apiFetch('/api/vocab/pronounce', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ topic, wordId: word.id, transcripts: transcripts.slice(0, 5) }),
        });
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        this.assessment = await response.json();
      } catch {
        window.Alpine.store('toast')?.show('Không chấm được. Kiểm tra kết nối rồi thử lại.', 'danger');
        return;
      } finally {
        this.checking = false;
      }

      this.attempts++;
      this.words[word.id] = word;
      this.best[word.id] = Math.max(this.best[word.id] ?? 0, this.assessment.percent);
      playSound(this.assessment.passed ? 'correct' : 'wrong');
      if (this.assessment.passed) {
        this.outcomes[word.id] = this.attempts === 1 ? OUTCOME.first : OUTCOME.retry;
        this.announce = `Đạt ${this.assessment.percent}%. ${this.assessment.verdict}`;
        this.$nextTick(() => this.$refs.next?.focus());
      } else {
        this.announce = `${this.assessment.percent}%. ${this.assessment.verdict} Hãy phát âm lại.`;
      }
    },

    skip() {
      if (!this.canSkip) {
        return;
      }
      this.outcomes[this.current.id] = OUTCOME.skipped;
      this.next();
    },
    next() {
      this.queue.shift();
      this.resetWord();
      if (this.queue.length === 0) {
        this.phase = 'done';
        this.announce = `Xong lượt: đạt ngay ${this.count(OUTCOME.first)}/${this.total} từ.`;
        this.saveResult(topic, 'speak', {
          correct: this.count(OUTCOME.first),
          total: this.total,
          hinted: this.count(OUTCOME.retry),
        });
      }
    },

    destroy() {
      this.stopListening?.();
    },
  }));
});
