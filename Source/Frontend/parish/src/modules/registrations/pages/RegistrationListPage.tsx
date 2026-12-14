import { useState } from 'react'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Droplet, House, ShieldCheck, UserRound } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { PrayerRequestsTab } from '@modules/communication/prayer-requests/pages/partials/PrayerRequestsTab'
import { RegistrationLinkCard } from './partials/RegistrationLinkCard'
import { RegistrationsTable } from './partials/RegistrationsTable'
import { SacramentRequestsTable } from './partials/SacramentRequestsTable'

const PAGE_TITLE = 'Registrations'

/** The tabs of the page (legacy order; the Mass Request and Facility Request tabs come with phases 8 and 10). */
type RegistrationTab = 'families' | 'members' | 'sacraments' | 'prayer'

/**
 * Registrations (legacy `registers`, "New Registrations", feature 3): the public registration link, the Family Requests and Member Requests of the online
 * registration with their approval and rejection, the Sacramental Requests and, for a role with a right on Prayer Requests, the Prayer Requests moderation. A Read Only role sees the grids without the decisions.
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
      <PagePanel>
        <RegistrationLinkCard pageTitle={PAGE_TITLE} />
        <ButtonNavbar<RegistrationTab>
          id="navRegistrations"
          ariaLabel="Choose Requests"
          items={[
            { key: 'families', id: 'tabFamilyRequests', label: 'Family Requests', icon: <Icon as={House} /> },
            { key: 'members', id: 'tabMemberRequests', label: 'Member Requests', icon: <Icon as={UserRound} /> },
            { key: 'sacraments', id: 'tabSacramentalRequests', label: 'Sacramental Requests', icon: <Icon as={Droplet} /> },
            ...(prayer.canRead ? [{ key: 'prayer' as const, id: 'tabPrayerRequests', label: 'Prayer Requests', icon: <Icon as={ShieldCheck} /> }] : []),
          ]}
          value={tab}
          onChange={setTab}
        />
        {tab === 'families' && <RegistrationsTable key="families" kind={1} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'members' && <RegistrationsTable key="members" kind={2} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'sacraments' && <SacramentRequestsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === 'prayer' && prayer.canRead && <PrayerRequestsTab pageTitle={PAGE_TITLE} canWrite={prayer.canWrite} />}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
