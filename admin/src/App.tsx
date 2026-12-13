import { useCallback, useEffect, useState } from 'react'
import { loadFish, savedSession, type Session, signOut } from './api.ts'
import { SignedOut } from './http.ts'
import { FishEditor } from './FishEditor.tsx'
import { baseFishCatalog, categoriesFor, FishCategory, type FishList, type Fish } from './fish.ts'
import { NewFishForm } from './NewFishForm.tsx'
import { SignInForm } from './SignInForm.tsx'
import { ThemePicker } from './ThemePicker.tsx'

/** The category the site shows, as the lake scene does. Sea fish are in the data, for a sea scene later. */
const shownCategory = FishCategory.lakesAndRivers
const shownBases = baseFishCatalog.filter(b => categoriesFor(b.water).includes(shownCategory))

/** Each base fish's default fish, then its custom fish by name. A fish on a base the site does not know comes last. */
function inShownOrder(fish: Fish[]): Fish[] {
  const baseOrder = (f: Fish) => {
    const index = baseFishCatalog.findIndex(b => b.id === f.baseId)
    return index === -1 ? baseFishCatalog.length : index
  }
  return fish
    .filter(f => f.categories.includes(shownCategory))
    .toSorted((a, b) =>
      baseOrder(a) - baseOrder(b) || Number(a.isCustom) - Number(b.isCustom) || a.name.localeCompare(b.name))
}

export default function App() {
  const [session, setSession] = useState<Session | null>(savedSession)
  const [list, setList] = useState<FishList | null>(null)
  const [error, setError] = useState<string | null>(null)

  const leave = useCallback(() => {
    signOut()
    setSession(null)
    setList(null)
  }, [])

  const showFailure = useCallback(
    (failure: unknown) => {
      console.error(failure)
      if (failure instanceof SignedOut) leave()
      setError(failure instanceof Error ? failure.message : String(failure))
    },
    [leave],
  )

  const token = session?.token
  useEffect(() => {
    if (!token) return
    let current = true
    loadFish(token)
      .then(loaded => current && setList(loaded))
      .catch(failure => current && showFailure(failure))
    return () => {
      current = false
    }
  }, [token, showFailure])

  function replace(saved: Fish) {
    setError(null)
    setList(previous => previous && {
      version: saved.updatedAt,
      fish: previous.fish.map(f => (f.id === saved.id ? saved : f)),
    })
  }

  function add(added: Fish) {
    setError(null)
    setList(previous => previous && { version: added.updatedAt, fish: [...previous.fish, added] })
  }

  /** The API does not answer a delete with the new version; the site never shows it, so the old one stays. */
  function remove(id: string) {
    setError(null)
    setList(previous => previous && { ...previous, fish: previous.fish.filter(f => f.id !== id) })
  }

  const readOnly = session?.role !== 'editor'

  return (
    <>
      <header className="top">
        <div className="top-inner">
          <div>
            <h1>Lake fish</h1>
            <p>Change a fish or add a custom one, then tap Refresh in the game.</p>
          </div>
          <div className="top-actions">
            <ThemePicker />
            {session && (
              <span className="who">
                {session.role === 'guest' && <span className="badge">Guest · read only</span>}
                <button type="button" className="link" onClick={leave}>{session.role === 'guest' ? 'Sign in' : 'Sign out'}</button>
              </span>
            )}
          </div>
        </div>
      </header>

      <main>
        {error && <p className="error banner" role="alert">{error}</p>}

        {!session && <SignInForm onSignedIn={s => { setError(null); setSession(s) }} />}
        {session && !list && !error && <p>Loading fish…</p>}
        {session && list && (
          <>
            <h2 className="category-heading">Lakes and rivers</h2>
            <div className="grid">
              {inShownOrder(list.fish).map(fish => (
                <FishEditor
                  key={`${fish.id}-${fish.updatedAt}`}
                  token={session.token}
                  fish={fish}
                  readOnly={readOnly}
                  onSaved={replace}
                  onDeleted={remove}
                  onFailed={showFailure}
                />
              ))}
              {!readOnly && (
                <NewFishForm
                  token={session.token}
                  bases={shownBases}
                  customCount={list.fish.filter(f => f.isCustom).length}
                  onAdded={add}
                  onFailed={showFailure}
                />
              )}
            </div>
          </>
        )}
      </main>
    </>
  )
}
