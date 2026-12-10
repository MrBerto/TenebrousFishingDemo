import type { FieldProblems, FishEdit, FishList, LakeFish } from './fish.ts'

const apiUrl = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')
if (!apiUrl) throw new Error('VITE_API_URL is not set. Copy .env.example to .env.local, or set it in the build.')

const tokenKey = 'fish-admin-token'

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

export function savedToken(): string | null {
  try {
    return sessionStorage.getItem(tokenKey)
  } catch {
    return null
  }
}

export function signOut() {
  try {
    sessionStorage.removeItem(tokenKey)
  } catch (error) {
    console.warn('Could not clear the saved sign-in.', error)
  }
}

export async function signIn(username: string, password: string): Promise<string> {
  const response = await fetch(`${apiUrl}/admin/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password }),
  })
  if (response.status === 401) throw new Error('Wrong username or password.')
  if (response.status === 429) throw new Error('Too many attempts. Wait a minute and try again.')
  if (!response.ok) throw new Error(`Sign-in failed (${response.status}).`)

  const { token } = (await response.json()) as { token: string }
  try {
    sessionStorage.setItem(tokenKey, token)
  } catch (error) {
    console.warn('Could not save the sign-in; you will need to sign in again after a reload.', error)
  }
  return token
}

export async function loadFish(token: string): Promise<FishList> {
  const response = await fetch(`${apiUrl}/admin/fish`, { headers: { Authorization: `Bearer ${token}` } })
  await throwIfFailed(response)
  return (await response.json()) as FishList
}

export async function editFish(token: string, id: string, edit: FishEdit): Promise<LakeFish> {
  const response = await fetch(`${apiUrl}/admin/fish/${encodeURIComponent(id)}`, {
    method: 'PUT',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify(edit),
  })
  if (response.status === 400) {
    const problem = (await response.json()) as { errors?: FieldProblems }
    throw new EditRefused(problem.errors ?? {})
  }
  await throwIfFailed(response)
  return (await response.json()) as LakeFish
}

async function throwIfFailed(response: Response) {
  if (response.status === 401) throw new SignedOut()
  if (!response.ok) throw new Error(`The API answered ${response.status} ${response.statusText}.`)
}
