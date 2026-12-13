import { useState, type FormEvent } from 'react'
import { signIn, signInAsGuest, type Session } from './session.ts'
import { GroupBox } from '../CustomControls/GroupBox.tsx'
import './SignInForm.css'

export function SignInForm({ onSignedIn }: { onSignedIn: (session: Session) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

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
