import { useState } from 'react'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Award, Users } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { WorshipRolesCard } from './partials/WorshipRolesCard'
import { WorshipTeamsTable } from './partials/WorshipTeamsTable'

const PAGE_TITLE = 'Teams And Roles'

type TeamsRolesTab = 'teams' | 'roles'

const TAB_ITEMS: ButtonNavbarItem<TeamsRolesTab>[] = [
  { key: 'teams', id: 'tabTeams', label: 'Teams', icon: <Icon as={Users} /> },
  { key: 'roles', id: 'tabRoles', label: 'Roles', icon: <Icon as={Award} /> },
]

/** Teams And Roles (legacy `team-and-roles/MA==`): the teams of the parish (not of one service) and the worship roles every team uses. */
export default function TeamsRolesPage() {
  //#region Hooks
  const access = useFeatureAccess('/teams-roles')
  //#endregion

  //#region States
  const [tab, setTab] = useState<TeamsRolesTab>('teams')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar id="navTeamsRoles" ariaLabel="Choose List" items={TAB_ITEMS} value={tab} onChange={setTab} />
        <Show when={tab === 'teams'}>
          <WorshipTeamsTable canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={tab === 'roles'}>
          <WorshipRolesCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}