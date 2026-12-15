// Trò 2 — Ghép cặp tính giờ (T12.2): màn chơi lấy từ GET /api/vocab/{topic}/match (không kèm đáp án),
// mỗi cặp chấm qua POST /api/vocab/check (kind = meaning). Sai → cộng giây phạt.
import { apiFetch } from './api.js';
import { playSound } from './sound-effects.js';
import { speak } from './speech.js';
import { formatDuration, resultState } from './vocab-progress.js';

/** Tổng thời gian (ms) = thời gian chơi + giây phạt × số lần sai. */
export function totalMs(elapsedMs, mistakes, penaltySeconds) {
  return Math.max(0, Math.round(elapsedMs)) + mistakes * penaltySeconds * 1000;
}

const WRONG_FLASH_MS = 600;

document.addEventListener('alpine:init', () => {
  window.Alpine.data('vocabMatch', ({ topic }) => ({
    ...resultState(),
    phase: 'ready', // ready | loading | playing | done | error
    boards: [],
    boardIndex: 0,
    penaltySeconds: 3,
    words: [], // { id, ko, speak, matched }
    meanings: [], // { text, matched }
    selectedWord: null,
    selectedMeaning: null,
    wrongWord: null,
    wrongMeaning: null,
    mistakes: 0,
    elapsed: 0,
    startedAt: 0,
    timer: null,
    checking: false,
    announce: '',

    get totalPairs() {
      return this.boards.reduce((sum, b) => sum + b.words.length, 0);
    },
    get matchedPairs() {
      const before = this.boards.slice(0, this.boardIndex).reduce((sum, b) => sum + b.words.length, 0);
      return before + this.words.filter((w) => w.matched).length;
    },
    get percent() {
      return this.totalPairs ? Math.round((this.matchedPairs / this.totalPairs) * 100) : 0;
    },
    get clock() {
      return formatDuration(this.elapsed);
    },
    get total() {
      return totalMs(this.elapsed, this.mistakes, this.penaltySeconds);
    },
    get totalText() {
      return formatDuration(this.total);
    },

    async start() {
      this.outcome = null;
      this.saveFailed = false;
      this.phase = 'loading';
      try {
        const response = await apiFetch(`/api/vocab/${encodeURIComponent(topic)}/match`);
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        const data = await response.json();
        this.boards = data.boards;
        this.penaltySeconds = data.penaltySeconds;
      } catch {
        this.phase = 'error';
        return;
      }
      this.mistakes = 0;
      this.elapsed = 0;
      this.setBoard(0);
      this.phase = 'playing';
      this.startedAt = performance.now();
      clearInterval(this.timer);
      this.timer = setInterval(() => {
        this.elapsed = performance.now() - this.startedAt;
      }, 100);
    },
    setBoard(index) {
      this.boardIndex = index;
      this.words = this.boards[index].words.map((w) => ({ ...w, matched: false }));
      this.meanings = this.boards[index].meanings.map((text) => ({ text, matched: false }));
      this.selectedWord = null;
      this.selectedMeaning = null;
    },

    pickWord(word) {
      if (word.matched || this.checking) {
        return;
      }
      this.selectedWord = this.selectedWord === word.id ? null : word.id;
      if (this.selectedWord) {
        speak(word.speak).catch(() => {});
      }
      this.tryCheck();
    },
    pickMeaning(index) {
      if (this.meanings[index].matched || this.checking) {
        return;
      }
      this.selectedMeaning = this.selectedMeaning === index ? null : index;
      this.tryCheck();
    },

    async tryCheck() {
      if (this.selectedWord === null || this.selectedMeaning === null) {
        return;
      }
      const wordId = this.selectedWord;
      const meaningIndex = this.selectedMeaning;
      this.checking = true;
      try {
        const response = await apiFetch('/api/vocab/check', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ topic, wordId, kind: 'meaning', answer: this.meanings[meaningIndex].text }),
        });
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        const { correct } = await response.json();
        if (correct) {
          this.words.find((w) => w.id === wordId).matched = true;
          this.meanings[meaningIndex].matched = true;
          playSound('correct');
          this.announce = 'Đúng.';
        } else {
          playSound('wrong');
          this.mistakes++;
          this.wrongWord = wordId;
          this.wrongMeaning = meaningIndex;
          this.announce = `Sai, cộng ${this.penaltySeconds} giây.`;
          setTimeout(() => {
            this.wrongWord = null;
            this.wrongMeaning = null;
          }, WRONG_FLASH_MS);
        }
      } catch {
        window.Alpine.store('toast')?.show('Không chấm được. Kiểm tra kết nối rồi thử lại.', 'danger');
      } finally {
        this.selectedWord = null;
        this.selectedMeaning = null;
        this.checking = false;
      }
      this.advanceIfCleared();
    },
    advanceIfCleared() {
      if (this.words.length === 0 || !this.words.every((w) => w.matched)) {
        return;
      }
      if (this.boardIndex + 1 < this.boards.length) {
        this.setBoard(this.boardIndex + 1);
        this.announce = 'Sang màn tiếp theo.';
      } else {
        clearInterval(this.timer);
        this.elapsed = performance.now() - this.startedAt;
        this.phase = 'done';
        this.announce = `Hoàn thành trong ${this.totalText}.`;
        this.saveResult(topic, 'match', {
          correct: this.totalPairs,
          total: this.totalPairs,
          mistakes: this.mistakes,
          timeMs: this.total,
        });
      }
    },

    destroy() {
      clearInterval(this.timer);
    },
  }));
});
