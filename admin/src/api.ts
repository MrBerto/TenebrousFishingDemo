import type { FieldProblems, FishEdit, FishList, LakeFish } from './fish.ts'

const apiBase = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

/** Every request's address. Throws, so the message reaches the screen, when the build was made without the API's address. */
function apiUrl(path: string): string {
  if (!apiBase) throw new Error('VITE_API_URL is not set. Copy .env.example to .env.local, or set it in the build.')
  return `${apiBase}${path}`
}

/**
 * Every request goes through here. A request that never reaches the API (offline, API down, blocked by CORS) rejects
 * with the browser's own wording, such as "Failed to fetch"; this turns it into one the user can act on.
 */
async function send(path: string, init?: RequestInit): Promise<Response> {
  const url = apiUrl(path)
  try {
    return await fetch(url, init)
  } catch (failure) {
    console.error(`Could not reach ${url}.`, failure)
    throw new Error("Can't reach the fish API. Check your connection and try again; if it keeps happening, the API is down.")
  }
}

const sessionKey = 'fish-admin-session'

/**
 * What the signed-in user may do. Mirrors AdminRoles.cs. The API decides from the signed token; the site only uses
 * this to hide controls.
 */
export type Role = 'editor' | 'guest'

/** The part of the sign-in answer (AdminToken in AdminSignIn.cs) the site keeps. */
export interface Session {
  token: string
  role: Role
}

/** The API refused the edit; `problems` says which field broke which rule. */
export class EditRefused extends Error {
  readonly problems: FieldProblems
  constructor(problems: FieldProblems) {
    super('The API refused the edit.')
    this.problems = problems
  }
}

export class SignedOut extends Error {
  constructor() {
    super('Your session has ended. Please sign in again.')
  }
}

export function savedSession(): Session | null {
  try {
    const saved = sessionStorage.getItem(sessionKey)
    if (!saved) return null
    const session = JSON.parse(saved) as Partial<Session>
    if (typeof session.token === 'string' && (session.role === 'editor' || session.role === 'guest'))
      return { token: session.token, role: session.role }
    console.warn('Ignoring a saved sign-in in an unknown format.')
    return null
  } catch (error) {
    console.warn('Could not read the saved sign-in; please sign in again.', error)
    return null
  }
}

export function signOut() {
  try {
    sessionStorage.removeItem(sessionKey)
  } catch (error) {
    console.warn('Could not clear the saved sign-in.', error)
  }
}

export async function signIn(username: string, password: string): Promise<Session> {
  const response = await send('/admin/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  })
  if (response.status === 401) throw new Error('Wrong username or password.')
  if (response.status === 429) throw new Error('Too many attempts. Wait a minute and try again.')
  if (!response.ok) throw new Error(`Sign-in failed (${response.status}).`)
  return await keepSession(response)
}

/** A read-only session without a password. */
export async function signInAsGuest(): Promise<Session> {
  const response = await send('/admin/guest', { method: 'POST' })
  if (response.status === 429) throw new Error('Too many guest visits from here. Wait a minute and try again.')
  if (!response.ok) throw new Error(`Guest sign-in failed (${response.status}).`)
  return await keepSession(response)
}

async function keepSession(response: Response): Promise<Session> {
  const { token, role } = (await response.json()) as Session
  if (role !== 'editor' && role !== 'guest') throw new Error(`The API answered with an unknown role: ${String(role)}.`)
  const session = { token, role }
  try {
    sessionStorage.setItem(sessionKey, JSON.stringify(session))
  } catch (error) {
    console.warn('Could not save the sign-in; you will need to sign in again after a reload.', error)
  }
  return session
}

export async function loadFish(token: string): Promise<FishList> {
  const response = await send('/admin/fish', { headers: { Authorization: `Bearer ${token}` } })
  await throwIfFailed(response)
  return (await response.json()) as FishList
}

export async function editFish(token: string, id: string, edit: FishEdit): Promise<LakeFish> {
  const response = await send(`/admin/fish/${encodeURIComponent(id)}`, {
    method: 'PUT',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify(edit),
  })
  if (response.status === 400) throw await refusalFrom(response)
  await throwIfFailed(response)
  return (await response.json()) as LakeFish
}

const editFields: readonly (keyof FishEdit)[] = ['tint', 'minSize', 'maxSize']

/**
 * The error for a 400. An `EditRefused` only when the API named a field of the form, so the editor shows it beside that
 * field; any other 400 becomes a plain error for the page's banner, never an empty refusal that shows nothing.
 */
async function refusalFrom(response: Response): Promise<Error> {
  const unexplained = new Error('The API refused the edit (400) without saying why.')
  let body: unknown
  try {
    body = await response.json()
  } catch (error) {
    console.error('The API refused the edit with a body that is not JSON.', error)
    return unexplained
  }

  const problem = (body ?? {}) as { errors?: Record<string, unknown>; title?: unknown }
  const errors = problem.errors ?? {}
  const problems: FieldProblems = {}
  for (const field of editFields) {
    const messages = errors[field]
    if (Array.isArray(messages) && messages.length > 0) problems[field] = messages.map(String)
  }
  if (Object.keys(problems).length > 0) return new EditRefused(problems)

  console.error('The API refused the edit without naming a field of the form.', body)
  const otherMessages = Object.values(errors).filter(Array.isArray).flat().map(String)
  if (otherMessages.length > 0) return new Error(`The API refused the edit: ${otherMessages.join(' ')}`)
  return typeof problem.title === 'string' ? new Error(`The API refused the edit: ${problem.title}`) : unexplained
}

async function throwIfFailed(response: Response) {
  if (response.status === 401) throw new SignedOut()
  if (response.status === 403) throw new Error('This account may look but not change fish. Sign in as the admin to edit.')
  if (!response.ok) throw new Error(`The API answered ${response.status} ${response.statusText}.`)
}
