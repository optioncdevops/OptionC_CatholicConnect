import { z } from 'zod'
import type { MissionParish, MissionParishInput } from '@app/types/missionParish'
import { DATES_IN_ORDER, datesInOrder, placeSchema, toPlaceInput } from '@modules/parishes/schema'

/**
 * Form rules of the mission parish screen: a preview of the API validators (`MissionParishDTOValidator`, `MissionParishUpdateDTOValidator`),
 * the place rules shared with parishes plus the parish it belongs to.
 */
export const missionParishSchema = placeSchema.extend({ mainParishId: z.string().min(1, 'Select the parish') }).refine(datesInOrder, DATES_IN_ORDER)

export type MissionParishFormValues = z.infer<typeof missionParishSchema>

const today = () => new Date().toISOString().slice(0, 10)

/** A new form starts with today's dates and, when opened from a parish, with that parish chosen. */
export const emptyMissionParish = (mainParishId = ''): MissionParishFormValues => ({
  code: '', name: '', patron: '', startedOn: today(), establishedOn: today(), addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', history: '', notes: '', mainParishId,
})

const text = (value: string | null | undefined) => value ?? ''

export const toFormValues = (m: MissionParish): MissionParishFormValues => ({
  code: m.code, name: m.name, patron: m.patron, startedOn: m.startedOn.slice(0, 10), establishedOn: m.establishedOn.slice(0, 10), addressLine1: m.addressLine1,
  addressLine2: text(m.addressLine2), city: m.city, countryId: String(m.countryId), stateId: String(m.stateId), zipCode: m.zipCode, mobile: m.mobile, landline: text(m.landline),
  email: m.email, website: text(m.website), history: text(m.history), notes: text(m.notes), mainParishId: String(m.mainParishId),
})

/** The body of an add or update call; the code is sent only on an add (an update never changes it). */
export const toInput = (v: MissionParishFormValues, isNew: boolean): MissionParishInput => ({
  ...toPlaceInput(v),
  mainParishId: Number(v.mainParishId),
  ...(isNew ? { code: v.code.trim() === '' ? null : v.code.trim() } : {}),
})
