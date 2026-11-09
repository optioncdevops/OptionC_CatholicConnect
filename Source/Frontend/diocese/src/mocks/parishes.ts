import type { ApiResponse, PagedResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import type { MissionParish, MissionParishInput, MissionParishOptions, MissionParishQuery, MissionParishSummary } from '@app/types/missionParish'
import { CLERGY_ROLE, type Parish, type ParishClergyMember, type ParishDetail, type ParishInput, type ParishOptions, type ParishQuery, type ParishSummary } from '@app/types/parish'
import { MOCK_COUNTRIES, MOCK_STATES } from './diocese'
import { API_MESSAGES, API_STATUS, mockAnswer } from './messages'

/** The texts of the Diocese API for a refused parish or mission parish call (`DioceseMessages`), so the prototype answers like the API. */
const PARISH_MESSAGES = {
  codeExists: 'A Parish Or Mission Parish With This Id Already Exists.',
  emailExists: 'A Parish Or Mission Parish With This Email Already Exists.',
  adminEmailExists: 'An Account With This Login Email Already Exists.',
  hasMissionParishes: 'This Parish Has Mission Parishes And Cannot Be Deleted.',
  mainParishInvalid: 'The Selected Parish Is Not Valid For This Diocese.',
  vicariateInUse: 'This Vicariate Is Used By Parishes And Cannot Be Deleted.',
} as const

const VICARIATES = [{ id: 1, name: 'North Vicariate' }, { id: 2, name: 'South Vicariate' }, { id: 3, name: 'East Vicariate' }]
const PRIESTS = [{ id: 201, name: 'Fr. Daniel Ortiz' }, { id: 202, name: 'Fr. Paul Nguyen' }, { id: 203, name: 'Fr. Thomas Reed' }, { id: 204, name: 'Fr. Mark Bell' }, { id: 205, name: 'Fr. Luke Hart' }]
const PATRONS = ['St. Mary', 'St. Joseph', 'St. Peter', 'Holy Family', 'St. Anne', 'Sacred Heart', 'St. Francis', 'St. Michael']
const CITIES = ['Springfield', 'Riverton', 'Lakeside', 'Fairview']

/** One fictional row per parish or mission parish (as `dbo.Parish`: a row with `mainParishId` is a mission parish). */
interface MockRow extends Parish {
  mainParishId: number | null
  admin: { firstName: string; lastName: string; gender: 0 | 1; email: string } | null
  clergy: ParishClergyMember[]
}

const parishRow = (i: number): MockRow => {
  const vicariate = VICARIATES[i % VICARIATES.length] ?? null
  const pastor = i < 3 ? (PRIESTS[i] ?? null) : null
  const patron = PATRONS[i % PATRONS.length] ?? 'St. Mary'
  const city = CITIES[i % CITIES.length] ?? 'Springfield'
  const state = MOCK_STATES[i % 2] ?? MOCK_STATES[0]
  return {
    id: i + 1,
    code: `PAR${String(i + 1)}`,
    name: `${patron} Parish`,
    patron,
    vicariateId: vicariate?.id ?? null,
    vicariateName: vicariate?.name ?? null,
    startedOn: `19${String(60 + i)}-01-01T00:00:00`,
    establishedOn: `19${String(60 + i)}-06-01T00:00:00`,
    pastorId: pastor?.id ?? null,
    pastorName: pastor?.name ?? null,
    addressLine1: `${String(10 + i)} Church Road`,
    addressLine2: null,
    city,
    stateId: state?.id ?? 5,
    stateName: state?.name ?? 'California',
    zipCode: `9${String(1000 + i)}`,
    countryId: state?.countryId ?? 1,
    countryName: 'United States',
    mobile: `(555) 555-02${String(10 + i)}`,
    landline: null,
    email: `parish${String(i + 1)}@example.org`,
    website: null,
    landmark: null,
    history: null,
    notes: null,
    mainParishId: null,
    admin: { firstName: 'Parish', lastName: `Office ${String(i + 1)}`, gender: 1, email: `office${String(i + 1)}@example.org` },
    clergy: i === 0 ? [{ userId: 204, name: 'Fr. Mark Bell', roleId: CLERGY_ROLE.associatePastor }] : [],
  }
}

let store: MockRow[] = [
  ...Array.from({ length: 8 }, (_, i) => parishRow(i)),
  { ...parishRow(8), id: 9, code: 'MIS1', name: 'St. Joseph Chapel', patron: 'St. Joseph', vicariateId: null, vicariateName: null, pastorId: null, pastorName: null, mainParishId: 1, admin: null, clergy: [] },
  { ...parishRow(9), id: 10, code: 'MIS2', name: 'Holy Cross Chapel', patron: 'Holy Cross', vicariateId: null, vicariateName: null, pastorId: null, pastorName: null, mainParishId: 2, admin: null, clergy: [] },
]

const delay = <T,>(value: T, ms = 250) => new Promise<T>((resolve) => { globalThis.setTimeout(() => { resolve(value) }, ms) })
const refuse = (status: number, message: string) => Promise.reject(new ApiError(status, message, mockAnswer(null, message, status)))
const notFound = () => refuse(404, API_MESSAGES.noRecordFound)
const parishes = () => store.filter((row) => row.mainParishId === null)
const missions = () => store.filter((row) => row.mainParishId !== null)
const nameOf = (list: { id: number; name: string }[], id: number | null | undefined) => list.find((item) => item.id === id)?.name ?? null

/** Search, sort and page like the list procedures (search on the start of the name or the Id). */
function page<T extends { name: string; code: string }>(rows: T[], query: { pageNumber: number; pageSize: number; search?: string; sortBy?: string; sortDescending?: boolean }): PagedResult<T> {
  const needle = query.search?.trim().toLowerCase()
  const found = needle ? rows.filter((row) => row.name.toLowerCase().startsWith(needle) || row.code.toLowerCase().startsWith(needle)) : [...rows]
  const key = (query.sortBy ?? 'name') as keyof T
  found.sort((a, b) => String(a[key] ?? '').localeCompare(String(b[key] ?? ''), undefined, { numeric: true }) * (query.sortDescending ? -1 : 1))
  return { items: found.slice((query.pageNumber - 1) * query.pageSize, query.pageNumber * query.pageSize), totalCount: found.length, pageNumber: query.pageNumber, pageSize: query.pageSize }
}

const parishSummary = ({ id, code, name, patron, vicariateId, vicariateName, establishedOn, pastorId, pastorName, city, mobile }: MockRow): ParishSummary => ({ id, code, name, patron, vicariateId, vicariateName, establishedOn, pastorId, pastorName, city, mobile })
const missionOf = (row: MockRow): MissionParish => ({
  id: row.id, code: row.code, name: row.name, mainParishId: row.mainParishId ?? 0, mainParishName: store.find((p) => p.id === row.mainParishId)?.name ?? '', patron: row.patron,
  establishedOn: row.establishedOn, mobile: row.mobile, startedOn: row.startedOn, addressLine1: row.addressLine1, addressLine2: row.addressLine2, city: row.city, stateId: row.stateId,
  zipCode: row.zipCode, countryId: row.countryId, landline: row.landline, email: row.email, website: row.website, history: row.history, notes: row.notes,
})
const missionSummary = ({ id, code, name, mainParishId, mainParishName, patron, establishedOn, mobile }: MissionParish): MissionParishSummary => ({ id, code, name, mainParishId, mainParishName, patron, establishedOn, mobile })
const emailTaken = (email: string, id?: number) => store.some((row) => row.id !== id && row.email === email)
const adminEmailTaken = (email: string, id?: number) => store.some((row) => row.id !== id && row.admin?.email === email)
const nextId = () => Math.max(0, ...store.map((row) => row.id)) + 1
/** Only the shared place fields of a body: nothing else (never a password) reaches the store. */
const placeOf = (input: ParishInput | MissionParishInput) => ({
  name: input.name, patron: input.patron, startedOn: input.startedOn, establishedOn: input.establishedOn, addressLine1: input.addressLine1, addressLine2: input.addressLine2,
  city: input.city, stateId: input.stateId, stateName: nameOf(MOCK_STATES, input.stateId) ?? '', zipCode: input.zipCode, countryId: input.countryId,
  countryName: nameOf(MOCK_COUNTRIES, input.countryId) ?? '', mobile: input.mobile, landline: input.landline, email: input.email, website: input.website, history: input.history, notes: input.notes,
})
const parishOf = (row: MockRow): Parish => ({
  ...parishSummary(row), startedOn: row.startedOn, addressLine1: row.addressLine1, addressLine2: row.addressLine2, stateId: row.stateId, stateName: row.stateName, zipCode: row.zipCode,
  countryId: row.countryId, countryName: row.countryName, landline: row.landline, email: row.email, website: row.website, landmark: row.landmark, history: row.history, notes: row.notes,
})

/** Whether a parish or mission parish uses the vicariate (the vicariate mock refuses its delete, as the API does). */
export const mockVicariateInUse = (vicariateId: number) => store.some((row) => row.vicariateId === vicariateId)
export const VICARIATE_IN_USE_MESSAGE = PARISH_MESSAGES.vicariateInUse

/** Fictional parishes for the prototype (`VITE_DATA_SOURCE=mock`). */
export const mockParishes = {
  list: (query: ParishQuery): Promise<ApiResponse<PagedResult<ParishSummary>>> => {
    const rows = parishes().filter((row) => !query.vicariateId || row.vicariateId === query.vicariateId)
    const result = page(rows, query)
    return delay(mockAnswer({ ...result, items: result.items.map(parishSummary) }, API_MESSAGES.dataRetrieved))
  },
  get: (id: number): Promise<ApiResponse<ParishDetail>> => {
    const row = parishes().find((p) => p.id === id)
    if (!row) return notFound()
    const missionParishes = missions().filter((m) => m.mainParishId === id).map(({ id: missionId, code, name, patron, city }) => ({ id: missionId, code, name, patron, city }))
    return delay(mockAnswer({ parish: parishOf(row), missionParishes, administrator: row.admin, clergy: row.clergy }, API_MESSAGES.dataRetrieved))
  },
  options: (): Promise<ApiResponse<ParishOptions>> => {
    const taken = new Set(store.map((row) => row.pastorId))
    return delay(mockAnswer({ isAutoCode: false, prefix: null, vicariates: VICARIATES, freePastors: PRIESTS.filter((p) => !taken.has(p.id)), clergy: PRIESTS, countries: MOCK_COUNTRIES, states: MOCK_STATES }, API_MESSAGES.dataRetrieved))
  },
  create: (input: ParishInput): Promise<ApiResponse<number>> => {
    if (input.code && store.some((row) => row.code === input.code)) return refuse(409, PARISH_MESSAGES.codeExists)
    if (emailTaken(input.email)) return refuse(409, PARISH_MESSAGES.emailExists)
    if (adminEmailTaken(input.adminEmail)) return refuse(409, PARISH_MESSAGES.adminEmailExists)
    const id = nextId()
    const clergy = [
      ...(input.associatePastorIds ?? []).map((userId) => ({ userId, name: nameOf(PRIESTS, userId) ?? '', roleId: CLERGY_ROLE.associatePastor })),
      ...(input.assistantPastorIds ?? []).map((userId) => ({ userId, name: nameOf(PRIESTS, userId) ?? '', roleId: CLERGY_ROLE.assistantPastor })),
    ]
    store = [...store, {
      ...placeOf(input), id, code: input.code ?? `PAR${String(id)}`, vicariateId: input.vicariateId, vicariateName: nameOf(VICARIATES, input.vicariateId), pastorId: input.pastorId ?? null,
      pastorName: nameOf(PRIESTS, input.pastorId), landmark: input.landmark, mainParishId: null, clergy,
      admin: { firstName: input.adminFirstName, lastName: input.adminLastName, gender: input.adminGender, email: input.adminEmail },
    }]
    return delay(mockAnswer(id, API_MESSAGES.saved, API_STATUS.created))
  },
  update: (id: number, input: ParishInput): Promise<ApiResponse<null>> => {
    const current = parishes().find((p) => p.id === id)
    if (!current) return notFound()
    if (emailTaken(input.email, id)) return refuse(409, PARISH_MESSAGES.emailExists)
    if (adminEmailTaken(input.adminEmail, id)) return refuse(409, PARISH_MESSAGES.adminEmailExists)
    store = store.map((row) => (row.id === id ? {
      ...row, ...placeOf(input), code: row.code, pastorId: row.pastorId, vicariateId: input.vicariateId, vicariateName: nameOf(VICARIATES, input.vicariateId), landmark: input.landmark,
      admin: { firstName: input.adminFirstName, lastName: input.adminLastName, gender: input.adminGender, email: input.adminEmail },
    } : row))
    return delay(mockAnswer(null, API_MESSAGES.updated))
  },
  remove: (id: number): Promise<ApiResponse<null>> => {
    if (!parishes().some((p) => p.id === id)) return notFound()
    if (missions().some((m) => m.mainParishId === id)) return refuse(409, PARISH_MESSAGES.hasMissionParishes)
    store = store.filter((row) => row.id !== id)
    return delay(mockAnswer(null, API_MESSAGES.deleted))
  },
}

/** Fictional mission parishes for the prototype (`VITE_DATA_SOURCE=mock`). */
export const mockMissionParishes = {
  list: (query: MissionParishQuery): Promise<ApiResponse<PagedResult<MissionParishSummary>>> => {
    const rows = missions().filter((row) => !query.mainParishId || row.mainParishId === query.mainParishId).map(missionOf)
    const result = page(rows, query)
    return delay(mockAnswer({ ...result, items: result.items.map(missionSummary) }, API_MESSAGES.dataRetrieved))
  },
  get: (id: number): Promise<ApiResponse<MissionParish>> => {
    const row = missions().find((m) => m.id === id)
    return row ? delay(mockAnswer(missionOf(row), API_MESSAGES.dataRetrieved)) : notFound()
  },
  options: (): Promise<ApiResponse<MissionParishOptions>> =>
    delay(mockAnswer({ isAutoCode: false, prefix: null, parishes: parishes().map((p) => ({ id: p.id, name: `${p.name} (${p.city})` })), countries: MOCK_COUNTRIES, states: MOCK_STATES }, API_MESSAGES.dataRetrieved)),
  create: (input: MissionParishInput): Promise<ApiResponse<number>> => {
    if (!parishes().some((p) => p.id === input.mainParishId)) return refuse(422, PARISH_MESSAGES.mainParishInvalid)
    if (input.code && store.some((row) => row.code === input.code)) return refuse(409, PARISH_MESSAGES.codeExists)
    if (emailTaken(input.email)) return refuse(409, PARISH_MESSAGES.emailExists)
    const id = nextId()
    store = [...store, {
      ...placeOf(input), id, code: input.code ?? `MIS${String(id)}`, vicariateId: null, vicariateName: null, pastorId: null, pastorName: null, landmark: null,
      mainParishId: input.mainParishId, admin: null, clergy: [],
    }]
    return delay(mockAnswer(id, API_MESSAGES.saved, API_STATUS.created))
  },
  update: (id: number, input: MissionParishInput): Promise<ApiResponse<null>> => {
    if (!missions().some((m) => m.id === id)) return notFound()
    if (!parishes().some((p) => p.id === input.mainParishId)) return refuse(422, PARISH_MESSAGES.mainParishInvalid)
    if (emailTaken(input.email, id)) return refuse(409, PARISH_MESSAGES.emailExists)
    store = store.map((row) => (row.id === id ? { ...row, ...placeOf(input), code: row.code, mainParishId: input.mainParishId } : row))
    return delay(mockAnswer(null, API_MESSAGES.updated))
  },
  remove: (id: number): Promise<ApiResponse<null>> => {
    if (!missions().some((m) => m.id === id)) return notFound()
    store = store.filter((row) => row.id !== id)
    return delay(mockAnswer(null, API_MESSAGES.deleted))
  },
}
