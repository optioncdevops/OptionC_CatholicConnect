import { create } from 'zustand'

export type ThemeMode = 'light' | 'dark'
const KEY = 'cc-theme'

const initial = (): ThemeMode => (document.documentElement.classList.contains('dark') ? 'dark' : 'light')

const apply = (mode: ThemeMode) => {
  document.documentElement.classList.toggle('dark', mode === 'dark')
  try {
    localStorage.setItem(KEY, mode)
  } catch {
    /* storage may be blocked */
  }
}

interface ThemeState {
  mode: ThemeMode
  toggle: () => void
}

export const useTheme = create<ThemeState>((set, get) => ({
  mode: initial(),
  toggle: () => {
    const mode: ThemeMode = get().mode === 'dark' ? 'light' : 'dark'
    apply(mode)
    set({ mode })
  },
}))
