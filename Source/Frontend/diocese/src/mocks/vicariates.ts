import type { ApiResponse, PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import type { Vicariate, VicariateInput, VicariateOptions, VicariateSummary } from '@app/types/vicariate'
import { API_MESSAGES, API_STATUS, mockAnswer } from './messages'
import { VICARIATE_IN_USE_MESSAGE, mockVicariateInUse } from './parishes'

/** The texts of the Diocese API for a refused vicariate save (`DioceseMessages`), so the prototype answers like the API (rule F-11). */
const VICARIATE_MESSAGES = {
  nameExists: 'A Vicariate With This Name Already Exists.',
  emailExists: 'A Vicariate With This Email Already Exists.',
  codeExists: 'A Vicariate With This Id Already Exists.',
} as const

const VICARS = [{ id: 201, name: 'Fr. Daniel Ortiz' }, { id: 202, name: 'Fr. Paul Nguyen' }, { id: 203, name: 'Fr. Thomas Reed' }]
const NAMES = ['North', 'South', 'East', 'West', 'Central', 'Coastal', 'Valley', 'Highlands', 'Riverside', 'Lakeshore', 'Hillcrest', 'Old Town']

/** Fictional vicariates for the prototype (`VITE_DATA_SOURCE=mock`). */
let store: Vicariate[] = NAMES.map((name, i) => {
  const vicar = VICARS[i % VICARS.length] ?? VICARS[0]
  return {
    id: i + 1,
    code: `VIC${String(i + 1)}`,
    name: `${name} Vicariate`,
    vicarId: vicar?.id ?? null,
    vicarName: vicar?.name ?? null,
    startedOn: `19${String(50 + i)}-01-01T00:00:00`,
    establishedOn: `19${String(50 + i)}-06-01T00:00:00`,
    mobile: `(555) 555-01${String(10 + i)}`,
    landline: null,
    email: `${name.toLowerCase().replace(' ', '')}@example.org`,
    notes: null,
  }
})

const delay = <T,>(value: T, ms = 250) => new Promise<T>((resolve) => { globalThis.setTimeout(() => { resolve(value) }, ms) })
const conflict = (message: string) => Promise.reject(new ApiError(409, message, mockAnswer(null, message, 409)))
const notFound = () => Promise.reject(new ApiError(404, API_MESSAGES.noRecordFound, mockAnswer(null, API_MESSAGES.noRecordFound, 404)))
const summary = ({ id, code, name, vicarId, vicarName, establishedOn, email, mobile }: Vicariate): VicariateSummary => ({ id, code, name, vicarId, vicarName, establishedOn, email, mobile })

export const mockVicariates = {
  list: (query: PageQuery): Promise<ApiResponse<PagedResult<VicariateSummary>>> => {
    const needle = query.search?.trim().toLowerCase()
    let rows = needle ? store.filter((v) => v.name.toLowerCase().startsWith(needle) || v.code.toLowerCase().startsWith(needle)) : [...store]
    const key = (query.sortBy ?? 'name') as keyof VicariateSummary
    rows.sort((a, b) => String(a[key] ?? '').localeCompare(String(b[key] ?? ''), undefined, { numeric: true }) * (query.sortDescending ? -1 : 1))
    const totalCount = rows.length
    rows = rows.slice((query.pageNumber - 1) * query.pageSize, query.pageNumber * query.pageSize)
    return delay(mockAnswer({ items: rows.map(summary), totalCount, pageNumber: query.pageNumber, pageSize: query.pageSize }, API_MESSAGES.dataRetrieved))
  },
  get: (id: number): Promise<ApiResponse<Vicariate>> => {
    const found = store.find((v) => v.id === id)
    return found ? delay(mockAnswer(found, API_MESSAGES.dataRetrieved)) : notFound()
  },
  options: (): Promise<ApiResponse<VicariateOptions>> => delay(mockAnswer({ vicars: VICARS, isAutoCode: false, vicariatePrefix: null }, API_MESSAGES.dataRetrieved)),
  create: (input: VicariateInput): Promise<ApiResponse<number>> => {
    if (store.some((v) => v.name === input.name)) return conflict(VICARIATE_MESSAGES.nameExists)
    if (store.some((v) => v.email === input.email)) return conflict(VICARIATE_MESSAGES.emailExists)
    if (store.some((v) => v.code === input.code)) return conflict(VICARIATE_MESSAGES.codeExists)
    const id = Math.max(0, ...store.map((v) => v.id)) + 1
    const vicarName = VICARS.find((vicar) => vicar.id === input.vicarId)?.name ?? null
    store = [...store, { ...input, id, code: input.code ?? `VIC${String(id)}`, vicarName }]
    return delay(mockAnswer(id, API_MESSAGES.saved, API_STATUS.created))
  },
  update: (id: number, input: VicariateInput): Promise<ApiResponse<null>> => {
    const current = store.find((v) => v.id === id)
    if (!current) return notFound()
    if (store.some((v) => v.id !== id && v.name === input.name)) return conflict(VICARIATE_MESSAGES.nameExists)
    if (store.some((v) => v.id !== id && v.email === input.email)) return conflict(VICARIATE_MESSAGES.emailExists)
    const vicarName = VICARS.find((vicar) => vicar.id === input.vicarId)?.name ?? null
    store = store.map((v) => (v.id === id ? { ...v, ...input, code: v.code, vicarName } : v))
    return delay(mockAnswer(null, API_MESSAGES.updated))
  },
  remove: (id: number): Promise<ApiResponse<null>> => {
    if (!store.some((v) => v.id === id)) return notFound()
    if (mockVicariateInUse(id)) return conflict(VICARIATE_IN_USE_MESSAGE)
    store = store.filter((v) => v.id !== id)
    return delay(mockAnswer(null, API_MESSAGES.deleted))
  },
}
