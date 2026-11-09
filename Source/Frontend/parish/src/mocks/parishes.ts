import type { ApiResponse, PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import type { Parish, ParishInput, ParishOptions, ParishStatus, ParishSummary } from '@app/types/parish'
import { API_MESSAGES, API_STATUS, mockAnswer } from './messages'

/** Fictional data for the prototype (`VITE_DATA_SOURCE=mock`). Delete `src/mocks` and the mock branch of each service when the API is live. */
const DIOCESES = [
  { id: 'd1', name: 'Archdiocese of Springfield' },
  { id: 'd2', name: 'Diocese of Riverton' },
  { id: 'd3', name: 'Diocese of Lakeview' },
  { id: 'd4', name: 'Diocese of Stonebridge' },
]

const LANGUAGES = ['English', 'Spanish', 'Latin', 'Tagalog', 'Polish', 'Vietnamese']
const SERVICES = ['Daily Mass', 'Confession', 'Baptism', 'Marriage Prep', 'Youth Group', 'Food Pantry']

const SAINTS = ['St. Mary', 'St. Joseph', 'St. Anne', 'St. Peter', 'St. Francis', 'St. Teresa', 'St. Michael', 'St. Patrick', 'Holy Cross', 'Sacred Heart', 'Our Lady of Grace', 'St. Augustine', 'St. Catherine', 'St. Thomas']
const CITIES = ['Springfield', 'Riverton', 'Lakeview', 'Stonebridge', 'Maple Glen', 'Oakdale', 'Fairhaven']
const PRIESTS = ['Fr. Daniel Ortiz', 'Fr. Paul Nguyen', 'Fr. Thomas Reed', 'Fr. Mark Kowalski', 'Fr. Luis Navarro', 'Fr. Peter Collins']
const STATUSES: ParishStatus[] = ['Active', 'Active', 'Active', 'Pending', 'Inactive']

const pick = <T,>(list: T[], i: number): T => list[i % list.length] as T

const seed = (): Parish[] =>
  Array.from({ length: 42 }, (_, i) => {
    const diocese = pick(DIOCESES, i * 3 + 1)
    const city = pick(CITIES, i * 5)
    const name = `${pick(SAINTS, i * 7)} Parish${i >= SAINTS.length ? ` ${city}` : ''}`
    return {
      id: `p${String(i + 1).padStart(3, '0')}`,
      name,
      dioceseId: diocese.id,
      diocese: diocese.name,
      city,
      priest: pick(PRIESTS, i * 2),
      email: `office${i + 1}@example.org`,
      phone: `555-01${String(10 + i).padStart(2, '0')}`,
      members: 180 + ((i * 137) % 1900),
      status: pick(STATUSES, i * 4 + 1),
      foundedOn: `${1880 + ((i * 11) % 130)}-0${(i % 9) + 1}-1${i % 9}`,
      languages: ['English', ...(i % 3 === 0 ? ['Spanish'] : []), ...(i % 5 === 0 ? ['Latin'] : [])],
      services: SERVICES.filter((_, s) => (i + s) % 2 === 0),
      description: `A welcoming community serving ${city} and the surrounding area.`,
      tags: i % 4 === 0 ? ['historic'] : i % 4 === 1 ? ['youth'] : [],
    }
  })

let store = seed()

const delay = <T,>(value: T, ms = 250) => new Promise<T>((resolve) => { globalThis.setTimeout(() => { resolve(value) }, ms) })

export const mockParishes = {
  list: (query: PageQuery): Promise<ApiResponse<PagedResult<Parish>>> => {
    const needle = query.search?.trim().toLowerCase()
    let rows = needle ? store.filter((p) => [p.name, p.city, p.priest, p.diocese, p.status].some((v) => v.toLowerCase().includes(needle))) : [...store]
    if (query.sortBy) {
      const key = query.sortBy as keyof Parish
      rows.sort((a, b) => String(a[key]).localeCompare(String(b[key]), undefined, { numeric: true }) * (query.sortDescending ? -1 : 1))
    }
    const totalCount = rows.length
    rows = rows.slice((query.pageNumber - 1) * query.pageSize, query.pageNumber * query.pageSize)
    return delay(mockAnswer({ items: rows, totalCount, pageNumber: query.pageNumber, pageSize: query.pageSize }, API_MESSAGES.dataRetrieved))
  },
  get: (id: string): Promise<ApiResponse<Parish>> => {
    const found = store.find((p) => p.id === id)
    return found ? delay(mockAnswer(found, API_MESSAGES.dataRetrieved)) : Promise.reject(new ApiError(404, API_MESSAGES.noRecordFound, mockAnswer(null, API_MESSAGES.noRecordFound, 404)))
  },
  save: (input: ParishInput, id?: string): Promise<ApiResponse<Parish>> => {
    const diocese = DIOCESES.find((d) => d.id === input.dioceseId)?.name ?? ''
    if (id) {
      const updated: Parish = { ...input, id, diocese }
      store = store.map((p) => (p.id === id ? updated : p))
      return delay(mockAnswer(updated, API_MESSAGES.updated, API_STATUS.updated))
    }
    const created: Parish = { ...input, id: `p${String(store.length + 1).padStart(3, '0')}`, diocese }
    store = [created, ...store]
    return delay(mockAnswer(created, API_MESSAGES.saved, API_STATUS.created))
  },
  remove: (id: string): Promise<ApiResponse<boolean>> => {
    store = store.filter((p) => p.id !== id)
    return delay(mockAnswer(true, API_MESSAGES.deleted, API_STATUS.deleted))
  },
  summary: (): Promise<ApiResponse<ParishSummary>> => {
    const count = (key: (p: Parish) => string) => Object.entries(store.reduce<Record<string, number>>((acc, p) => ({ ...acc, [key(p)]: (acc[key(p)] ?? 0) + 1 }), {})).map(([name, value]) => ({ name, value }))
    return delay(mockAnswer({
      total: store.length,
      members: store.reduce((sum, p) => sum + p.members, 0),
      byStatus: count((p) => p.status),
      byDiocese: count((p) => p.diocese.replace(/^(Arch)?[Dd]iocese of /, '')),
      growth: ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul'].map((name, i) => ({ name, value: 1200 + i * 140 + (i % 2) * 60 })),
    }, API_MESSAGES.dataRetrieved))
  },
  options: (): Promise<ApiResponse<ParishOptions>> => delay(mockAnswer({ dioceses: DIOCESES, languages: LANGUAGES, services: SERVICES }, API_MESSAGES.dataRetrieved)),
}
