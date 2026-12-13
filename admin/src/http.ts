/**
 * How the site talks to the API: the address, the sign-in token, JSON in and out, and turning every failed answer into
 * an error the user can act on. Sign-in is in Login/session.ts; each module's endpoints are in its folder
 * under Modules/.
 */

const apiBase = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

/** Which form field broke which rules, keyed by the field's JSON name. */
export type Problems<Field extends string> = Partial<Record<Field, string[]>>

/** The API refused the edit; `problems` says which form field broke which rule. */
export class EditRefused<Field extends string = string> extends Error {
  readonly problems: Problems<Field>
  constructor(problems: Problems<Field>) {
    super('The API refused the edit.')
    this.problems = problems
  }
}

export class SignedOut extends Error {
  constructor() {
    super('Your session has ended. Please sign in again.')
  }
}

/** Reads the JSON answer of a signed-in request. */
export async function get<Answer>(path: string, token: string): Promise<Answer> {
  const response = await authorized('GET', path, token)
  return (await response.json()) as Answer
}

/**
 * Sends `body` as JSON with the signed-in user's token and returns the API's JSON answer. A refusal that names one of
 * `formFields` becomes an `EditRefused`, so the form can show it beside that field.
 */
export async function post<Answer, Field extends string = string>(
  path: string,
  token: string,
  body: unknown,
  formFields: readonly Field[] = [],
): Promise<Answer> {
  const response = await authorized('POST', path, token, body, formFields)
  return (await response.json()) as Answer
}

/**
 * Sends `body` as JSON with the signed-in user's token and returns the API's JSON answer. A refusal that names one of
 * `formFields` becomes an `EditRefused`, so the form can show it beside that field.
 */
export async function put<Answer, Field extends string = string>(
  path: string,
  token: string,
  body: unknown,
  formFields: readonly Field[] = [],
): Promise<Answer> {
  const response = await authorized('PUT', path, token, body, formFields)
  return (await response.json()) as Answer
}

/** Deletes with the signed-in user's token; the API answers with no body. */
export async function remove(path: string, token: string): Promise<void> {
  await authorized('DELETE', path, token)
}

/**
 * Every request goes through here. A request that never reaches the API (offline, API down, blocked by CORS) rejects
 * with the browser's own wording, such as "Failed to fetch"; this turns it into one the user can act on.
 */
export async function send(path: string, init?: RequestInit): Promise<Response> {
  const url = apiUrl(path)
  try {
    return await fetch(url, init)
  } catch (failure) {
    console.error(`Could not reach ${url}.`, failure)
    throw new Error("Can't reach the API. Check your connection and try again; if it keeps happening, the API is down.")
  }
}

/** Every request's address. Throws, so the message reaches the screen, when the build was made without the API's address. */
function apiUrl(path: string): string {
  if (!apiBase) throw new Error('VITE_API_URL is not set. Copy .env.example to .env.local, or set it in the build.')
  return `${apiBase}${path}`
}

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE'

/**
 * A request with the signed-in user's token, and `body` as JSON when there is one. Returns only a successful answer:
 * a 400 becomes an `EditRefused` when it names one of `formFields`, so the form can show it there, and every other
 * failure throws through `throwIfFailed`.
 */
async function authorized<Field extends string>(
  method: Method,
  path: string,
  token: string,
  body?: unknown,
  formFields: readonly Field[] = [],
): Promise<Response> {
  const headers: Record<string, string> = { Authorization: `Bearer ${token}` }
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  const response = await send(path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (response.status === 400) throw await refusalFrom(response, formFields)
  await throwIfFailed(response)
  return response
}

/** The body of an error answer, or null when it is not JSON; logged either way, since the caller only shows a summary. */
async function problemBody(response: Response): Promise<{ errors?: Record<string, unknown>; title?: unknown } | null> {
  try {
    const body: unknown = await response.json()
    console.error(`The API answered ${response.status}.`, body)
    return (body ?? {}) as { errors?: Record<string, unknown>; title?: unknown }
  } catch (error) {
    console.error(`The API answered ${response.status} with a body that is not JSON.`, error)
    return null
  }
}

/**
 * The error for a 400. An `EditRefused` only when the API named one of `formFields`, so the form shows it beside that
 * field; any other 400 becomes a plain error for the page's banner, never an empty refusal that shows nothing.
 */
async function refusalFrom<Field extends string>(response: Response, formFields: readonly Field[]): Promise<Error> {
  const unexplained = new Error('The API refused the change (400) without saying why.')
  const problem = await problemBody(response)
  if (!problem) return unexplained

  const errors = problem.errors ?? {}
  const problems: Problems<Field> = {}
  for (const field of formFields) {
    const messages = errors[field]
    if (Array.isArray(messages) && messages.length > 0) problems[field] = messages.map(String)
  }
  if (Object.keys(problems).length > 0) return new EditRefused(problems)

  const otherMessages = Object.values(errors).filter(Array.isArray).flat().map(String)
  if (otherMessages.length > 0) return new Error(`The API refused the change: ${otherMessages.join(' ')}`)
  return typeof problem.title === 'string' ? new Error(`The API refused the change: ${problem.title}`) : unexplained
}

async function throwIfFailed(response: Response) {
  if (response.status === 401) throw new SignedOut()
  if (response.status === 403) throw new Error('This account may look but not change anything. Sign in as the admin to edit.')
  if (response.status === 409) {
    const problem = await problemBody(response)
    throw new Error(typeof problem?.title === 'string' ? problem.title : 'The API refused the change (409).')
  }
  if (!response.ok) throw new Error(`The API answered ${response.status} ${response.statusText}.`)
}
