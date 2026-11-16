import { describe, expect, it, vi } from 'vitest'
import { errorMessage } from '@app/api/unwrapEnvelope'
import type * as EnvModule from '@app/config/env'
import type { MissionParishInput } from '@app/types/missionParish'
import type { ParishInput } from '@app/types/parish'
import { missionParishService } from './missionParishService'
import { parishService } from './parishService'

/** The data source defaults to the API; these cases run the services against the prototype data (`VITE_DATA_SOURCE=mock`). */
vi.mock('@app/config/env', async (importOriginal) => {
  const actual = await importOriginal<typeof EnvModule>()
  return { ...actual, env: { ...actual.env, useMockApi: true } }
})

const place = {
  patron: 'St. Clare', startedOn: '1990-01-01', establishedOn: '1990-06-01', addressLine1: '1 Test Road', addressLine2: null, city: 'Testville', stateId: 5,
  zipCode: '90001', countryId: 1, mobile: '(555) 555-0300', landline: null, website: null, history: null, notes: null,
}
const parish: ParishInput = {
  ...place, name: 'St. Clare Parish', email: 'stclare@example.org', code: 'TSTP1', vicariateId: 1, landmark: null, adminFirstName: 'Clara', adminLastName: 'Office',
  adminGender: 1, adminEmail: 'office.stclare@example.org', adminPassword: 'Adm1n!Password', adminConfirmPassword: 'Adm1n!Password', pastorId: 205, associatePastorIds: [204], assistantPastorIds: [],
}
const mission: MissionParishInput = { ...place, name: 'St. Clare Chapel', email: 'chapel.stclare@example.org', code: 'TSTM1', mainParishId: 3 }

/** In mock mode the services answer with the status and the texts of the Diocese API, so a toast shows them unchanged (F-11). */
describe('parishService (mock mode)', () => {
  it('lists one page of parishes only (no mission parishes), filtered by vicariate', async () => {
    const result = await parishService.list({ pageNumber: 1, pageSize: 50, vicariateId: 1 })
    expect(result.data.items.length).toBeGreaterThan(0)
    expect(result.data.items.every((p) => p.vicariateId === 1)).toBe(true)
    expect(result.data.items.some((p) => p.name.endsWith('Chapel'))).toBe(false)
  })

  it('reads one parish with its mission parishes, administrator and clergy, and no password', async () => {
    const result = await parishService.get(1)
    expect(result.data.missionParishes.map((m) => m.name)).toEqual(['St. Joseph Chapel'])
    expect(result.data.administrator?.email).toBe('office1@example.org')
    expect(result.data.clergy.map((c) => c.roleId)).toEqual([11])
    expect(JSON.stringify(result.data).toLowerCase()).not.toContain('password')
  })

  it('offers only pastors without a parish as the pastor of a new parish', async () => {
    const { data } = await parishService.options()
    expect(data.freePastors.map((p) => p.id)).not.toContain(201)
    expect(data.clergy.map((p) => p.id)).toContain(201)
  })

  it('answers an add with 201 and "Saved Successfully.", and never stores the password', async () => {
    const result = await parishService.create(parish)
    expect(result.statusCode).toBe(201)
    expect(result.statusMessage).toBe('Saved Successfully.')
    const detail = await parishService.get(result.data)
    expect(detail.data.parish.pastorName).toBe('Fr. Luke Hart')
    expect(JSON.stringify(detail.data)).not.toContain('Adm1n!Password')
  })

  it('refuses a duplicate login e-mail with the API text', async () => {
    await expect(parishService.create({ ...parish, code: 'TSTP2', email: 'other@example.org' })).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'An Account With This Login Email Already Exists.')
  })

  it('answers an update with "Updated Successfully." and keeps the code', async () => {
    const result = await parishService.update(2, { ...parish, name: 'Renamed Parish', email: 'parish2@example.org', adminEmail: 'office2@example.org', adminPassword: null, adminConfirmPassword: null })
    expect(result.statusMessage).toBe('Updated Successfully.')
    expect((await parishService.get(2)).data.parish.code).toBe('PAR2')
  })

  it('refuses to delete a parish that has mission parishes', async () => {
    await expect(parishService.remove(1)).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'This Parish Has Mission Parishes And Cannot Be Deleted.')
  })
})

describe('missionParishService (mock mode)', () => {
  it('lists the mission parishes of one parish with the parish name', async () => {
    const result = await missionParishService.list({ pageNumber: 1, pageSize: 10, mainParishId: 2 })
    expect(result.data.items.map((m) => [m.name, m.mainParishId])).toEqual([['Holy Cross Chapel', 2]])
  })

  it('offers the parishes as "Name (City)"', async () => {
    const { data } = await missionParishService.options()
    expect(data.parishes.every((p) => /\(.+\)$/.test(p.name))).toBe(true)
  })

  it('adds, updates and deletes with the API texts', async () => {
    const added = await missionParishService.create(mission)
    expect(added.statusMessage).toBe('Saved Successfully.')
    expect((await missionParishService.update(added.data, { ...mission, name: 'Renamed Chapel' })).statusMessage).toBe('Updated Successfully.')
    expect((await missionParishService.get(added.data)).data.code).toBe('TSTM1')
    expect((await missionParishService.remove(added.data)).statusMessage).toBe('Deleted Successfully.')
  })

  it('refuses an unknown parish with 422 and the API text', async () => {
    await expect(missionParishService.create({ ...mission, code: 'TSTM2', email: 'x@example.org', mainParishId: 999 })).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'The Selected Parish Is Not Valid For This Diocese.')
  })
})
