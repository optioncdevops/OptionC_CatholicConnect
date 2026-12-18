import { useState } from 'react'
import { useLocation } from 'react-router-dom'
import { BookUser, Building2, Church, GraduationCap, HandHeart, Home, Landmark, Search, Users } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { InputField } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { BentoCell, BentoGrid, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { Alert, Badge, Icon, Skeleton, Tabs } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useCommunityDirectorySummary } from '../hooks/useCommunityDirectory'
import type { CommunityDirectoryTab } from '../types/CommunityDirectory.types'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, COMMUNITY_DIRECTORY_TABS, directoryTabFromState } from '../utils/communityDirectoryUtils'
import DirectoryCouncilTab from './partials/DirectoryCouncilTab'
import DirectoryMembersTab from './partials/DirectoryMembersTab'
import DirectoryMinistriesTab from './partials/DirectoryMinistriesTab'
import DirectoryParishTab from './partials/DirectoryParishTab'
import DirectorySchoolTab from './partials/DirectorySchoolTab'
import DirectorySearchResults from './partials/DirectorySearchResults'
import DirectoryStaffTab from './partials/DirectoryStaffTab'

/** The icon of each directory tab. */
const TAB_ICONS: Readonly<Record<CommunityDirectoryTab, AppIconComponent>> = { parish: Church, members: Users, ministries: HandHeart, staff: BookUser, council: Landmark, school: GraduationCap, groups: Building2 }

/**
 * Community Directory (`/community-directory`, feature 311, menu Parish): the read-only directory of the signed-in user's parish. A banner with the counts and a
 * search across the whole directory, then the tabs of the design: Parish, Members, Ministries, Parish Staff, Parish Council, School and Groups. Only the open
 * tab is read; growing lists load 24 cards at a time on the server (rule F-14). A Message icon opens New Message for a person who can sign in; the
 * household's listing choices are in Account & Security, Privacy Settings. Another page can open a tab with `{ tab }` in the route state.
 */
export default function CommunityDirectoryListPage() {
  //#region Hooks
  const { state } = useLocation()
  const summary = useCommunityDirectorySummary()
  //#endregion

  //#region States
  const [tab, setTab] = useState(() => directoryTabFromState(state))
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebounce(search.trim(), appConfig.searchDebounceMs)
  //#endregion

  //#region Render
  const counts = summary.data
  const tabItems = COMMUNITY_DIRECTORY_TABS.map((item) => ({
    key: item.key,
    id: item.id,
    label: item.label,
    icon: <Icon as={TAB_ICONS[item.key]} />,
    badge: counts && item.countKey ? <Badge tone="neutral">{intToText(counts[item.countKey])}</Badge> : undefined,
  }))
  const stats = counts
    ? [
        { id: 'crdDirectoryHouseholds', value: counts.familyCount, label: 'Households', icon: Home },
        { id: 'crdDirectoryMinistries', value: counts.associationCount, label: 'Ministries', icon: HandHeart },
        { id: 'crdDirectoryGroups', value: counts.communityCount, label: 'Groups', icon: Building2 },
        { id: 'crdDirectoryStaff', value: counts.staffCount, label: 'Parish Staff', icon: BookUser },
      ]
    : undefined

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={COMMUNITY_DIRECTORY_PAGE_TITLE} />
      <SectionPanel>
        <PanelBody>
          <Stack gap={4}>
          <BentoGrid>
            <BentoCell span={12}>
              <PortalCard id="cardDirectorySearch" title="Find People, Ministries And Groups" icon={<Icon as={Search} size="md" />}>
                <Stack gap={2}>
                  <InputField id="txtSearchDirectory" type="search" label="Search Directory" placeholder="Search by name, ministry or group" startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value) }} />
                  <Text tone="muted" size="sm">Visible only to registered parishioners who are signed in. Contact people through private portal messages.</Text>
                </Stack>
              </PortalCard>
            </BentoCell>
            <BentoCell span={12}>
              <PortalCard id="cardDirectoryGlance" title="Directory At A Glance" icon={<Icon as={Users} size="md" />}>
                {stats ? (
                  <Grid cols={4}>
                    {stats.map((stat) => <MetricCard key={stat.id} id={stat.id} label={stat.label} value={intToText(stat.value)} zero={stat.value === 0} icon={<Icon as={stat.icon} size="md" />} />)}
                  </Grid>
                ) : <Skeleton />}
              </PortalCard>
            </BentoCell>
          </BentoGrid>
          <Stack gap={4}>
            <Show when={summary.error}>
              <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
            </Show>
            <Show
              when={debouncedSearch !== ''}
              fallback={
                <Stack gap={4}>
                  <Tabs id="tabsCommunityDirectory" wrap items={tabItems} value={tab} onChange={setTab} />
                  <Show when={tab === 'parish'}><DirectoryParishTab /></Show>
                  <Show when={tab === 'members'}><DirectoryMembersTab /></Show>
                  <Show when={tab === 'ministries'}><DirectoryMinistriesTab kind={1} /></Show>
                  <Show when={tab === 'staff'}><DirectoryStaffTab /></Show>
                  <Show when={tab === 'council'}><DirectoryCouncilTab /></Show>
                  <Show when={tab === 'school'}><DirectorySchoolTab /></Show>
                  <Show when={tab === 'groups'}><DirectoryMinistriesTab kind={4} /></Show>
                </Stack>
              }
            >
              <DirectorySearchResults search={debouncedSearch} />
            </Show>
          </Stack>
          </Stack>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
