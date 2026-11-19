import type { TabItem } from '@app/components/ui'
import type { MenuEntry } from '@app/types/session'
import { idToText, toPascalCase } from '@app/utilities/valueConvert'
import type { EventBandData, EventModuleSwitches } from '../services/eventBandService'

/** The first tab of an event: the event form itself (`/events/:id/edit`). */
export const BASIC_INFO_TAB = 'basic-info'

/** `ModeOfEvent` of an online event. */
const ONLINE_EVENT = 1

/** One page of the tab row: its route, when the event shows it and, for a page that has no menu entry of its own, the title and the menu page whose right governs it. */
interface EventTabRule {
  path: string
  /** The route of the menu page whose right opens this page (default: the page itself); a role without it gets no tab. */
  feature?: string
  /** The tab title for a page with no menu entry (default: the title of the menu entry of `feature`). */
  label?: string
  shown: (event: EventBandData, switches: EventModuleSwitches) => boolean
}

/**
 * The pages behind the nine switches of Event Settings, in the order of that page, with the rule of the legacy event menu
 * (`_GetEventMenuNavaigation.cshtml`, `GetSettingsHideShow()`): a page by its switch, Donations also for a fund-raising event, Tickets by the
 * Registration Form switch (the API checks that one for the tickets), Live Streaming (no switch) for an online event that is not completed.
 * Event Settings always shows; Orders follow the Registration Form switch; Marketing and Send Invitations show for an event that is not completed.
 */
const EVENT_TAB_RULES: readonly EventTabRule[] = [
  { path: '/event-settings', shown: () => true },
  { path: '/checklist', shown: (_event, switches) => switches.checklistEnabled },
  { path: '/budgets', shown: (_event, switches) => switches.budgetEnabled },
  { path: '/donations', shown: (event, switches) => event.isFundRaising || switches.donationEnabled },
  { path: '/in-kind-gifts', shown: (_event, switches) => switches.inKindGiftsEnabled },
  { path: '/registration-form', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/tickets', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/discounts', shown: (_event, switches) => switches.discountsEnabled },
  { path: '/sponsors', shown: (_event, switches) => switches.sponsorsEnabled },
  { path: '/speakers', shown: (_event, switches) => switches.speakersEnabled },
  { path: '/photo-gallery', shown: (_event, switches) => switches.photoGalleryEnabled },
  { path: '/live-streaming', shown: (event) => event.modeOfEvent === ONLINE_EVENT && !event.isCompleted },
  // The legacy "Registrations" and "Promotions" groups: the bookings follow the Registration Form right, the promotions the Events right and the legacy hides them for a completed event.
  { path: '/orders', feature: '/registration-form', label: 'Orders', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/marketing', feature: '/events', label: 'Marketing', shown: (event) => !event.isCompleted },
  { path: '/send-invitations', feature: '/events', label: 'Send Invitations', shown: (event) => !event.isCompleted },
]

/**
 * The tabs of an event: Event Basic Info first, then one tab per page whose switch is on for the event and that the role may open (the
 * session menu holds it), in the order of Event Settings, titled as in the menu. Without the switches (still loading) only Event Basic Info.
 */
export const toEventTabs = (event: EventBandData, switches: EventModuleSwitches | undefined, menu: readonly MenuEntry[]): TabItem[] => [
  { key: BASIC_INFO_TAB, id: 'tabEventBasicInfo', label: 'Event Basic Info' },
  ...(switches
    ? EVENT_TAB_RULES.flatMap((rule) => {
      const entry = menu.find((item) => item.kind !== 0 && item.routePath === (rule.feature ?? rule.path))
      return entry && rule.shown(event, switches) ? [{ key: rule.path, id: `tabEvent${toPascalCase(rule.path)}`, label: rule.label ?? entry.title }] : []
    })
    : []),
]

/** The address of a tab page opened on the event (`/checklist?eventId=12`). */
export const eventTabLink = (path: string, eventId: number): string => `${path}?eventId=${idToText(eventId)}`

/** The address of the event form of an event. */
export const eventEditLink = (eventId: number): string => `/events/${idToText(eventId)}/edit`
