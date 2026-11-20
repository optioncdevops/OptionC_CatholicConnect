import { useEffect, useMemo } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { findActiveNavPath } from '@app/components/layout/navActive'
import { Heading, Row, Stack, Text } from '@app/components/layout'
import { Badge, Tabs } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useEventBand, useEventTabSwitches } from '../hooks/useEventBand'
import { useLastEvent } from '../hooks/useLastEvent'
import { BASIC_INFO_TAB, eventEditLink, eventTabLink, toEventTabGroups } from '../utils/eventTabs'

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
 * status; the header comes first and the tab rows of the event follow it, so the tabs read as belonging to the event (the per-event menu of the legacy EMS: Event Basic Info and the pages its settings allow, in two short rows: the group - Setup, Registration, Promotion, Money - and the pages of the group the shown page belongs to; the group and the page are both shown selected).
 * The dates come from `Event/GetEventById`; until they arrive, or if that call fails, only the name shows, so the page never waits for them.
 */
export function EventBand({ id, eventId, name }: EventBandProps) {
  //#region Hooks
  const band = useEventBand(eventId ?? 0)
  const switches = useEventTabSwitches(eventId ?? 0)
  const menu = useSession((state) => state.menu)
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const { rememberEvent } = useLastEvent()
  //#endregion

  //#region Functions
  const event = band.data
  // The tab rows wait for the module switches too: built before they arrive they would show only Setup and flash into the full bar.
  const groups = useMemo(() => (event && !switches.isPending ? toEventTabGroups(event, switches.data, menu) : []), [event, switches.isPending, switches.data, menu])
  const isEditPage = /^\/events\/[^/]+\/edit$/.test(pathname)
  const active = isEditPage ? BASIC_INFO_TAB : findActiveNavPath(pathname, groups.flatMap((group) => group.pages.map((tab) => tab.key))) ?? ''
  const activeGroup = groups.find((group) => group.pages.some((tab) => tab.key === active)) ?? groups[0]
  //#endregion

  //#region Effects
  // The event of the page is the one the user used last, so every event picker offers it.
  useEffect(() => {
    if (eventId !== undefined && event?.name) rememberEvent(eventId, event.name)
  }, [eventId, event?.name, rememberEvent])
  //#endregion

  //#region Handlers
  const handleGroup = (key: string) => {
    const first = groups.find((item) => item.key === key)?.pages[0]
    if (first) handleTab(first.key)
  }

  const handleTab = (key: string) => {
    if (eventId === undefined || key === active) return
    void navigate(key === BASIC_INFO_TAB ? eventEditLink(eventId) : eventTabLink(key, eventId))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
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
      {activeGroup && (
        <Stack gap={1}>
          <Tabs id={`${id}GroupTabs`} items={groups.map((group) => group.tab)} value={activeGroup.key} onChange={handleGroup} />
          <Tabs id={`${id}Tabs`} items={activeGroup.pages} value={active} onChange={handleTab} />
        </Stack>
      )}
    </Stack>
  )
  //#endregion
}
