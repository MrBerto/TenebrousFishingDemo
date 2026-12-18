import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { signInAsGuest, type Session } from './session.ts'
import { SignInForm, slowSignInDelayMs } from './SignInForm.tsx'

vi.mock('./session.ts', async importOriginal => ({
  ...(await importOriginal<typeof import('./session.ts')>()),
  signIn: vi.fn(),
  signInAsGuest: vi.fn(),
}))

const waitMessage = /please wait a few more seconds/i

/** Starts a guest sign-in that answers only when the returned function is called. */
function startSignInThatWaits(): (session: Session) => Promise<void> {
  let answer: (session: Session) => void = () => {}
  vi.mocked(signInAsGuest).mockReturnValue(new Promise(resolve => (answer = resolve)))
  render(<SignInForm onSignedIn={() => {}} />)
  act(() => screen.getByRole('button', { name: 'Continue as a guest' }).click())
  return async session => {
    await act(async () => answer(session))
  }
}

beforeEach(() => vi.useFakeTimers())
afterEach(() => vi.useRealTimers())

describe('SignInForm while the database wakes up', () => {
  it('asks the user to wait once the sign-in takes longer than the delay', () => {
    startSignInThatWaits()
    expect(screen.queryByText(waitMessage)).not.toBeInTheDocument()

    act(() => vi.advanceTimersByTime(slowSignInDelayMs))

    expect(screen.getByRole('status')).toHaveTextContent(waitMessage)
  })

  it('takes the message away when the sign-in answers', async () => {
    const answer = startSignInThatWaits()
    act(() => vi.advanceTimersByTime(slowSignInDelayMs))

    await answer({ token: 'guest-token', role: 'guest' })

    expect(screen.queryByText(waitMessage)).not.toBeInTheDocument()
  })

  it('does not show the message for a sign-in that answers quickly', async () => {
    const answer = startSignInThatWaits()
    await answer({ token: 'guest-token', role: 'guest' })

    act(() => vi.advanceTimersByTime(slowSignInDelayMs))

    expect(screen.queryByText(waitMessage)).not.toBeInTheDocument()
  })
})
