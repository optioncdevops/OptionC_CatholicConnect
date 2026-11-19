import { useEffect } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** The identity of an add or edit page: the event and the record. Both are optional (an add has no record, a contact or survey has no event). */
export interface RouteIdentity {
  eventId?: number
  id?: number
}

/** The identity held by a router state or an address, as numbers; a value that is not a positive whole number is dropped. */
const identityOf = (eventId: unknown, id: unknown): RouteIdentity => ({
  eventId: toPositiveInt(typeof eventId === 'number' || typeof eventId === 'string' ? String(eventId) : undefined),
  id: toPositiveInt(typeof id === 'number' || typeof id === 'string' ? String(id) : undefined),
})

/**
 * The event and record an add or edit page works on. They come from the router state (the list opens the page with it, rule F-22) and,
 * so that a refresh keeps working, also from the address (`/edit-ticket?eventId=12&id=5`): a page opened with the state writes the same
 * values into its address (replacing the entry, keeping the state), and a page opened or refreshed with only the address reads them from there.
 */
export function useRouteIdentity(): RouteIdentity {
  const location = useLocation()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const state = location.state as { eventId?: unknown; id?: unknown } | null
  const fromState = identityOf(state?.eventId, state?.id)
  const fromAddress = identityOf(params.get('eventId'), params.get('id'))
  const hasState = fromState.eventId !== undefined || fromState.id !== undefined

  const wanted = new URLSearchParams()
  if (fromState.eventId !== undefined) wanted.set('eventId', String(fromState.eventId))
  if (fromState.id !== undefined) wanted.set('id', String(fromState.id))
  const wantedText = wanted.toString()
  const currentText = params.toString()

  useEffect(() => {
    if (wantedText !== '' && wantedText !== currentText) void navigate({ search: `?${wantedText}` }, { replace: true, state: location.state })
  }, [wantedText, currentText, navigate, location.state])

  return hasState ? fromState : fromAddress
}
