import { formatDateMedium } from '@app/utilities/dateFormat'

/** The part of an event row that an event picker needs to write its option label. */
export interface EventPickLabelSource {
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The option label of an event picker: the name, then the start date and the phase, for example `Parish Fair - 18 Nov 2026 - Ongoing`. */
export const eventPickLabel = (event: EventPickLabelSource): string => `${event.name} - ${formatDateMedium(event.startDate)} - ${event.phase}`
