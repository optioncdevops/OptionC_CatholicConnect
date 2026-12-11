import { useState } from 'react'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Briefcase, Users } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ArchivedMembersTable } from './partials/ArchivedMembersTable'
import { ArchivedStaffTable } from './partials/ArchivedStaffTable'

const PAGE_TITLE = 'Disabled Users'

/** The tabs of the page: the archived members and the archived staff (the legacy listed both in one grid). */
type ArchiveTab = 'members' | 'staff'

/**
 * Archived Users (legacy `archive-users`, feature 86): the archived members and the archived staff of the signed-in user's parish, one server-bound
 * grid per tab, each with its restore. A Read Only role sees the grids without the restore.
 */
export default function ArchivedMemberListPage() {
  //#region Hooks
  const access = useFeatureAccess('/archived-members')
  //#endregion

  //#region States
  const [tab, setTab] = useState<ArchiveTab>('members')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar<ArchiveTab>
          id="navArchivedUsers"
          ariaLabel="Choose List"
          items={[{ key: 'members', id: 'tabArchivedMembers', label: 'Members', icon: <Icon as={Users} /> }, { key: 'staff', id: 'tabArchivedStaff', label: 'Staff', icon: <Icon as={Briefcase} /> }]}
          value={tab}
          onChange={setTab}
        />
        {tab === 'members' ? <ArchivedMembersTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} /> : <ArchivedStaffTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
