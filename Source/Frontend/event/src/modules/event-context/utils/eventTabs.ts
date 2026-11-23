import type { TabItem } from '@app/components/ui'
import type { MenuEntry } from '@app/types/session'
import { idToText, toPascalCase } from '@app/utilities/valueConvert'
import type { EventBandData, EventModuleSwitches } from '../services/eventBandService'

/** The first tab of an event: the event form itself (`/events/:id/edit`). */
export const BASIC_INFO_TAB = 'basic-info'

/** `ModeOfEvent` of an online event. */
const ONLINE_EVENT = 1

/** The four groups of the event tabs: the tab row is two short rows (the groups, then the pages of the active group) instead of one row of fifteen that wraps. */
export type EventTabGroupKey = 'setup' | 'registration' | 'promotion' | 'money'

/** The groups in the order they show, with their titles. */
const EVENT_TAB_GROUPS: readonly { key: EventTabGroupKey; label: string }[] = [
  { key: 'setup', label: 'Setup' },
  { key: 'registration', label: 'Registration' },
  { key: 'promotion', label: 'Promotion' },
  { key: 'money', label: 'Money' },
]

/** One page of the tab row: its route, when the event shows it and, for a page that has no menu entry of its own, the title and the menu page whose right governs it. */
interface EventTabRule {
  path: string
  /** The group the tab belongs to. */
  group: EventTabGroupKey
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
 * Event Settings always shows; Orders follow the Registration Form switch; Promotion Links and Send Invitations show for an event that is not completed.
 */
const EVENT_TAB_RULES: readonly EventTabRule[] = [
  { path: '/event-settings', group: 'setup', shown: () => true },
  { path: '/checklist', group: 'setup', shown: (_event, switches) => switches.checklistEnabled },
  { path: '/speakers', group: 'setup', shown: (_event, switches) => switches.speakersEnabled },
  { path: '/sponsors', group: 'setup', shown: (_event, switches) => switches.sponsorsEnabled },
  { path: '/photo-gallery', group: 'setup', shown: (_event, switches) => switches.photoGalleryEnabled },
  { path: '/live-streaming', group: 'setup', shown: (event) => event.modeOfEvent === ONLINE_EVENT && !event.isCompleted },
  { path: '/registration-form', group: 'registration', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/tickets', group: 'registration', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/discounts', group: 'registration', shown: (_event, switches) => switches.discountsEnabled },
  // The legacy "Registrations" group: the bookings follow the Registration Form right and switch; the attendees, the check-in and the badges are pages of every event.
  { path: '/orders', group: 'registration', feature: '/registration-form', label: 'Orders', shown: (_event, switches) => switches.registrationFormEnabled },
  { path: '/attendees', group: 'registration', shown: () => true },
  { path: '/check-in', group: 'registration', shown: () => true },
  { path: '/badges', group: 'registration', shown: () => true },
  // The legacy "Promotions" group: the promotions follow the Events right and the legacy hides them for a completed event.
  { path: '/marketing', group: 'promotion', feature: '/events', label: 'Promotion Links', shown: (event) => !event.isCompleted },
  { path: '/send-invitations', group: 'promotion', feature: '/events', label: 'Send Invitations', shown: (event) => !event.isCompleted },
  { path: '/budgets', group: 'money', shown: (_event, switches) => switches.budgetEnabled },
  { path: '/donations', group: 'money', shown: (event, switches) => event.isFundRaising || switches.donationEnabled },
  { path: '/in-kind-gifts', group: 'money', shown: (_event, switches) => switches.inKindGiftsEnabled },
]

/** One group of the tab row: its own tab and the page tabs inside it. */
export interface EventTabGroup {
  key: EventTabGroupKey
  tab: TabItem<EventTabGroupKey>
  pages: TabItem[]
}

/**
 * The groups of an event's tab row: Setup (with Event Basic Info first), Registration, Promotion and Money, each holding one tab per page whose
 * switch is on for the event and that the role may open (the session menu holds it), titled as in the menu. A group with no page is left out.
 * Without the switches (still loading) only Event Basic Info.
 */
export const toEventTabGroups = (event: EventBandData, switches: EventModuleSwitches | undefined, menu: readonly MenuEntry[]): EventTabGroup[] => {
  const basic: TabItem = { key: BASIC_INFO_TAB, id: 'tabEventBasicInfo', label: 'Event Basic Info' }
  return EVENT_TAB_GROUPS.flatMap((group) => {
    const pages: TabItem[] = group.key === 'setup' ? [basic] : []
    if (switches) {
      for (const rule of EVENT_TAB_RULES.filter((item) => item.group === group.key)) {
        const entry = menu.find((item) => item.kind !== 0 && item.routePath === (rule.feature ?? rule.path))
        if (entry && rule.shown(event, switches)) pages.push({ key: rule.path, id: `tabEvent${toPascalCase(rule.path)}`, label: rule.label ?? entry.title })
      }
    }
    return pages.length > 0 ? [{ key: group.key, tab: { key: group.key, id: `tabEventGroup${toPascalCase(group.key)}`, label: group.label }, pages }] : []
  })
}

/** The address of a tab page opened on the event (`/checklist?eventId=12`). */
export const eventTabLink = (path: string, eventId: number): string => `${path}?eventId=${idToText(eventId)}`

/** The address of the event form of an event. */
export const eventEditLink = (eventId: number): string => `/events/${idToText(eventId)}/edit`
