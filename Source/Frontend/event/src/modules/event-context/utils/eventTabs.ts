import type { TabItem } from '@app/components/ui'
import type { MenuEntry } from '@app/types/session'
import { idToText, toPascalCase } from '@app/utilities/valueConvert'
import type { EventBandData, EventModuleSwitches } from '../services/eventBandService'

/** The first tab of an event: the event form itself (`/events/:id/edit`). */
export const BASIC_INFO_TAB = 'basic-info'

/** The tabs that hold two pages (owner request 2026-11-25): one tab, and one page that shows a section for each of its pages that qualifies. */
export type MergedTabKey = 'speakersSponsors' | 'photosStreams' | 'registrationSetup' | 'registrations' | 'promotions' | 'money'

/** One page inside a merged tab: its route, when the event shows it and who may open it. */
interface MergedPage {
  path: string
  /** The id of the section of this page on the merged page: the "On This Page" buttons scroll to it. */
  anchor: string
  /** The menu page whose right opens it (default: the page itself). */
  feature?: string
  /** The title when it is the only page of the tab (default: the title of its menu entry). */
  label?: string
  /** Routes of the page's own add / edit screens, which keep the tab selected. */
  related?: readonly string[]
  shown: (event: EventBandData, switches: EventModuleSwitches) => boolean
}

/**
 * The merged tabs: Speakers And Sponsors, Photos And Live Streaming, Registration Setup, Registrations, Promotions (Promotion Links and Send Invitations) and Money (Budgets, Donations, In-Kind Gifts). The tab is keyed by the route of its first page that qualifies; when
 * only one page qualifies the tab keeps that page's own title.
 */
export const MERGED_TABS: Readonly<Record<MergedTabKey, { id: string; label: string; pages: readonly MergedPage[] }>> = {
  speakersSponsors: {
    id: 'tabEventSpeakersAndSponsors',
    label: 'Speakers & Sponsors',
    pages: [
      { path: '/speakers', anchor: 'sectionSpeakers', related: ['/add-speaker', '/edit-speaker'], shown: (_event, switches) => switches.speakersEnabled },
      { path: '/sponsors', anchor: 'sectionSponsors', related: ['/add-sponsor', '/edit-sponsor'], shown: (_event, switches) => switches.sponsorsEnabled },
    ],
  },
  // Live Streaming has no switch and no right of its own (script 671 (former 656)): it is for an online event that is not completed (the legacy rule) and the Photo Gallery right governs it.
  photosStreams: {
    id: 'tabEventPhotosAndLiveStreaming',
    label: 'Photos & Live Streaming',
    pages: [
      { path: '/photo-gallery', anchor: 'sectionPhotoGallery', shown: (_event, switches) => switches.photoGalleryEnabled },
      { path: '/live-streaming', anchor: 'sectionLiveStreams', feature: '/photo-gallery', label: 'Live Streaming', related: ['/add-live-stream', '/edit-live-stream'], shown: (event) => event.modeOfEvent === ONLINE_EVENT && !event.isCompleted },
    ],
  },
  // Tickets follow the Registration Form switch (the API checks that one for the tickets).
  registrationSetup: {
    id: 'tabEventRegistrationSetup',
    label: 'Registration Setup',
    pages: [
      { path: '/registration-form', anchor: 'sectionRegistrationPanel', shown: (_event, switches) => switches.registrationFormEnabled },
      { path: '/tickets', anchor: 'sectionTickets', related: ['/add-ticket', '/edit-ticket'], shown: (_event, switches) => switches.registrationFormEnabled },
      { path: '/discounts', anchor: 'sectionDiscounts', related: ['/add-discount', '/edit-discount'], shown: (_event, switches) => switches.discountsEnabled },
    ],
  },
  // The legacy "Registrations" group: the bookings follow the Registration Form right and switch; the attendees, the check-in and the badges are pages of every event.
  registrations: {
    id: 'tabEventRegistrations',
    label: 'Registrations',
    pages: [
      { path: '/orders', anchor: 'sectionOrders', feature: '/registration-form', label: 'Orders', shown: (_event, switches) => switches.registrationFormEnabled },
      { path: '/attendees', anchor: 'sectionAttendees', related: ['/add-attendee', '/edit-attendee', '/import-attendees'], shown: () => true },
      { path: '/check-in', anchor: 'sectionCheckIn', shown: () => true },
      { path: '/badges', anchor: 'sectionBadges', related: ['/badge-templates', '/add-badge-template'], shown: () => true },
    ],
  },
  // The legacy "Promotions" group: the promotions follow the Events right and the legacy hides them for a completed event.
  promotions: {
    id: 'tabEventPromotions',
    label: 'Promotions',
    pages: [
      { path: '/marketing', anchor: 'sectionPromotionLinks', feature: '/events', label: 'Promotion Links', shown: (event) => !event.isCompleted },
      { path: '/send-invitations', anchor: 'sectionInvitations', feature: '/events', label: 'Send Invitations', shown: (event) => !event.isCompleted },
    ],
  },
  money: {
    id: 'tabEventMoney',
    label: 'Money',
    pages: [
      { path: '/budgets', anchor: 'sectionBudgets', related: ['/add-budget', '/edit-budget'], shown: (_event, switches) => switches.budgetEnabled },
      { path: '/donations', anchor: 'sectionDonations', shown: (event, switches) => event.isFundRaising || switches.donationEnabled },
      { path: '/in-kind-gifts', anchor: 'sectionInKindGifts', shown: (_event, switches) => switches.inKindGiftsEnabled },
    ],
  },
}

/** The pages of a merged tab that the event shows (switch on) and the role may open (the session menu holds the page): the sections of its page. Empty without the switches (still loading). */
export const toMergedTabPages = (key: MergedTabKey, event: EventBandData | undefined, switches: EventModuleSwitches | undefined, menu: readonly MenuEntry[]): TabItem[] => {
  if (!event || !switches) return []
  return MERGED_TABS[key].pages.flatMap((page) => {
    const entry = menu.find((item) => item.kind !== 0 && item.routePath === (page.feature ?? page.path))
    return entry && page.shown(event, switches) ? [{ key: page.path, id: `tabEvent${toPascalCase(page.path)}`, label: page.label ?? entry.title }] : []
  })
}

/** The id of the section that a page of a merged tab has on the merged page (`sectionSpeakers`), or `''` for a path that is in no merged tab. */
export const mergedAnchorOf = (path: string): string => Object.values(MERGED_TABS).flatMap((tab) => tab.pages).find((page) => page.path === path)?.anchor ?? ''

/** The routes that keep a merged tab selected although the tab is keyed by another page: the key is a page, the value the other pages of its tab and their add / edit routes (`findActiveNavPath`). */
export const MERGED_TAB_ALIASES: Readonly<Record<string, readonly string[]>> = Object.fromEntries(
  Object.values(MERGED_TABS).flatMap((tab) => tab.pages.map((page) => [page.path, tab.pages.filter((other) => other.path !== page.path).flatMap((other) => [other.path, ...(other.related ?? [])])] as const)),
)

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
  /** Set on the rule that holds the place of a merged tab (`MERGED_TABS`); `toEventTabGroups` builds the tab and `path` is only a name. */
  merged?: MergedTabKey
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
 * The switches themselves are on the event form (Event Settings section), so there is no Event Settings tab; Orders follow the Registration Form switch; Promotion Links and Send Invitations show for an event that is not completed.
 */
const EVENT_TAB_RULES: readonly EventTabRule[] = [
  { path: '/checklist', group: 'setup', shown: (_event, switches) => switches.checklistEnabled },
  // Speakers and Sponsors are one tab (owner request 2026-11-25): this rule only holds its place in the row.
  { path: 'speakers-and-sponsors', merged: 'speakersSponsors', group: 'setup', shown: () => true },
  // Photo Gallery and Live Streaming are one tab (owner request 2026-11-25, `MERGED_TABS.photosStreams`).
  { path: 'photos-and-live-streaming', merged: 'photosStreams', group: 'setup', shown: () => true },
  // Registration Form, Tickets and Discounts are one tab, Registration Setup; Orders, Attendees, Check-In and Badges are one tab, Registrations (owner request 2026-11-25, `MERGED_TABS`).
  { path: 'registration-setup', merged: 'registrationSetup', group: 'registration', shown: () => true },
  { path: 'registrations', merged: 'registrations', group: 'registration', shown: () => true },
  // Promotion Links and Send Invitations are one tab (owner request 2026-11-25, `MERGED_TABS.promotions`).
  { path: 'promotions', merged: 'promotions', group: 'promotion', shown: () => true },
  // Budgets, Donations and In-Kind Gifts are one tab, Money (owner request 2026-11-25, `MERGED_TABS.money`).
  { path: 'money', merged: 'money', group: 'money', shown: () => true },
]

/** A tab of the event bar; a merged tab that holds two or more pages lists their titles in `parts`, which the bar shows under the tab title. */
export interface EventTabPage extends TabItem {
  parts?: readonly string[]
}

/** One group of the tab row: its own tab and the page tabs inside it. */
export interface EventTabGroup {
  key: EventTabGroupKey
  tab: TabItem<EventTabGroupKey>
  pages: EventTabPage[]
}

/**
 * The groups of an event's tab row: Setup (with Event Basic Info first), Registration, Promotion and Money, each holding one tab per page whose
 * switch is on for the event and that the role may open (the session menu holds it), titled as in the menu. A group with no page is left out.
 * Without the switches (still loading) only Event Basic Info.
 */
export const toEventTabGroups = (event: EventBandData, switches: EventModuleSwitches | undefined, menu: readonly MenuEntry[]): EventTabGroup[] => {
  const basic: TabItem = { key: BASIC_INFO_TAB, id: 'tabEventBasicInfo', label: 'Event Basic Info' }
  return EVENT_TAB_GROUPS.flatMap((group) => {
    const pages: EventTabPage[] = group.key === 'setup' ? [basic] : []
    if (switches) {
      for (const rule of EVENT_TAB_RULES.filter((item) => item.group === group.key)) {
        if (rule.merged) {
          const inside = toMergedTabPages(rule.merged, event, switches, menu)
          const first = inside[0]
          if (first) pages.push({ key: first.key, id: MERGED_TABS[rule.merged].id, label: inside.length > 1 ? MERGED_TABS[rule.merged].label : first.label, parts: inside.length > 1 ? inside.map((tab) => String(tab.label)) : undefined })
          continue
        }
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
