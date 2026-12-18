import { isoDateInZone, isoTimeInZone, parseUtcInstant } from '@app/utilities/timeZone'
import type { ParishClock } from '../types/Dashboard.types'

/** This moment as the parish sees it: the calendar day (`yyyy-MM-dd`) and the time (`HH:mm`). */
export interface ParishMoment {
  today: string
  now: string
}

/**
 * This moment in the parish's time zone: the server's time plus the time since its answer arrived (`receivedAt`, the query's `dataUpdatedAt`), so a wrong device clock or a device in another zone does
 * not change the day. Until the server has answered, and when it cannot, the clock of the device is used.
 */
export const parishMoment = (clock: ParishClock | undefined, receivedAt: number): ParishMoment => {
  const server = parseUtcInstant(clock?.utcNow)
  const instant = server === null ? new Date() : new Date(server.getTime() + Math.max(0, Date.now() - receivedAt))
  const utc = instant.toISOString()
  return { today: isoDateInZone(utc, clock?.timeZoneId), now: isoTimeInZone(utc, clock?.timeZoneId) }
}
