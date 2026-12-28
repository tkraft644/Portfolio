export type PaymentStatus = 'Open' | 'Paid' | 'Company';

export type Group = 'fixed' | 'variable';

export interface Income {
  name: string;
  amount: number;
  hours: number | null;
  rate: number | null;
  taxed: boolean;
  fromHours: boolean;
  manual: boolean;
}

export interface PaymentItem {
  name: string;
  amount: number;
  percent: number | null;
  account: string;
  outsideBudget: boolean;
  status: PaymentStatus;
}

export interface PaymentMonth {
  year: number;
  month: number;
  incomes: Income[];
  fixed: PaymentItem[];
  variable: PaymentItem[];
  savingsStart: number | null;
  norm: number;
}

export interface PaymentsView {
  revision: number;
  months: PaymentMonth[];
}

export interface PaymentsBackup {
  id: number;
  name: string;
  createdAtUtc: string;
}
