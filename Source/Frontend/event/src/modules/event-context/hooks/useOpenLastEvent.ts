import { useEffect } from 'react'
import type { SetURLSearchParams } from 'react-router-dom'
import { useLastEvent } from './useLastEvent'

/**
 * Opens the event the user used last when a page is opened with no `?eventId=` in the address, so the "Choose An Event" card shows only
 * when there is no last event. The address is replaced, so the Back button does not return to the empty address.
 */
export function useOpenLastEvent(eventId: number | undefined, setParams: SetURLSearchParams): void {
  const { lastEvent } = useLastEvent()
  useEffect(() => {
    if (eventId === undefined && lastEvent !== undefined) setParams({ eventId: String(lastEvent.id) }, { replace: true })
  }, [eventId, lastEvent, setParams])
}
