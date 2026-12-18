import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import App from './App.tsx'
import { signIn, signInAsGuest, type Session } from './Login/session.ts'
import { loadFish } from './Modules/Fishing/fishApi.ts'
import { changeSmallestSizeOf } from './Modules/Fishing/test/fishForms.ts'
import { sampleFishList } from './Modules/Fishing/test/sampleFish.ts'
import { discardQuestion } from './test/dialogs.ts'

vi.mock('./Modules/Fishing/fishApi.ts')

vi.mock('./Login/session.ts', async importOriginal => ({
  ...(await importOriginal<typeof import('./Login/session.ts')>()),
  signIn: vi.fn(),
  signInAsGuest: vi.fn(),
}))

const guestWelcome = () => screen.queryByRole('dialog', { name: 'Welcome, guest' })
const signInForm = () => screen.queryByRole('heading', { level: 2, name: 'Sign in' })

/** Starts the site as after a reload with this sign-in kept, as session.ts keeps it. */
function renderSignedInAs(session: Session) {
  sessionStorage.setItem('admin-session', JSON.stringify(session))
  render(<App />)
}

async function fishLoaded() {
  await screen.findByRole('group', { name: 'Show the fish as' })
}

function tryToCloseTheTab(): boolean {
  const beforeUnload = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(beforeUnload)
  return beforeUnload.defaultPrevented
}

beforeEach(() => {
  vi.mocked(loadFish).mockResolvedValue(sampleFishList())
  vi.mocked(signInAsGuest).mockResolvedValue({ token: 'guest-token', role: 'guest' })
  vi.mocked(signIn).mockResolvedValue({ token: 'editor-token', role: 'editor' })
})

describe('App guest welcome', () => {
  it('welcomes a guest once after they sign in, and not again after they acknowledge it', async () => {
    render(<App />)
    await userEvent.click(screen.getByRole('button', { name: 'Continue as a guest' }))

    expect(await screen.findByRole('dialog', { name: 'Welcome, guest' })).toHaveAccessibleDescription(
      /read-only access/,
    )
    expect(screen.queryByRole('button', { name: 'Cancel' })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'OK' }))
    await fishLoaded()
    expect(guestWelcome()).not.toBeInTheDocument()
  })

  it('does not welcome an editor', async () => {
    render(<App />)
    await userEvent.type(screen.getByLabelText('Username'), 'admin')
    await userEvent.type(screen.getByLabelText('Password'), 'any-password')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    await fishLoaded()
    expect(guestWelcome()).not.toBeInTheDocument()
  })

  it('does not welcome a guest again when the page reloads with their sign-in kept', async () => {
    renderSignedInAs({ token: 'guest-token', role: 'guest' })
    await fishLoaded()
    expect(guestWelcome()).not.toBeInTheDocument()
  })
})

describe('App sign out', () => {
  it('signs out at once when nothing is unsaved', async () => {
    renderSignedInAs({ token: 'editor-token', role: 'editor' })
    await fishLoaded()

    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }))

    expect(discardQuestion()).not.toBeInTheDocument()
    expect(signInForm()).toBeInTheDocument()
    expect(sessionStorage.getItem('admin-session')).toBeNull()
  })

  it('asks first when the module has unsaved changes, and stays signed in on Cancel', async () => {
    renderSignedInAs({ token: 'editor-token', role: 'editor' })
    await fishLoaded()
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }))
    expect(discardQuestion()).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(signInForm()).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Sign out' })).toBeInTheDocument()
  })

  it('signs out once the user discards the changes', async () => {
    renderSignedInAs({ token: 'editor-token', role: 'editor' })
    await fishLoaded()
    await changeSmallestSizeOf('Chub', '0.8')

    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }))
    await userEvent.click(screen.getByRole('button', { name: 'Discard changes' }))

    expect(signInForm()).toBeInTheDocument()
  })
})

describe('App closing the tab', () => {
  it('lets the tab close when nothing is unsaved', async () => {
    renderSignedInAs({ token: 'editor-token', role: 'editor' })
    await fishLoaded()
    expect(tryToCloseTheTab()).toBe(false)
  })

  it('blocks closing the tab only while there are unsaved changes', async () => {
    renderSignedInAs({ token: 'editor-token', role: 'editor' })
    await fishLoaded()

    await changeSmallestSizeOf('Chub', '0.8')
    expect(tryToCloseTheTab()).toBe(true)

    await changeSmallestSizeOf('Chub', '1')
    expect(tryToCloseTheTab()).toBe(false)
  })
})
