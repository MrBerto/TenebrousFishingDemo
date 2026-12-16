/** The site's themes, each one a block of variables in ../index.css. A new theme is added in both. */
export const themes = [
  { id: 'teal', name: 'Teal' },
  { id: 'medieval', name: 'Medieval' },
] as const

export type ThemeId = (typeof themes)[number]['id']

const themeKey = 'admin-theme'
const defaultTheme: ThemeId = 'medieval'

export function isTheme(value: string | null): value is ThemeId {
  return themes.some(theme => theme.id === value)
}

export function savedTheme(): ThemeId {
  try {
    const saved = localStorage.getItem(themeKey)
    if (saved === null) return defaultTheme
    if (isTheme(saved)) return saved
    console.warn(`Ignoring the saved theme "${saved}", which no longer exists.`)
  } catch (error) {
    console.warn('Could not read the saved theme.', error)
  }
  return defaultTheme
}

/** Switches the page to the theme and remembers it for the next visit. */
export function applyTheme(theme: ThemeId) {
  document.documentElement.dataset.theme = theme
  try {
    localStorage.setItem(themeKey, theme)
  } catch (error) {
    console.warn('Could not save the theme; it will reset on the next visit.', error)
  }
}
