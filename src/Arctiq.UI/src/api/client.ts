const BASE = '/api'

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${BASE}${path}`, {
    headers: { 'Content-Type': 'application/json', ...init?.headers },
    ...init,
  })
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}`)
  return res.json()
}

function get<T>(path: string, signal?: AbortSignal) {
  return request<T>(path, { signal })
}

function post<T>(path: string, body?: unknown, signal?: AbortSignal) {
  return request<T>(path, {
    method: 'POST',
    body: body ? JSON.stringify(body) : undefined,
    signal,
  })
}

function put<T>(path: string, body: unknown, signal?: AbortSignal) {
  return request<T>(path, {
    method: 'PUT',
    body: JSON.stringify(body),
    signal,
  })
}

function del<T>(path: string, signal?: AbortSignal) {
  return request<T>(path, { method: 'DELETE', signal })
}

export const api = { get, post, put, del }
