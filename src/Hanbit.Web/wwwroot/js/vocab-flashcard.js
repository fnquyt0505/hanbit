// Trò 1 — Flashcard (T12.1): lật thẻ tiếng Hàn ↔ nghĩa, "Đã nhớ" bỏ thẻ khỏi lượt, "Chưa nhớ" đưa thẻ về cuối.
// Không chấm điểm (chỉ tự đánh giá) → logic hàng đợi ở trình duyệt. Dữ liệu: <script type="application/json" id="flashcard-data">.
import { speak } from './speech.js';
import { playSound } from './sound-effects.js';
import { resultState } from './vocab-progress.js';

/** Trộn Fisher–Yates (trả mảng mới). */
export function shuffle(items, random = Math.random) {
  const result = [...items];
  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(random() * (i + 1));
    [result[i], result[j]] = [result[j], result[i]];
  }
  return result;
}

/**
 * Hàng đợi thẻ: thẻ đầu là thẻ đang xem. Nhớ → bỏ ra; chưa nhớ → về cuối và ghi nhận "đã quên ít nhất 1 lần".
 * @param {number[]} queue
 * @param {Set<number>} missed
 * @returns {{ queue: number[], firstTry: boolean }} firstTry: nhớ ngay lần đầu gặp.
 */
export function answerCard(queue, missed, remembered) {
  const [current, ...rest] = queue;
  if (remembered) {
    return { queue: rest, firstTry: !missed.has(current) };
  }
  missed.add(current);
  return { queue: [...rest, current], firstTry: false };
}

document.addEventListener('alpine:init', () => {
  window.Alpine.data('vocabFlashcard', ({ topic }) => {
    const cards = JSON.parse(document.getElementById('flashcard-data').textContent);

    return {
      ...resultState(),
      cards,
      queue: [],
      missed: new Set(),
      sessionSize: 0,
      firstTryCount: 0,
      flipped: false,
      reverse: false,
      shuffled: false,
      done: false,

      init() {
        this.start(cards.map((_, i) => i));
      },
      start(indexes) {
        this.queue = this.shuffled ? shuffle(indexes) : [...indexes];
        this.sessionSize = indexes.length;
        this.missed = new Set();
        this.firstTryCount = 0;
        this.flipped = false;
        this.done = false;
        this.outcome = null;
        this.saveFailed = false;
      },
      restart() {
        this.start(cards.map((_, i) => i));
      },
      retryMissed() {
        this.start([...this.missedIndexes]);
      },
      toggleShuffle() {
        this.shuffled = !this.shuffled;
        this.restart();
      },
      toggleReverse() {
        this.reverse = !this.reverse;
        this.flipped = false;
      },

      get card() {
        return this.cards[this.queue[0]] ?? null;
      },
      get learned() {
        return this.sessionSize - this.queue.length;
      },
      get percent() {
        return this.sessionSize ? Math.round((this.learned / this.sessionSize) * 100) : 100;
      },
      get missedIndexes() {
        return [...this.missed].sort((a, b) => a - b);
      },
      get missedCards() {
        return this.missedIndexes.map((i) => this.cards[i]);
      },

      flip() {
        if (!this.done) {
          this.flipped = !this.flipped;
        }
      },
      answer(remembered) {
        if (!this.flipped || this.done) {
          return;
        }
        if (remembered) {
          playSound('correct');
        }
        const result = answerCard(this.queue, this.missed, remembered);
        this.queue = result.queue;
        if (result.firstTry) {
          this.firstTryCount++;
        }
        this.flipped = false;
        if (this.queue.length === 0) {
          this.done = true;
          if (this.sessionSize === this.cards.length) {
            // chỉ lượt đủ mọi thẻ mới tính sao (lượt "ôn lại thẻ chưa nhớ" thì không)
            this.saveResult(topic, 'flashcard', { correct: this.firstTryCount, total: this.sessionSize });
          }
        }
      },
      say() {
        if (this.card) {
          speak(this.card.speak).catch(() => window.Alpine.store('toast')?.show('Thiết bị chưa đọc được tiếng Hàn.', 'danger'));
        }
      },

      /**
       * Phím tắt: Space/Enter lật · → đã nhớ · ← chưa nhớ.
       * Space/Enter trên nút/liên kết để trình duyệt tự bấm (tránh bấm 2 lần); bỏ qua mọi phím khi đang gõ.
       */
      onKey(event) {
        if (this.done || event.target.closest('input, textarea, select')) {
          return;
        }
        if (event.key === ' ' || event.key === 'Enter') {
          if (!event.target.closest('button, a')) {
            event.preventDefault();
            this.flip();
          }
        } else if (event.key === 'ArrowRight') {
          this.answer(true);
        } else if (event.key === 'ArrowLeft') {
          this.answer(false);
        }
      },
    };
  });
});
