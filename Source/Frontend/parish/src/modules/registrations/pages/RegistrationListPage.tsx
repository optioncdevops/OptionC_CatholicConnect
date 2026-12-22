import { useState } from 'react'
import { PageHeader, Stack } from '@app/components/layout'
import { PanelBody, StatStrip, TabbedPanel } from '@app/components/portal'
import { SectionPanel } from '@app/components/workspace'
import { Cross, Droplet, HandHeart, House, UserRound } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { PrayerRequestsTab } from '@modules/communication/prayer-requests/pages/partials/PrayerRequestsTab'
import { PRAYER_STATUS } from '@modules/communication/prayer-requests/utils/prayerRequestUtils'
import { useRegistrationQueues } from '../hooks/useRegistrationQueues'
import { RegistrationLinkCard } from './partials/RegistrationLinkCard'
import { RegistrationsTable } from './partials/RegistrationsTable'
import { SacramentApplicationsTable } from './partials/SacramentApplicationsTable'
import { SacramentRequestsTable } from './partials/SacramentRequestsTable'

const PAGE_TITLE = 'Registrations'

/** The tabs of the page (legacy order, then the Sacrament Applications of the Member Portal, script 902, and the Prayer Requests). */
type RegistrationTab = 'families' | 'members' | 'sacraments' | 'applications' | 'prayer'

/** The tabs, each with the figure that stands for it above them. */
const QUEUES = [
  { key: 'families', tabId: 'tabFamilyRequests', label: 'Family Requests', cardId: 'cardPendingFamilies', cardLabel: 'Pending Families', icon: House },
  { key: 'members', tabId: 'tabMemberRequests', label: 'Member Requests', cardId: 'cardPendingMembers', cardLabel: 'Pending Members', icon: UserRound },
  { key: 'sacraments', tabId: 'tabSacramentalRequests', label: 'Sacramental Requests', cardId: 'cardPendingSacraments', cardLabel: 'Pending Sacramental', icon: Droplet },
  { key: 'applications', tabId: 'tabSacramentApplications', label: 'Sacrament Applications', cardId: 'cardPendingApplications', cardLabel: 'Pending Applications', icon: Cross },
  { key: 'prayer', tabId: 'tabPrayerRequests', label: 'Prayer Requests', cardId: 'cardPendingPrayers', cardLabel: 'Pending Prayers', icon: HandHeart },
] as const satisfies readonly { key: RegistrationTab; tabId: string; label: string; cardId: string; cardLabel: string; icon: unknown }[]

/**
 * Registrations (legacy `registers`, "New Registrations", feature 3): the public registration link with its Enable Registration Link switch (saved on
 * every toggle; it was on General Settings until 2026-12-11), the Family Requests and Member Requests of the online
 * registration with their approval and rejection, the Sacramental Requests, the Sacrament Applications of the Heads of Family (script 902) and, for a
 * role with a right on Prayer Requests, the Prayer Requests moderation. A row of figures above the tabs counts what waits in each queue and opens it; every
 * queue starts on what is waiting. A Read Only role sees the grids and the switch without the decisions or a change.
 */
export default function RegistrationListPage() {
  //#region Hooks
  const access = useFeatureAccess('/registrations')
  const prayer = useFeatureAccess('/prayer-requests')
  const waiting = useRegistrationQueues(prayer.canRead)
  //#endregion

  //#region States
  const [tab, setTab] = useState<RegistrationTab>('families')
  //#endregion

  //#region Render
  const queues = QUEUES.filter((queue) => queue.key !== 'prayer' || prayer.canRead)
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SectionPanel>
        <PanelBody>
          <Stack gap={4}>
          <RegistrationLinkCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
          <StatStrip
            id="secRegistrationQueues"
            activeId={queues.find((queue) => queue.key === tab)?.cardId}
            items={queues.map((queue) => {
              const count = waiting[queue.key]
              return { id: queue.cardId, label: queue.cardLabel, value: count === undefined ? '-' : intToText(count), zero: count === 0, icon: <Icon as={queue.icon} />, onSelect: () => { setTab(queue.key) } }
            })}
          />
          <TabbedPanel<RegistrationTab>
            id="navRegistrations"
            items={queues.map((queue) => ({ key: queue.key, id: queue.tabId, label: queue.label, icon: <Icon as={queue.icon} /> }))}
            value={tab}
            onChange={setTab}
          >
          {tab === 'families' && <RegistrationsTable key="families" kind={1} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'members' && <RegistrationsTable key="members" kind={2} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'sacraments' && <SacramentRequestsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'applications' && <SacramentApplicationsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'prayer' && prayer.canRead && <PrayerRequestsTab pageTitle={PAGE_TITLE} canWrite={prayer.canWrite} initialStatus={String(PRAYER_STATUS.pending)} />}
          </TabbedPanel>
          </Stack>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
