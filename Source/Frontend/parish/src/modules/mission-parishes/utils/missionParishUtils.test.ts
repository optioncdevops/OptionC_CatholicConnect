import { describe, expect, it } from 'vitest'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import type { MissionParish } from '../types/MissionParish.types'
import { MISSION_PARISH_MESSAGES, missionParishSchema } from '../validators/MissionParish.validator'
import { emptyMissionParish, missionParishIdFromState, toFormValues, toInput, toMissionParishQuery, toUpdateInput } from './missionParishUtils'

const mission: MissionParish = {
  id: 4, code: 'MP-1', name: 'St. Joseph Mission', patron: 'Joseph', establishedOn: '2005-01-01T00:00:00', city: 'Missionville', mobile: '5551234567', startedOn: '2005-01-01T00:00:00',
  addressLine1: '2 Mission Road', addressLine2: null, stateId: 33, stateName: 'New York', zipCode: '54321', countryId: 1, countryName: 'United States', landline: null,
  email: 'mission@example.org', website: null, history: null, notes: null,
}
const stateRequired = (countryId: string) => countryId === '1'

describe('missionParishIdFromState and toMissionParishQuery', () => {
  it('reads a positive id from the navigation state and nothing else', () => {
    expect(missionParishIdFromState({ id: 4 })).toBe(4)
    expect(missionParishIdFromState({ id: 0 })).toBeUndefined()
    expect(missionParishIdFromState(null)).toBeUndefined()
    expect(missionParishIdFromState({ id: '4' })).toBeUndefined()
  })

  it('builds the server query from the table state', () => {
    expect(toMissionParishQuery({ ...INITIAL_TABLE_STATE, pageIndex: 2, search: ' st ', sorting: [{ id: 'city', desc: true }] })).toEqual({ pageNumber: 3, pageSize: 10, search: 'st', sortBy: 'city', sortDescending: true })
  })
})

describe('the form values and the bodies', () => {
  it('starts a new form with the main parish country and state, and fills the edit form from the row', () => {
    expect(emptyMissionParish({ isAutoCode: true, prefix: 'MP-', mainParishCountryId: 1, mainParishStateId: 33 })).toMatchObject({ code: '', countryId: '1', stateId: '33' })
    expect(emptyMissionParish()).toMatchObject({ countryId: '', stateId: '' })
    expect(toFormValues(mission)).toMatchObject({ code: 'MP-1', startedOn: '2005-01-01', countryId: '1', stateId: '33', addressLine2: '', website: '' })
  })

  it('sends the typed code only when filled, the ids as numbers and the id on an update', () => {
    const values = toFormValues(mission)
    expect(toInput({ ...values, code: '  ' })).toMatchObject({ code: undefined, countryId: 1, stateId: 33, addressLine2: undefined })
    expect(toInput({ ...values, code: 'X1' }).code).toBe('X1')
    expect(toUpdateInput(4, values)).toMatchObject({ id: 4, name: 'St. Joseph Mission' })
    expect('code' in toUpdateInput(4, values)).toBe(false)
  })
})

describe('missionParishSchema', () => {
  it('requires the code only when the diocese does not generate it', () => {
    const values = { ...toFormValues(mission), code: '' }
    expect(missionParishSchema(false, stateRequired).safeParse(values).success).toBe(true)
    expect(missionParishSchema(true, stateRequired).safeParse(values).error?.issues.map((issue) => issue.message)).toEqual([MISSION_PARISH_MESSAGES.codeRequired])
  })

  it('refuses a missing state, a United States zip in the wrong format and a short mobile number', () => {
    const values = toFormValues(mission)
    const issues = (changes: Partial<typeof values>) => missionParishSchema(false, stateRequired).safeParse({ ...values, ...changes }).error?.issues.map((issue) => issue.message)
    expect(issues({ stateId: '' })).toEqual([MISSION_PARISH_MESSAGES.stateRequired])
    expect(issues({ zipCode: '12' })).toEqual([MISSION_PARISH_MESSAGES.zipInvalidUnitedStates])
    expect(issues({ mobile: '555-1234' })).toEqual([MISSION_PARISH_MESSAGES.mobileInvalid])
  })
})
