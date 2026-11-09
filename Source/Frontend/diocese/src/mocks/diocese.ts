import type { ApiResponse } from '@app/api/unwrapEnvelope'
import type { DioceseInput, DioceseOptions, DioceseProfile, LookupOption, StateOption } from '@app/types/diocese'
import { API_MESSAGES, mockAnswer } from './messages'

/** Fictional data for the prototype (`VITE_DATA_SOURCE=mock`), answered in the envelope and with the texts of the Diocese API. */
/** The fictional countries and states of every prototype form (the parish mocks reuse them). */
export const MOCK_COUNTRIES: LookupOption[] = [{ id: 1, name: 'United States' }, { id: 2, name: 'Canada' }]
export const MOCK_STATES: StateOption[] = [{ id: 5, countryId: 1, name: 'California' }, { id: 43, countryId: 1, name: 'Texas' }, { id: 60, countryId: 2, name: 'Ontario' }]

const OPTIONS: DioceseOptions = {
  bishops: [{ id: 101, name: 'Bp. Andrew Hale' }],
  priests: [{ id: 201, name: 'Fr. Daniel Ortiz' }, { id: 202, name: 'Fr. Paul Nguyen' }, { id: 203, name: 'Fr. Thomas Reed' }],
  countries: MOCK_COUNTRIES,
  states: MOCK_STATES,
}

let profile: DioceseProfile = {
  id: 1,
  code: 'DIO001',
  name: 'Diocese of Springfield',
  motto: 'Ut Unum Sint',
  bishopId: 101,
  bishopSecretaryId: 202,
  vicarGeneralId: 201,
  administratorId: null,
  startedOn: '1901-05-01T00:00:00',
  establishedOn: '1901-09-08T00:00:00',
  addressLine1: '1 Cathedral Square',
  addressLine2: null,
  city: 'Springfield',
  stateId: 5,
  zipCode: '95014',
  countryId: 1,
  email: 'office@example.org',
  mobile: '(555) 555-0101',
  phone: null,
  fax: null,
  website: 'https://example.org',
  history: 'A fictional diocese for the prototype.',
  notes: null,
}

const delay = <T,>(value: T, ms = 250) => new Promise<T>((resolve) => { globalThis.setTimeout(() => { resolve(value) }, ms) })

export const mockDiocese = {
  get: (): Promise<ApiResponse<DioceseProfile>> => delay(mockAnswer(profile, API_MESSAGES.dataRetrieved)),
  options: (): Promise<ApiResponse<DioceseOptions>> => delay(mockAnswer(OPTIONS, API_MESSAGES.dataRetrieved)),
  update: (input: DioceseInput): Promise<ApiResponse<null>> => {
    profile = { ...profile, ...input }
    return delay(mockAnswer(null, API_MESSAGES.updated))
  },
}
