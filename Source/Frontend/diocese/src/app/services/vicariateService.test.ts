import { describe, expect, it, vi } from 'vitest'
import { errorMessage } from '@app/api/unwrapEnvelope'
import type * as EnvModule from '@app/config/env'
import type { VicariateInput } from '@app/types/vicariate'
import { dioceseService } from './dioceseService'
import { vicariateService } from './vicariateService'

/** The data source defaults to the API; these cases run the services against the prototype data (`VITE_DATA_SOURCE=mock`). */
vi.mock('@app/config/env', async (importOriginal) => {
  const actual = await importOriginal<typeof EnvModule>()
  return { ...actual, env: { ...actual.env, useMockApi: true } }
})

const input: VicariateInput = { name: 'Test Vicariate', vicarId: 201, startedOn: '2010-01-01', establishedOn: '2010-02-01', mobile: '(555) 555-0199', landline: null, email: 'test.vicariate@example.org', notes: null, code: 'TST1' }

/** In mock mode the services answer with the status and the texts of the Diocese API, so a toast shows them unchanged (F-11). */
describe('vicariateService (mock mode)', () => {
  it('lists one page with the total count, searched by the start of the name', async () => {
    const result = await vicariateService.list({ pageNumber: 1, pageSize: 5, search: 'nor' })
    expect(result.data.items.map((v) => v.name)).toEqual(['North Vicariate'])
    expect(result.data.totalCount).toBe(1)
  })

  it('answers an add with 201, "Saved Successfully." and the new id', async () => {
    const result = await vicariateService.create(input)
    expect(result.statusCode).toBe(201)
    expect(result.statusMessage).toBe('Saved Successfully.')
    expect((await vicariateService.get(result.data)).data.vicarName).toBe('Fr. Daniel Ortiz')
  })

  it('refuses a duplicate name with the API text', async () => {
    await expect(vicariateService.create({ ...input, email: 'other@example.org', code: 'TST2', name: 'North Vicariate' })).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'A Vicariate With This Name Already Exists.')
  })

  it('answers an update with "Updated Successfully." and keeps the code', async () => {
    const result = await vicariateService.update(1, { ...input, name: 'North Vicariate Renamed', email: 'north2@example.org' })
    expect(result.statusMessage).toBe('Updated Successfully.')
    expect((await vicariateService.get(1)).data.code).toBe('VIC1')
  })

  it('answers a delete with "Deleted Successfully." and an unknown id with "No Record Found."', async () => {
    expect((await vicariateService.remove(5)).statusMessage).toBe('Deleted Successfully.')
    await expect(vicariateService.get(5)).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'No Record Found.')
  })

  it('refuses to delete a vicariate that parishes use, with the API text', async () => {
    await expect(vicariateService.remove(2)).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'This Vicariate Is Used By Parishes And Cannot Be Deleted.')
  })
})

describe('dioceseService (mock mode)', () => {
  it('reads the diocese and its form lists, and saves with "Updated Successfully."', async () => {
    const profile = await dioceseService.get()
    const options = await dioceseService.options()
    expect(profile.data.name).toBe('Diocese of Springfield')
    expect(options.data.states.every((state) => state.countryId > 0)).toBe(true)
    const result = await dioceseService.update({ ...profile.data, name: 'Renamed', startedOn: '1901-05-01', establishedOn: '1901-09-08', addressLine1: 'A', city: 'B', stateId: 5, zipCode: '95014', countryId: 1, email: 'a@example.org', mobile: '(555) 555-0101' })
    expect(result.statusMessage).toBe('Updated Successfully.')
    expect((await dioceseService.get()).data.name).toBe('Renamed')
  })
})
