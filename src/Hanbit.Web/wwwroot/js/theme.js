// Chế độ giao diện: "system" (theo hệ điều hành), "light", "dark" → thuộc tính data-theme trên <html>.
// Lựa chọn lưu qua progress-store.js (khóa hanbit.settings.v1); script trong <head> của _Layout áp lại trước khi vẽ.
import { saveSettings } from './progress-store.js';

export const THEME_MODES = ['system', 'light', 'dark'];

export function currentTheme() {
  const theme = document.documentElement.dataset.theme;
  return theme === 'light' || theme === 'dark' ? theme : 'system';
}

export function applyTheme(mode) {
  const root = document.documentElement;
  if (mode === 'light' || mode === 'dark') {
    root.dataset.theme = mode;
  } else {
    delete root.dataset.theme;
  }
  window.dispatchEvent(new CustomEvent('theme-changed', { detail: { mode } }));
}

export const THEME_LABELS = { system: 'Theo hệ thống', light: 'Sáng', dark: 'Tối' };

/** Chế độ kế tiếp khi bấm nút đổi nhanh (header mobile): hệ thống → sáng → tối → hệ thống. */
export function nextTheme(mode) {
  return THEME_MODES[(THEME_MODES.indexOf(mode) + 1) % THEME_MODES.length];
}

document.addEventListener('alpine:init', () => {
  window.Alpine.data('themeSwitcher', () => ({
    mode: currentTheme(),
    init() {
      // Nhiều bộ chọn trên cùng trang (sidebar, header, hồ sơ) → đồng bộ khi một cái đổi
      window.addEventListener('theme-changed', (event) => { this.mode = event.detail.mode; });
    },
    get label() {
      return THEME_LABELS[this.mode];
    },
    select(mode) {
      this.mode = mode;
      applyTheme(mode);
      saveSettings({ theme: mode });
    },
    cycle() {
      this.select(nextTheme(this.mode));
    },
  }));
});
