import { useCallback, useEffect, useState } from 'react'
import { loadFish, savedSession, type Session, SignedOut, signOut } from './api.ts'
import { FishEditor } from './FishEditor.tsx'
import type { FishList, LakeFish } from './fish.ts'
import { SignInForm } from './SignInForm.tsx'
import { ThemePicker } from './ThemePicker.tsx'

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

  function replace(saved: LakeFish) {
    setError(null)
    setList(previous => previous && {
      version: saved.updatedAt,
      fish: previous.fish.map(f => (f.id === saved.id ? saved : f)),
    })
  }

  const readOnly = session?.role !== 'editor'

  return (
    <>
      <header className="top">
        <div className="top-inner">
          <div>
            <h1>Lake fish</h1>
            <p>Change a fish's tint or size, then tap Refresh in the game.</p>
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
          <div className="grid">
            {list.fish.map(fish => (
              <FishEditor
                key={`${fish.id}-${fish.updatedAt}`}
                token={session.token}
                fish={fish}
                readOnly={readOnly}
                onSaved={replace}
                onFailed={showFailure}
              />
            ))}
          </div>
        )}
      </main>
    </>
  )
}
