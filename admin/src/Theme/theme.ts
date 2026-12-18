import { isChoice, saveChoice, savedChoice } from '../savedChoice.ts'

/** The site's themes, each one a block of variables in ../index.css. A new theme is added in both. */
export const themes = [
  { id: 'teal', name: 'Teal' },
  { id: 'medieval', name: 'Medieval' },
] as const

export type ThemeId = (typeof themes)[number]['id']

const themeKey = 'admin-theme'
const defaultTheme: ThemeId = 'medieval'
const themeIds = themes.map(theme => theme.id)

export function isTheme(value: string | null): value is ThemeId {
  return isChoice(value, themeIds)
}

export function savedTheme(): ThemeId {
  return savedChoice(themeKey, themeIds, defaultTheme, 'theme')
}

/** Switches the page to the theme and remembers it for the next visit. */
export function applyTheme(theme: ThemeId) {
  document.documentElement.dataset.theme = theme
  saveChoice(themeKey, theme, 'theme')
}
