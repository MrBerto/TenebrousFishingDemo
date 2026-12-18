/**
 * A display preference kept in localStorage between visits, such as the theme or a module's view: one of a fixed list
 * of choices. Reading or saving can throw (storage blocked or full); a failure falls back to the default (or keeps the
 * choice for this visit only), warns in the console, and the next call tries again. Why, and when each failure
 * happens: docs/design-decisions.md, "Display preferences fall back when storage fails".
 */

/** Whether a stored value is one of the choices. */
export function isChoice<T extends string>(value: string | null, choices: readonly T[]): value is T {
  return choices.some(choice => choice === value)
}

/** The saved choice, or the fallback when there is none, it is no longer a choice, or storage can't be read. */
export function savedChoice<T extends string>(key: string, choices: readonly T[], fallback: T, description: string): T {
  try {
    const saved = localStorage.getItem(key)
    if (saved === null) return fallback
    if (isChoice(saved, choices)) return saved
    console.warn(`Ignoring the saved ${description} "${saved}", which no longer exists.`)
  } catch (error) {
    console.warn(`Could not read the saved ${description}.`, error)
  }
  return fallback
}

/** Remembers the choice for the next visit; if storage refuses, it resets then. */
export function saveChoice(key: string, value: string, description: string) {
  try {
    localStorage.setItem(key, value)
  } catch (error) {
    console.warn(`Could not save the ${description}; it will reset on the next visit.`, error)
  }
}
