import { useCallback, useEffect, useState } from 'react'
import { SignedOut } from './http.ts'
import { savedSession, type Session, signOut } from './Login/session.ts'
import { SignInForm } from './Login/SignInForm.tsx'
import { type AdminModule, moduleFromAddress, modules } from './modules.ts'
import { ThemePicker } from './Theme/ThemePicker.tsx'

/** The module named in the address (#fishing), following the tabs and the browser's back button. */
function useActiveModule(): AdminModule {
  const [active, setActive] = useState(moduleFromAddress)
  useEffect(() => {
    const follow = () => setActive(moduleFromAddress())
    window.addEventListener('hashchange', follow)
    return () => window.removeEventListener('hashchange', follow)
  }, [])
  return active
}

/** The banner's failure message, which belongs to the module it happened in. */
function useFailureClearedOnModuleChange(moduleId: string) {
  const [failure, setFailure] = useState<string | null>(null)
  const [failedIn, setFailedIn] = useState(moduleId)
  if (failedIn !== moduleId) {
    setFailedIn(moduleId)
    setFailure(null)
  }
  return [failure, setFailure] as const
}

/** The frame every module shares: the header with its tabs, the sign-in, and the banner for failures. */
export default function App() {
  const [session, setSession] = useState<Session | null>(savedSession)
  const active = useActiveModule()
  const [error, setError] = useFailureClearedOnModuleChange(active.id)

  const leave = useCallback(() => {
    signOut()
    setSession(null)
  }, [])

  const showFailure = useCallback(
    (failure: unknown) => {
      console.error(failure)
      if (failure instanceof SignedOut) leave()
      setError(failure instanceof Error ? failure.message : String(failure))
    },
    [leave, setError],
  )

  const clearFailure = useCallback(() => setError(null), [setError])

  return (
    <>
      <header className="top">
        <div className="top-inner">
          <div>
            {session ? (
              <>
                <p className="brand">Tenebrous Lands Management</p>
                <h1>{active.name}</h1>
                <p>{active.summary}</p>
              </>
            ) : (
              <>
                <h1>Tenebrous Lands Management</h1>
                <p>Change the game while it runs.</p>
              </>
            )}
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
        {session && (
          <nav className="module-tabs" aria-label="Modules">
            {modules.map(m => (
              <a key={m.id} href={`#${m.id}`} aria-current={m.id === active.id ? 'page' : undefined}>{m.name}</a>
            ))}
          </nav>
        )}
      </header>

      <main>
        {error && <p className="error banner" role="alert">{error}</p>}

        {!session && <SignInForm onSignedIn={s => { setError(null); setSession(s) }} />}
        {session && (
          <active.Page key={active.id} session={session} onFailed={showFailure} onSucceeded={clearFailure} />
        )}
      </main>
    </>
  )
}
