// Trò 3 — Nghe và xếp chữ (T12.3): câu hỏi lấy từ GET /api/vocab/{topic}/build, chấm qua POST /api/vocab/check
// (kind = build). Câu sai được hỏi lại 1 lần ở cuối lượt; điểm tính theo lần trả lời đầu tiên.
import { apiFetch } from './api.js';
import { playSound } from './sound-effects.js';
import { speak } from './speech.js';
import { resultState } from './vocab-progress.js';

/**
 * Chia các ô theo cụm (VD [2, 2] cho "비가 오다") kèm khối đã chọn ở từng ô.
 * @param {number[]} groups
 * @param {string[]} pickedTexts
 * @returns {{ slot: number, text: string | null }[][]}
 */
export function slotRows(groups, pickedTexts) {
  let slot = 0;
  return groups.map((size) => Array.from({ length: size }, () => {
    const cell = { slot, text: pickedTexts[slot] ?? null };
    slot++;
    return cell;
  }));
}

document.addEventListener('alpine:init', () => {
  window.Alpine.data('vocabBuild', ({ topic }) => ({
    ...resultState(),
    phase: 'loading', // loading | playing | done | error
    queue: [],
    total: 0,
    firstTry: {}, // id → đúng ngay lần đầu?
    retried: new Set(),
    missed: [], // { vi, expected } — sai lần đầu
    picked: [], // chỉ số khối đã chọn, theo thứ tự ô
    result: null, // { correct, expected, romanization, note }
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
        const response = await apiFetch(`/api/vocab/${encodeURIComponent(topic)}/build`);
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        const data = await response.json();
        this.queue = data.puzzles;
        this.total = data.puzzles.length;
      } catch {
        this.phase = 'error';
        return;
      }
      this.firstTry = {};
      this.retried = new Set();
      this.missed = [];
      this.reset();
      this.phase = 'playing';
    },
    reset() {
      this.picked = [];
      this.result = null;
    },

    get current() {
      return this.queue[0] ?? null;
    },
    get slotCount() {
      return this.current ? this.current.slotGroups.reduce((a, b) => a + b, 0) : 0;
    },
    get rows() {
      return this.current ? slotRows(this.current.slotGroups, this.picked.map((i) => this.current.blocks[i])) : [];
    },
    get answered() {
      return Object.keys(this.firstTry).length;
    },
    get percent() {
      return this.total ? Math.round((this.answered / this.total) * 100) : 0;
    },
    get correctFirst() {
      return Object.values(this.firstTry).filter(Boolean).length;
    },
    get full() {
      return this.picked.length === this.slotCount;
    },

    say() {
      if (this.current) {
        speak(this.current.speak).catch(() => window.Alpine.store('toast')?.show('Thiết bị chưa đọc được tiếng Hàn.', 'danger'));
      }
    },
    pick(index) {
      if (this.result || this.picked.includes(index) || this.full) {
        return;
      }
      this.picked.push(index);
    },
    unpick(slot) {
      if (!this.result && slot < this.picked.length) {
        this.picked.splice(slot, 1);
      }
    },
    clear() {
      if (!this.result) {
        this.picked = [];
      }
    },

    async check() {
      if (!this.full || this.result || this.checking) {
        return;
      }
      const puzzle = this.current;
      this.checking = true;
      try {
        const response = await apiFetch('/api/vocab/check', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ topic, wordId: puzzle.id, kind: 'build', answer: this.picked.map((i) => puzzle.blocks[i]).join('') }),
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
      if (!(puzzle.id in this.firstTry)) {
        this.firstTry[puzzle.id] = this.result.correct;
        if (!this.result.correct) {
          this.missed.push({ vi: puzzle.vi, expected: this.result.expected });
        }
      }
      playSound(this.result.correct ? 'correct' : 'wrong');
      this.announce = this.result.correct ? 'Đúng!' : `Chưa đúng. Đáp án: ${this.result.expected}`;
    },
    next() {
      const puzzle = this.queue.shift();
      if (!this.result.correct && !this.retried.has(puzzle.id)) {
        this.retried.add(puzzle.id);
        this.queue.push(puzzle);
      }
      this.reset();
      if (this.queue.length === 0) {
        this.phase = 'done';
        this.announce = `Xong lượt: đúng ngay ${this.correctFirst}/${this.total} câu.`;
        this.saveResult(topic, 'build', { correct: this.correctFirst, total: this.total });
      } else {
        this.say();
      }
    },
  }));
});
