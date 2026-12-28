export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly errors: Record<string, string[]> = {},
  ) {
    super(message);
  }
}

let antiforgery: string | null = null;

export function resetAntiforgery() {
  antiforgery = null;
}

interface Problem {
  detail?: string;
  errors?: Record<string, string[]>;
}

export function toApiError(status: number, problem: Problem | null): ApiError {
  const errors = problem?.errors ?? {};
  const message = Object.values(errors).flat().join(' ') || problem?.detail || `Nie udało się (${status}).`;
  return new ApiError(message, status, errors);
}

export async function apiGet<T>(path: string): Promise<T> {
  const response = await fetch(path);
  return read<T>(response);
}

export async function apiSend<T = void>(method: 'POST' | 'PUT' | 'DELETE', path: string, body?: unknown): Promise<T> {
  let response = await send(method, path, body);
  if (response.status === 400) {
    const problem = (await response.clone().json().catch(() => null)) as Problem | null;
    if (!problem?.errors && !problem?.detail) {
      resetAntiforgery();
      response = await send(method, path, body);
    }
  }

  return read<T>(response);
}

async function send(method: string, path: string, body: unknown) {
  if (!antiforgery) {
    const payload = await read<{ token: string }>(await fetch('/api/antiforgery'));
    antiforgery = payload.token;
  }

  const headers: Record<string, string> = { RequestVerificationToken: antiforgery };
  const isForm = body instanceof FormData;
  if (body !== undefined && !isForm) {
    headers['Content-Type'] = 'application/json';
  }

  return fetch(path, {
    method,
    headers,
    body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
  });
}

async function read<T>(response: Response): Promise<T> {
  if (response.status === 401) {
    window.location.href = `/admin/login?returnUrl=${encodeURIComponent(window.location.pathname)}`;
  }

  if (!response.ok) {
    throw toApiError(response.status, await response.json().catch(() => null));
  }

  return response.status === 204 ? (undefined as T) : ((await response.json()) as T);
}
