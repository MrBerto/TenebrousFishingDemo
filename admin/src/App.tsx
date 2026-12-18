import { useCallback, useEffect, useRef, useState } from 'react'
import { useConfirm } from './CustomControls/useConfirm.tsx'
import { SignedOut } from './http.ts'
import { savedSession, type Session, signOut } from './Login/session.ts'
import { SignInForm } from './Login/SignInForm.tsx'
import { type AdminModule, moduleFromAddress, modules } from './modules.ts'
import { ThemePicker } from './Theme/ThemePicker.tsx'
import { discardChangesQuestion } from './unsavedChanges.ts'

/**
 * The module named in the address (#fishing), following the tabs and the browser's back button. When the module may
 * not be left (its changes are not saved and the user keeps them), the address goes back to it. The hash has already
 * changed by then, so the history keeps one extra entry for the current module; Back then stays on it once.
 */
function useActiveModule(canLeave: () => Promise<boolean>): AdminModule {
  const [active, setActive] = useState(moduleFromAddress)
  useEffect(() => {
    const follow = async () => {
      const next = moduleFromAddress()
      if (next.id === active.id) return
      if (await canLeave()) setActive(next)
      else window.history.replaceState(null, '', `#${active.id}`)
    }
    window.addEventListener('hashchange', follow)
    return () => window.removeEventListener('hashchange', follow)
  }, [active, canLeave])
  return active
}

/**
 * Whether the module on show holds changes that are not saved yet, as it reports through onUnsavedChange, and the
 * question to ask before losing them. Closing or reloading the tab gets the browser's own warning, since a page may
 * not show its own dialog then.
 */
function useUnsavedChangesGuard() {
  const hasUnsavedChanges = useRef(false)
  const { confirm, dialog } = useConfirm()

  const trackUnsavedChanges = useCallback((unsaved: boolean) => {
    hasUnsavedChanges.current = unsaved
  }, [])

  const canLeave = useCallback(
    async () => !hasUnsavedChanges.current || (await confirm(discardChangesQuestion)),
    [confirm],
  )

  useEffect(() => {
    const warnBeforeClosing = (event: BeforeUnloadEvent) => {
      if (hasUnsavedChanges.current) event.preventDefault()
    }
    window.addEventListener('beforeunload', warnBeforeClosing)
    return () => window.removeEventListener('beforeunload', warnBeforeClosing)
  }, [])

  return { trackUnsavedChanges, canLeave, dialog }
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
  const { trackUnsavedChanges, canLeave, dialog } = useUnsavedChangesGuard()
  const guestWelcome = useConfirm()
  const active = useActiveModule(canLeave)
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

  /** Shows the signed-in site, and tells a guest once, on arrival, what they may do. */
  function enter(signedIn: Session) {
    setError(null)
    setSession(signedIn)
    if (signedIn.role === 'guest') {
      void guestWelcome.confirm({
        title: 'Welcome, guest',
        message:
          'As a guest you have read-only access to most modules and data: you can look around, but not change ' +
          'anything. Sign in as the admin to make changes.',
        confirmLabel: 'OK',
        acknowledgeOnly: true,
      })
    }
  }

  /** The header's Sign out (or a guest's Sign in): asks first when the module holds unsaved changes. */
  async function chooseToLeave() {
    if (await canLeave()) leave()
  }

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
                <button type="button" className="link" onClick={chooseToLeave}>{session.role === 'guest' ? 'Sign in' : 'Sign out'}</button>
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

        {!session && <SignInForm onSignedIn={enter} />}
        {session && (
          <active.Page
            key={active.id}
            session={session}
            onFailed={showFailure}
            onSucceeded={clearFailure}
            onUnsavedChange={trackUnsavedChanges}
          />
        )}
        {dialog}
        {guestWelcome.dialog}
      </main>
    </>
  )
}
