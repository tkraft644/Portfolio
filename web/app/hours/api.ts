import { apiGet, apiSend } from '../utils/api';

export { ApiError } from '../utils/api';

const base = '/api/admin/hours';

export const request = <T>(method: 'GET' | 'POST' | 'PUT', path: string, body?: unknown): Promise<T> =>
  method === 'GET' ? apiGet<T>(base + path) : apiSend<T>(method, base + path, body);

export const exportUrl = (year: number, month: number, format: 'xlsx' | 'pdf') =>
  `${base}/export/${year}/${month}/${format}`;

export const dataUrl = `${base}/data`;
