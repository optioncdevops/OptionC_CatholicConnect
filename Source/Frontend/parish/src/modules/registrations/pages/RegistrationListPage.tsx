import { useState } from 'react'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Cross, Droplet, House, UserRound } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { RegistrationLinkCard } from './partials/RegistrationLinkCard'
import { RegistrationsTable } from './partials/RegistrationsTable'
import { SacramentApplicationsTable } from './partials/SacramentApplicationsTable'
import { SacramentRequestsTable } from './partials/SacramentRequestsTable'

const PAGE_TITLE = 'Registrations'

/** The tabs of the page (legacy order, then the Sacrament Applications of the Member Portal, script 877). */
type RegistrationTab = 'families' | 'members' | 'sacraments' | 'applications'

/**
 * Registrations (legacy `registers`, "New Registrations", feature 3): the public registration link with its Enable Registration Link switch (saved on
 * every toggle; it was on General Settings until 2026-12-11), the Family Requests and Member Requests of the online
 * registration with their approval and rejection, the Sacramental Requests and the Sacrament Applications of the Heads of Family (script 877). A Read Only role sees the grids and the switch without the decisions or a change.
 */
export default function RegistrationListPage() {
  //#region Hooks
  const access = useFeatureAccess('/registrations')
  //#endregion

  //#region States
  const [tab, setTab] = useState<RegistrationTab>('families')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <RegistrationLinkCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        <ButtonNavbar<RegistrationTab>
          id="navRegistrations"
          ariaLabel="Choose Requests"
          items={[
            { key: 'families', id: 'tabFamilyRequests', label: 'Family Requests', icon: <Icon as={House} /> },
            { key: 'members', id: 'tabMemberRequests', label: 'Member Requests', icon: <Icon as={UserRound} /> },
            { key: 'sacraments', id: 'tabSacramentalRequests', label: 'Sacramental Requests', icon: <Icon as={Droplet} /> },
            { key: 'applications', id: 'tabSacramentApplications', label: 'Sacrament Applications', icon: <Icon as={Cross} /> },
          ]}
          value={tab}
          onChange={setTab}
        />
        {tab === 'families' && <RegistrationsTable key="families" kind={1} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'members' && <RegistrationsTable key="members" kind={2} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'sacraments' && <SacramentRequestsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'applications' && <SacramentApplicationsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
