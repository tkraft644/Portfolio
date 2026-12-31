export interface SiteContact {
  email: string;
  formEnabled: boolean;
}

export type ContactField = 'name' | 'email' | 'message';

export function contactProblem(values: Record<ContactField, string>): ContactField | null {
  if (values.name.trim().length < 2) {
    return 'name';
  }

  if (!/^[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+$/.test(values.email.trim())) {
    return 'email';
  }

  return values.message.trim().length < 10 ? 'message' : null;
}
