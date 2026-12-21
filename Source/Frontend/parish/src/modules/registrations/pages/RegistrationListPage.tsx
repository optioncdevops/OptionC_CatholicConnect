import { useState } from 'react'
import { PageHeader, Stack } from '@app/components/layout'
import { PanelBody, TabbedPanel } from '@app/components/portal'
import { SectionPanel } from '@app/components/workspace'
import { Cross, Droplet, House, ShieldCheck, UserRound } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { PrayerRequestsTab } from '@modules/communication/prayer-requests/pages/partials/PrayerRequestsTab'
import { RegistrationLinkCard } from './partials/RegistrationLinkCard'
import { RegistrationsTable } from './partials/RegistrationsTable'
import { SacramentApplicationsTable } from './partials/SacramentApplicationsTable'
import { SacramentRequestsTable } from './partials/SacramentRequestsTable'

const PAGE_TITLE = 'Registrations'

/** The tabs of the page (legacy order, then the Sacrament Applications of the Member Portal, script 902, and the Prayer Requests). */
type RegistrationTab = 'families' | 'members' | 'sacraments' | 'applications' | 'prayer'

/**
 * Registrations (legacy `registers`, "New Registrations", feature 3): the public registration link with its Enable Registration Link switch (saved on
 * every toggle; it was on General Settings until 2026-12-11), the Family Requests and Member Requests of the online
 * registration with their approval and rejection, the Sacramental Requests, the Sacrament Applications of the Heads of Family (script 902) and, for a
 * role with a right on Prayer Requests, the Prayer Requests moderation. A Read Only role sees the grids and the switch without the decisions or a change.
 */
export default function RegistrationListPage() {
  //#region Hooks
  const access = useFeatureAccess('/registrations')
  const prayer = useFeatureAccess('/prayer-requests')
  //#endregion

  //#region States
  const [tab, setTab] = useState<RegistrationTab>('families')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SectionPanel>
        <PanelBody>
          <Stack gap={4}>
          <RegistrationLinkCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
          <TabbedPanel<RegistrationTab>
            id="navRegistrations"
            items={[
              { key: 'families', id: 'tabFamilyRequests', label: 'Family Requests', icon: <Icon as={House} /> },
              { key: 'members', id: 'tabMemberRequests', label: 'Member Requests', icon: <Icon as={UserRound} /> },
              { key: 'sacraments', id: 'tabSacramentalRequests', label: 'Sacramental Requests', icon: <Icon as={Droplet} /> },
              { key: 'applications', id: 'tabSacramentApplications', label: 'Sacrament Applications', icon: <Icon as={Cross} /> },
              ...(prayer.canRead ? [{ key: 'prayer' as const, id: 'tabPrayerRequests', label: 'Prayer Requests', icon: <Icon as={ShieldCheck} /> }] : []),
            ]}
            value={tab}
            onChange={setTab}
          >
          {tab === 'families' && <RegistrationsTable key="families" kind={1} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'members' && <RegistrationsTable key="members" kind={2} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'sacraments' && <SacramentRequestsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'applications' && <SacramentApplicationsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          {tab === 'prayer' && prayer.canRead && <PrayerRequestsTab pageTitle={PAGE_TITLE} canWrite={prayer.canWrite} />}
          </TabbedPanel>
          </Stack>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
