import { useState } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { Bell, HandHeart, Mail, MessageSquarePlus, MessageSquareText, Pencil, Settings, BookOpenText } from '@app/components/icons/fontAwesome'
import { PageHeader, Row, Stack } from '@app/components/layout'
import { PanelBody, StatStrip, TabbedPanel } from '@app/components/portal'
import { Button, Icon } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useConversations, useNewsletterSubscriptions, useNotificationSummary, usePastorPostSummary, usePrayers } from '../hooks/useCommunicationCenter'
import type { CommunicationCenterRouteState, CommunicationTab, MessageRecipientPreset } from '../types/CommunicationCenter.types'
import { COMMUNICATION_PAGE_SIZE, COMMUNICATION_TABS, tabFromPath, tabLabel, tabPath } from '../utils/communicationCenterUtils'
import AlertsTab from './partials/AlertsTab'
import MessagesTab from './partials/MessagesTab'
import NewslettersTab from './partials/NewslettersTab'
import NotificationsTab from './partials/NotificationsTab'
import PastorBulletinTab from './partials/PastorBulletinTab'
import { PrayerRequestModal } from './partials/PrayerRequestModal'
import PrayerRequestsTab from './partials/PrayerRequestsTab'

const PAGE_TITLE = 'Communication Center'

/** The icon of each tab. */
const TAB_ICONS: Record<CommunicationTab, typeof Bell> = {
  messages: MessageSquareText, notifications: Bell, alerts: Settings, pastor: Mail, prayer: HandHeart, newsletters: BookOpenText,
}

/** The first page of a list, for the counts of the stat tiles. */
/** The figures of the glance card, each opening the tab its count belongs to. */
const GLANCE: readonly { id: string; label: string; tab: CommunicationTab; icon: typeof Bell }[] = [
  { id: 'cardUnreadMessages', label: 'Unread Messages', tab: 'messages', icon: MessageSquarePlus },
  { id: 'cardNewNotifications', label: 'New Notifications', tab: 'notifications', icon: Bell },
  { id: 'cardPastorPosts', label: 'New From The Pastor', tab: 'pastor', icon: Mail },
  { id: 'cardNewsletterSubscriptions', label: 'Newsletter Subscriptions', tab: 'newsletters', icon: BookOpenText },
  { id: 'cardPrayerWall', label: 'On The Prayer Wall', tab: 'prayer', icon: HandHeart },
]

const FIRST_PAGE = { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE }

/**
 * Communication Center (Parish API `CommunicationCenterController` and `NotificationController`, 2026-12-09): the conversations with the parish office, the
 * notifications, the SMS, email and notification preferences with the news categories, prayer requests and the prayer wall, and newsletter subscriptions, and the
 * pastor letters and parish bulletins (script 861), for a member, a staff member or an admin. Opened from the Community Directory with `state.messageTo`, it
 * starts on New Message addressed to that person (the API checks that the person may receive it).
 */
export default function CommunicationCenterPage() {
  //#region Hooks
  const routeState = useLocation().state as CommunicationCenterRouteState | null
  const conversations = useConversations(FIRST_PAGE)
  const summary = useNotificationSummary()
  const wall = usePrayers('GetPrayerWall', FIRST_PAGE)
  const newsletters = useNewsletterSubscriptions()
  const pastorPosts = usePastorPostSummary()
  //#endregion

  //#region States
  // The tab is the last segment of the address (`/communication-center/prayer-requests`), so a reload or a link opens the same tab.
  const { tab: tabSegment } = useParams<{ tab?: string }>()
  const navigate = useNavigate()
  const tab = tabFromPath(tabSegment)
  const setTab = (next: CommunicationTab) => { if (next !== tab) void navigate(tabPath(next)) }
  const [preset, setPreset] = useState<MessageRecipientPreset | null>(routeState?.messageTo ?? null)
  const [composeOpen, setComposeOpen] = useState(preset !== null)
  const [prayerOpen, setPrayerOpen] = useState(false)
  const unreadMessages = conversations.data?.items.reduce((sum, c) => sum + c.unreadCount, 0) ?? 0
  const unreadNotifications = summary.data?.unreadCount ?? 0
  const subscribed = newsletters.data?.filter((n) => n.isSubscribed).length ?? 0
  //#endregion

  //#region Handlers
  const openCompose = () => { setPreset(null); setTab('messages'); setComposeOpen(true) }

  /** The inbox opens or closes New Message: the person chosen in the directory is used once, then New Message is addressed as usual. */
  const changeCompose = (open: boolean) => { setPreset(null); setComposeOpen(open) }
  //#endregion

  //#region Render
  const tabCount: Partial<Record<CommunicationTab, number>> = { messages: unreadMessages, notifications: unreadNotifications }
  const counts: Record<CommunicationTab, number> = { messages: unreadMessages, notifications: unreadNotifications, alerts: 0, pastor: pastorPosts.data?.newCount ?? 0, prayer: wall.data?.totalCount ?? 0, newsletters: subscribed }

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={(
          <Row gap={2}>
            <Button id="btnPrayerRequest" variant="outline" startIcon={<Icon as={HandHeart} />} onClick={() => { setPrayerOpen(true) }}>Prayer Request</Button>
            {tab !== 'messages' && <Button id="btnNewMessage" startIcon={<Icon as={Pencil} />} onClick={openCompose}>New Message</Button>}
          </Row>
        )}
      />
      <SectionPanel>
        <PanelBody>
          <Stack gap={4}>
            <StatStrip id="stripCommunication" activeId={GLANCE.find((item) => item.tab === tab)?.id} items={GLANCE.map((item) => ({ id: item.id, label: item.label, value: intToText(counts[item.tab]), zero: counts[item.tab] === 0, icon: <Icon as={item.icon} />, onSelect: () => { setTab(item.tab) } }))} />
            <TabbedPanel
              id="navCommunicationCenter"
              value={tab}
              onChange={setTab}
              items={COMMUNICATION_TABS.map((item) => ({ key: item.key, id: `tab${item.key.charAt(0).toUpperCase()}${item.key.slice(1)}`, label: tabLabel(item.label, tabCount[item.key]), icon: <Icon as={TAB_ICONS[item.key]} /> }))}
            >
              {tab === 'messages' && <MessagesTab pageTitle={PAGE_TITLE} composeOpen={composeOpen} preset={preset} onComposeChange={changeCompose} />}
              {tab === 'notifications' && <NotificationsTab pageTitle={PAGE_TITLE} />}
              {tab === 'alerts' && <AlertsTab pageTitle={PAGE_TITLE} />}
              {tab === 'pastor' && <PastorBulletinTab pageTitle={PAGE_TITLE} onReply={openCompose} />}
              {tab === 'prayer' && <PrayerRequestsTab pageTitle={PAGE_TITLE} />}
              {tab === 'newsletters' && <NewslettersTab pageTitle={PAGE_TITLE} />}
            </TabbedPanel>
          </Stack>
        </PanelBody>
      </SectionPanel>
      <PrayerRequestModal open={prayerOpen} pageTitle={PAGE_TITLE} onClose={() => { setPrayerOpen(false) }} />
    </Stack>
  )
  //#endregion
}
