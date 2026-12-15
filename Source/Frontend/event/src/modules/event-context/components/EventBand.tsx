import { useEffect, useMemo, type ReactNode } from 'react'
import { CalendarDays, ClipboardCheck, ClipboardList, FileText, Images, Megaphone, Ticket, UserCheck, Users, Wallet } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { findActiveNavPath } from '@app/components/layout/navActive'
import { EventHeaderSlot, Heading, Row, Stack, Text } from '@app/components/layout'
import { FormPanel } from '@app/components/form'
import { Badge, ButtonNavbar, Icon, PrimaryCard, Tooltip, type ButtonNavbarItem } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDateTime } from '@app/utilities/dateFormat'
import { EventSummaryNote } from './EventSummaryNote'
import { useEventBand, useEventTabSwitches } from '../hooks/useEventBand'
import { useLastEvent } from '../hooks/useLastEvent'
import { BASIC_INFO_TAB, eventEditLink, eventTabLink, MERGED_TAB_ALIASES, toEventTabGroups } from '../utils/eventTabs'

/** The icon at the end of each event button, by the id of the tab (an id with no icon here gets the file icon). */
const TAB_ICONS: Record<string, ReactNode> = {
  tabEventBasicInfo: <Icon as={ClipboardList} />,
  tabEventChecklist: <Icon as={ClipboardCheck} />,
  tabEventSpeakersAndSponsors: <Icon as={Users} />,
  tabEventPhotosAndLiveStreaming: <Icon as={Images} />,
  tabEventRegistrationSetup: <Icon as={Ticket} />,
  tabEventRegistrations: <Icon as={UserCheck} />,
  tabEventPromotions: <Icon as={Megaphone} />,
  tabEventMoney: <Icon as={Wallet} />,
}

export interface EventBandProps {
  /** Id of the event name (`txtBudgetEventName`). */
  id: string
  /** The event of the page. */
  eventId: number | undefined
  /** The event name the page already has; it shows at once while the dates load. */
  name: string | undefined
  /** What sits inside the tab box, under the tabs (the form of the edit page); the other event pages leave it out. */
  children?: ReactNode
  /** Draw the children as a panel of their own under the tab card (with its own title band at the top, as the add page), not inside the tab card. */
  separateChildren?: boolean
}

/**
 * The event header of an event page (the legacy `_EventInfo` band): the event name and, under it, when it starts and ends in its own time zone, its location and its
 * status; the header comes first and the tab rows of the event follow it, so the tabs read as belonging to the event (the per-event menu of the legacy EMS: Event Basic Info and the pages its settings allow, in two short rows: the group - Setup, Registration, Promotion, Money - and the pages of the group the shown page belongs to; the group and the page are both shown selected).
 * The dates come from `Event/GetEventById`; until they arrive, or if that call fails, only the name shows, so the page never waits for them.
 */
export function EventBand({ id, eventId, name, children, separateChildren }: EventBandProps) {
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
  // A merged tab (Speakers And Sponsors, Photos And Live Streaming, Promotions, Money) is selected on every page it holds, whichever page keys it (`MERGED_TAB_ALIASES`).
  const isEditPage = /^\/events\/[^/]+\/edit$/.test(pathname)
  const active = isEditPage ? BASIC_INFO_TAB : findActiveNavPath(pathname, groups.flatMap((group) => group.pages.map((tab) => tab.key)), MERGED_TAB_ALIASES) ?? ''
  // One row: every page of every group, in the order of the groups (Event Basic Info first).
  const tabs = groups.flatMap((group) => group.pages).map((tab): ButtonNavbarItem => ({
    key: tab.key,
    id: tab.id,
    label: tab.parts ? <Tooltip text={tab.parts.join(', ')}>{tab.label}</Tooltip> : tab.label,
    icon: TAB_ICONS[tab.id ?? ''] ?? <Icon as={FileText} />,
    disabled: tab.disabled,
  }))
  //#endregion

  //#region Effects
  // The event of the page is the one the user used last, so every event picker offers it.
  useEffect(() => {
    if (eventId !== undefined && event?.name) rememberEvent(eventId, event.name)
  }, [eventId, event?.name, rememberEvent])
  //#endregion

  //#region Handlers
  const handleTab = (key: string) => {
    if (eventId === undefined || key === active) return
    void navigate(key === BASIC_INFO_TAB ? eventEditLink(eventId) : eventTabLink(key, eventId))
  }  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      {/* A page whose content sits in a panel carries the summary inside it, as a note; a page with no panel here keeps the summary card above the tabs. */}
      {!children && (
      <PrimaryCard id={`${id}Card`}>
        <Row gap={4}>
          <Icon as={CalendarDays} size="xl" />
          <Stack gap={1}>
            <Heading id={id} level={3}>{name ?? event?.name}</Heading>
            {event && (
              <Row wrap gap={3}>
                <Text id={`${id}Schedule`} size="sm" tone="muted">{`${formatDateTime(`${event.startDate}T${event.startTime}`)}  -  ${formatDateTime(`${event.endDate}T${event.endTime}`)}`}</Text>
                <Text id={`${id}Location`} size="sm" tone="muted">{event.locationName}</Text>
                <Badge tone={event.isCompleted ? 'neutral' : 'info'} dot>{event.statusName}</Badge>
              </Row>
            )}
          </Stack>
        </Row>
      </PrimaryCard>
      )}
      {/* The tab menu is the segmented strip on its own, with no outer card: all tabs fit one row on a wide screen and wrap on a narrow one. */}
      {tabs.length > 0 && <ButtonNavbar id={`${id}Tabs`} ariaLabel="Choose Event Page" items={tabs} value={active} onChange={handleTab} dense />}
      {/* The content of the tab is one page panel with the page title band at its top; the edit page's form brings its own panel (`separateChildren`); a page with no content here takes the title band under the tabs. */}
      {children ? (separateChildren ? children : <FormPanel note={eventId !== undefined ? <EventSummaryNote id={id} eventId={eventId} name={name} /> : undefined}>{children}</FormPanel>) : <EventHeaderSlot />}
    </Stack>
  )
  //#endregion
}
