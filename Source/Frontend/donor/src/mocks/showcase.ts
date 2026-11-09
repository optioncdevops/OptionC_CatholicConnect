/** Fictional data for the component demo page (`/components`), so the showcase depends on no API and no module. */
export const LANGUAGES = ['English', 'Spanish', 'Latin', 'Tagalog', 'Polish', 'Vietnamese']

export type DemoStatus = 'Active' | 'Pending' | 'Inactive'

export interface DemoRow {
  id: string
  name: string
  city: string
  members: number
  status: DemoStatus
  contact: string
}

const CITIES = ['Springfield', 'Riverton', 'Lakeside', 'Fairview', 'Oakdale', 'Brookfield']
const STATUSES: DemoStatus[] = ['Active', 'Pending', 'Inactive']

export const DEMO_ROWS: DemoRow[] = Array.from({ length: 24 }, (_, i) => ({
  id: `demo-${i + 1}`,
  name: `Sample Record ${i + 1}`,
  city: CITIES[i % CITIES.length] ?? '',
  members: 120 + i * 37,
  status: STATUSES[i % STATUSES.length] ?? 'Active',
  contact: `Contact ${i + 1}`,
}))
