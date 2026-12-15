// Trò 4 — Viết tiếng Hàn (T12.4): câu hỏi (chỉ nghĩa) lấy từ GET /api/vocab/{topic}/write, chấm qua POST /api/vocab/check
// (kind = write → đúng/sai + đáp án + chỗ sai), gợi ý qua GET /api/vocab/{topic}/hint/{id}. Câu sai hỏi lại 1 lần ở cuối.
import { apiFetch } from './api.js';
import { playSound } from './sound-effects.js';
import { speak } from './speech.js';
import { resultState } from './vocab-progress.js';

/** Kết quả lần trả lời đầu của mỗi câu. */
export const OUTCOME = Object.freeze({ correct: 'correct', hinted: 'hinted', wrong: 'wrong' });

/** Kết quả lần đầu: đúng không gợi ý / đúng nhờ gợi ý / sai. */
export function outcomeOf(correct, hinted) {
  if (!correct) {
    return OUTCOME.wrong;
  }
  return hinted ? OUTCOME.hinted : OUTCOME.correct;
}

document.addEventListener('alpine:init', () => {
  window.Alpine.data('vocabWrite', ({ topic }) => ({
    ...resultState(),
    phase: 'loading', // loading | playing | done | error
    queue: [],
    total: 0,
    outcomes: {}, // id → OUTCOME (lần đầu)
    hinted: {}, // id → true
    retried: new Set(),
    missed: [], // { vi, expected }
    answer: '',
    hint: null, // { first, syllables }
    result: null, // { correct, expected, romanization, note, hints }
    checking: false,
    announce: '',

    init() {
      this.load();
    },
    async load() {
      this.outcome = null;
      this.saveFailed = false;
      this.phase = 'loading';
      try {
        const response = await apiFetch(`/api/vocab/${encodeURIComponent(topic)}/write`);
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
      this.hinted = {};
      this.retried = new Set();
      this.missed = [];
      this.reset();
      this.phase = 'playing';
      this.focusInput();
    },
    reset() {
      this.answer = '';
      this.hint = null;
      this.result = null;
    },
    /** Đợi x-show hiện khung câu hỏi (sau nextTick + 1 khung hình) rồi mới focus — phần tử ẩn không nhận focus. */
    focusInput() {
      this.$nextTick(() => requestAnimationFrame(() => this.$refs.input?.focus()));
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
    count(outcome) {
      return Object.values(this.outcomes).filter((o) => o === outcome).length;
    },

    async showHint() {
      if (this.hint || this.result || !this.current) {
        return;
      }
      try {
        const response = await apiFetch(`/api/vocab/${encodeURIComponent(topic)}/hint/${encodeURIComponent(this.current.id)}`);
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        this.hint = await response.json();
        this.hinted[this.current.id] = true;
        this.focusInput();
      } catch {
        window.Alpine.store('toast')?.show('Không lấy được gợi ý. Thử lại nhé.', 'danger');
      }
    },

    /** Enter / nút chính: chưa chấm → chấm; đã chấm → câu tiếp. */
    submit() {
      if (this.result) {
        this.next();
      } else if (this.answer.trim()) {
        this.check(this.answer);
      }
    },
    skip() {
      if (!this.result) {
        this.check('');
      }
    },
    async check(answer) {
      if (this.checking || !this.current) {
        return;
      }
      const question = this.current;
      this.checking = true;
      try {
        const response = await apiFetch('/api/vocab/check', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ topic, wordId: question.id, kind: 'write', answer }),
        });
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        this.result = await response.json();
      } catch {
        window.Alpine.store('toast')?.show('Không chấm được. Kiểm tra kết nối rồi thử lại.', 'danger');
        return;
      } finally {
        this.checking = false;
      }
      if (!(question.id in this.outcomes)) {
        this.outcomes[question.id] = outcomeOf(this.result.correct, !!this.hinted[question.id]);
        if (!this.result.correct) {
          this.missed.push({ vi: question.vi, expected: this.result.expected });
        }
      }
      playSound(this.result.correct ? 'correct' : 'wrong');
      this.announce = this.result.correct ? 'Đúng!' : `Chưa đúng. Đáp án: ${this.result.expected}`;
      speak(this.result.expected).catch(() => {});
      this.$nextTick(() => this.$refs.next?.focus());
    },
    next() {
      const question = this.queue.shift();
      if (!this.result.correct && !this.retried.has(question.id)) {
        this.retried.add(question.id);
        this.queue.push(question);
      }
      this.reset();
      if (this.queue.length === 0) {
        this.phase = 'done';
        this.announce = `Xong lượt: đúng ngay ${this.count(OUTCOME.correct)}/${this.total} câu.`;
        this.saveResult(topic, 'write', {
          correct: this.count(OUTCOME.correct),
          total: this.total,
          hinted: this.count(OUTCOME.hinted),
        });
      } else {
        this.focusInput();
      }
    },
  }));
});
