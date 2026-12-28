export type DayKind = 'Work' | 'Free' | 'TimeOff';

export interface ProjectEntry {
  client: string;
  project: string;
  minutes: number | null;
}

export interface DayView {
  date: string;
  kind: DayKind;
  minutes: number | null;
  totalMinutes: number | null;
  timeOffMinutes: number;
  note: string;
  tickets: string;
  projects: ProjectEntry[];
  holiday: boolean;
  missingProject: boolean;
  previousWorked: string | null;
}

export interface MonthStats {
  worked: number;
  target: number;
  workdays: number;
  deviation: number;
  enteredDays: number;
  timeOff: number;
  missingProjects: number;
  rate: number;
  net: number;
  plan: number;
  bank: number;
}

export interface WorkItem {
  date: string;
  minutes: number;
  note: string;
  tickets: string;
}

export interface ProjectTotal {
  client: string;
  project: string;
  minutes: number;
  amount: number;
  items: WorkItem[];
}

export interface ClientTotal {
  client: string;
  minutes: number;
  amount: number;
  projects: ProjectTotal[];
}

export interface ProjectName {
  client: string;
  project: string;
}

export interface Finance {
  billableHours: number;
  net: number;
  vat: number;
  gross: number;
  pit: number;
  zus: number;
  fixedCosts: number;
  fixedCostCount: number;
  company: number;
  private: number;
  vatRate: number;
  pitRate: number;
  zusRate: number;
}

export interface MonthView {
  revision: number;
  year: number;
  month: number;
  days: DayView[];
  stats: MonthStats;
  yearToDate: { net: number; plan: number; timeOff: number };
  clients: ClientTotal[];
  recent: ProjectName[];
  finance: Finance;
}

export interface YearView {
  year: number;
  worked: number;
  net: number;
  months: { month: number; worked: number; net: number; bank: number }[];
  clients: { client: string; minutes: number; amount: number }[];
}

export interface Rate {
  year: number;
  month: number;
  rate: number;
}

export interface Cost {
  name: string;
  amount: number;
}

export interface Settings {
  revision: number;
  pitRate: number;
  zusRate: number;
  vatRate: number;
  rates: Rate[];
  fixedCosts: Cost[];
}

export interface Backup {
  id: number;
  name: string;
  createdAtUtc: string;
}

export type DayActionType =
  | 'Kind'
  | 'AddProjectTime'
  | 'AddBlankProject'
  | 'RemoveProject'
  | 'CopyPrevious'
  | 'WholeDay'
  | 'Tidy';

export interface DayAction {
  type: DayActionType;
  dates: string[];
  kind?: DayKind;
  client?: string;
  project?: string;
  index?: number;
}
