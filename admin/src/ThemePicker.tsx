import { useState } from 'react'
import { applyTheme, isTheme, savedTheme, type ThemeId, themes } from './theme.ts'

export function ThemePicker() {
  const [theme, setTheme] = useState<ThemeId>(savedTheme)

  function choose(chosen: string) {
    if (!isTheme(chosen)) {
      console.error(`The theme picker offered "${chosen}", which is not in theme.ts.`)
      return
    }
    applyTheme(chosen)
    setTheme(chosen)
  }

  return (
    <label className="theme-picker">
      Theme
      <select value={theme} onChange={e => choose(e.target.value)}>
        {themes.map(t => <option key={t.id} value={t.id}>{t.name}</option>)}
      </select>
    </label>
  )
}
