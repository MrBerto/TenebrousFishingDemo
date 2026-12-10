import { useCallback, useEffect, useState } from 'react'
import { loadFish, savedToken, SignedOut, signOut } from './api.ts'
import { FishEditor } from './FishEditor.tsx'
import type { FishList, LakeFish } from './fish.ts'
import { SignInForm } from './SignInForm.tsx'

export default function App() {
  const [token, setToken] = useState<string | null>(savedToken)
  const [list, setList] = useState<FishList | null>(null)
  const [error, setError] = useState<string | null>(null)

  const leave = useCallback(() => {
    signOut()
    setToken(null)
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

  return (
    <main>
      <header className="top">
        <div>
          <h1>Lake fish</h1>
          <p>Change a fish's tint or size, then tap Refresh in the game.</p>
        </div>
        {token && <button className="link" onClick={leave}>Sign out</button>}
      </header>

      {error && <p className="error banner" role="alert">{error}</p>}

      {!token && <SignInForm onSignedIn={t => { setError(null); setToken(t) }} />}
      {token && !list && !error && <p>Loading fish…</p>}
      {token && list && (
        <section className="grid">
          {list.fish.map(fish => (
            <FishEditor key={`${fish.id}-${fish.updatedAt}`} token={token} fish={fish} onSaved={replace} onFailed={showFailure} />
          ))}
        </section>
      )}
    </main>
  )
}
