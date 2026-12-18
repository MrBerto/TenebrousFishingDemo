import { useEffect, useState, type FormEvent } from 'react'
import { signIn, signInAsGuest, type Session } from './session.ts'
import { GroupBox } from '../CustomControls/GroupBox.tsx'
import './SignInForm.css'

/** How long a sign-in may take before the form says the systems are still getting ready. */
export const slowSignInDelayMs = 2000

/**
 * Whether the sign-in has been busy for longer than {@link slowSignInDelayMs}. Why a sign-in can be that slow:
 * "The sign-in says when the database is waking up" in docs/design-decisions.md.
 */
function useSlowSignIn(busy: boolean): boolean {
  const [slow, setSlow] = useState(false)
  useEffect(() => {
    if (!busy) return
    const timer = window.setTimeout(() => setSlow(true), slowSignInDelayMs)
    return () => {
      window.clearTimeout(timer)
      setSlow(false)
    }
  }, [busy])
  return slow
}

export function SignInForm({ onSignedIn }: { onSignedIn: (session: Session) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const slow = useSlowSignIn(busy)

  async function attempt(start: () => Promise<Session>) {
    setBusy(true)
    setError(null)
    try {
      onSignedIn(await start())
    } catch (failure) {
      console.error(failure)
      setError(failure instanceof Error ? failure.message : String(failure))
    } finally {
      setBusy(false)
    }
  }

  async function submit(event: FormEvent) {
    event.preventDefault()
    await attempt(() => signIn(username, password))
  }

  return (
    <GroupBox as="form" className="sign-in" title="Sign in" onSubmit={submit}>
      <label>
        Username
        <input value={username} onChange={e => setUsername(e.target.value)} autoComplete="username" required />
      </label>
      <label>
        Password
        <input
          type="password"
          value={password}
          onChange={e => setPassword(e.target.value)}
          autoComplete="current-password"
          required
        />
      </label>
      {error && <p className="error" role="alert">{error}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
      <p className="slow-sign-in" role="status">
        {slow && 'Please wait a few more seconds: the systems are getting ready for you.'}
      </p>
      <p className="guest-choice">
        Just looking?{' '}
        <button type="button" className="link" disabled={busy} onClick={() => attempt(signInAsGuest)}>
          Continue as a guest
        </button>{' '}
        to see the fish without changing them.
      </p>
    </GroupBox>
  )
}
