import { fishFormFields, type FishEdit, type FishList, type Fish, type NewCustomFish } from './fish.ts'
import { get, post, put, remove, send } from './http.ts'

/** The API's endpoints. How a request is sent and how its failures are turned into errors is in http.ts. */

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

export function loadFish(token: string): Promise<FishList> {
  return get<FishList>('/admin/fish', token)
}

export function addCustomFish(token: string, fish: NewCustomFish): Promise<Fish> {
  return post<Fish>('/admin/fish', token, fish, fishFormFields)
}

export function editFish(token: string, id: string, edit: FishEdit): Promise<Fish> {
  return put<Fish>(fishPath(id), token, edit, fishFormFields)
}

/** Only a custom fish can be deleted; the API answers 409 for a default one. */
export function deleteCustomFish(token: string, id: string): Promise<void> {
  return remove(fishPath(id), token)
}

function fishPath(id: string): string {
  return `/admin/fish/${encodeURIComponent(id)}`
}
