import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * One self-registered participant account that has booked an event of the organization (`ParticipantDirectoryResult`). No password, encrypted or not, is ever returned.
 * `eventCount` is the number of events of this organization the participant booked.
 */
export interface ParticipantAccount {
  participantId: number
  firstName: string
  lastName: string
  email: string
  phone: string
  isEmailVerified: boolean
  isActive: boolean
  createdDate: string
  eventCount: number
}

/** The query of the list: the page, sort (`firstName`, `lastName` (default), `email`, `phone`, `isEmailVerified`, `isActive`, `createdDate`, `eventCount`) and search. */
export type ParticipantQuery = PageQuery
