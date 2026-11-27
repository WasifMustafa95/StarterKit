const origin = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
const offlineMessage = 'No internet connection. Check your connection and try again.'
const isOffline = () => navigator.onLine === false

export class ApiError extends Error {
  readonly status: number
  readonly errors: Record<string, string[]>
  constructor(message: string, status = 0, errors: Record<string, string[]> = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.errors = errors
  }
}

export async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  options.signal?.throwIfAborted()
  if (isOffline()) throw new ApiError(offlineMessage)
  let response: Response
  const headers = new Headers(options.headers)
  if (options.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  const timeout = AbortSignal.timeout(30_000)
  try {
    response = await fetch(`${origin}${path}`, {
      ...options,
      credentials: 'include',
      headers,
      signal: options.signal ? AbortSignal.any([options.signal, timeout]) : timeout,
      cache: 'no-store',
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    if (isOffline()) throw new ApiError(offlineMessage)
    if (timeout.aborted) throw new ApiError('The request timed out. Please try again.')
    throw new ApiError('We couldn’t reach the server. Check your connection and try again.')
  }
  const text = await response.text()
  let data: unknown
  try { data = text ? JSON.parse(text) : undefined } catch {
    throw new ApiError('The server returned an unexpected response. Please try again.', response.status)
  }
  if (!response.ok) {
    const body = data && typeof data === 'object' ? data as Record<string, unknown> : {}
    const errors: Record<string, string[]> = {}
    if (body.errors && typeof body.errors === 'object') {
      for (const [key, value] of Object.entries(body.errors)) {
        errors[key.toLowerCase()] = Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : typeof value === 'string' ? [value] : []
      }
    }
    throw new ApiError(typeof body.message === 'string' ? body.message : 'We couldn’t complete that request. Please try again.', response.status, errors)
  }
  return data as T
}

let csrf: Promise<string> | undefined
function csrfToken(): Promise<string> {
  csrf ??= request<{ token: string }>('/api/BrowserAuth/Csrf').then(data => {
    if (!data?.token) throw new ApiError('Unable to prepare a secure request. Please try again.')
    return data.token
  }).catch(error => { csrf = undefined; throw error })
  return csrf
}

export async function browserAction<T>(action: 'Authenticate' | 'RefreshTokens' | 'Logout', body?: unknown, signal?: AbortSignal): Promise<T> {
  const send = async () => request<T>(`/api/BrowserAuth/${action}`, {
    method: 'POST', body: JSON.stringify(body ?? {}), signal,
    headers: { 'X-CSRF-Token': await csrfToken() },
  })
  try { return await send() } catch (error) {
    // A server restart or a cleared antiforgery cookie can invalidate the cached token.
    if (!(error instanceof ApiError) || error.status !== 400 || Object.keys(error.errors).length > 0) throw error
    csrf = undefined
    return send()
  }
}

export function messageFor(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.'
}
