import { useMemo } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { findActiveNavPath } from '@app/components/layout/navActive'
import { Heading, Row, Stack, Text } from '@app/components/layout'
import { Badge, Tabs } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useEventBand, useEventTabSwitches } from '../hooks/useEventBand'
import { BASIC_INFO_TAB, eventEditLink, eventTabLink, toEventTabs } from '../utils/eventTabs'

export interface EventBandProps {
  /** Id of the event name (`txtBudgetEventName`). */
  id: string
  /** The event of the page. */
  eventId: number | undefined
  /** The event name the page already has; it shows at once while the dates load. */
  name: string | undefined
}

/**
 * The event header of an event page (the legacy `_EventInfo` band): the event name and, under it, when it starts and ends in its own time zone, its location and its
 * status; the tab row of the event comes first, right under the page title (the per-event menu of the legacy EMS: Event Basic Info and the pages its settings allow, all of them shown, wrapping onto more lines, the page being shown selected).
 * The dates come from `Event/GetEventById`; until they arrive, or if that call fails, only the name shows, so the page never waits for them.
 */
export function EventBand({ id, eventId, name }: EventBandProps) {
  //#region Hooks
  const band = useEventBand(eventId ?? 0)
  const switches = useEventTabSwitches(eventId ?? 0)
  const menu = useSession((state) => state.menu)
  const { pathname } = useLocation()
  const navigate = useNavigate()
  //#endregion

  //#region Functions
  const event = band.data
  const tabs = useMemo(() => (event ? toEventTabs(event, switches.data, menu) : []), [event, switches.data, menu])
  const isEditPage = /^\/events\/[^/]+\/edit$/.test(pathname)
  const active = isEditPage ? BASIC_INFO_TAB : findActiveNavPath(pathname, tabs.map((tab) => tab.key)) ?? ''
  //#endregion

  //#region Handlers
  const handleTab = (key: string) => {
    if (eventId === undefined || key === active) return
    void navigate(key === BASIC_INFO_TAB ? eventEditLink(eventId) : eventTabLink(key, eventId))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      {tabs.length > 0 && <Tabs id={`${id}Tabs`} items={tabs} value={active} onChange={handleTab} wrap />}
      <Stack gap={1}>
        <Heading id={id} level={3}>{name ?? event?.name}</Heading>
        {event && (
          <Row wrap gap={3}>
            <Text id={`${id}Schedule`} size="sm" tone="muted">{`Starts ${formatDateTime(`${event.startDate}T${event.startTime}`)}  -  Ends ${formatDateTime(`${event.endDate}T${event.endTime}`)} (${event.timeZoneId})`}</Text>
            <Text id={`${id}Location`} size="sm" tone="muted">{event.locationName}</Text>
            <Badge tone={event.isCompleted ? 'neutral' : 'info'} dot>{event.statusName}</Badge>
          </Row>
        )}
      </Stack>
    </Stack>
  )
  //#endregion
}
