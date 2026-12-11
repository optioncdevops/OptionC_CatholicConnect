import { useState } from 'react'
import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Avatar, Badge, Button, ButtonNavbar, Icon, PageSpinner, SecondaryCard, TabPanel } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { useStaffRow } from '../hooks/useStaff'
import { useTrackingFeatureAccess } from '../hooks/useStaffTracking'
import { CREDENTIAL_KIND, TRACKING_FEATURE } from '../utils/staffTrackingUtils'
import { ADMIN_PORTAL_ROLE, STAFF_PATHS, STAFF_SOURCE_OPTIONS, staffStateFromLocation } from '../utils/staffUtils'
import { ExitTab } from './partials/ExitTab'
import { RecognitionTab } from './partials/RecognitionTab'
import { RoleHistoryTab } from './partials/RoleHistoryTab'
import { SafeEnvironmentTab } from './partials/SafeEnvironmentTab'
import { StaffAccessTab } from './partials/StaffAccessTab'
import { StaffCredentialTable } from './partials/StaffCredentialTable'

const PAGE_TITLE = 'Staff Details'
const TABS_ID = 'tabsStaffDetails'

type StaffDetailTab = 'profile' | 'roleHistory' | 'safeEnvironment' | 'credentials' | 'catechist' | 'recognition' | 'exit' | 'access'

/**
 * Staff Details (`/staff-details`, the id in `location.state`): the Profile tab (the person, the job role, the dates, the login), the staff tracking tabs of IN29 (phase
 * IN5: Role History, Recognition and Exit with the Staff right; Safe Environment with feature 11; Licences And Certifications and Catechist Certification with feature 12)
 * and, for the Institution Admin on a person who can sign in, the Access tab (IN9). The tracking records belong to the person, so every staff row of the person shows them.
 */
export default function StaffDetailPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.staff)
  const safeAccess = useTrackingFeatureAccess(TRACKING_FEATURE.safeEnvironment)
  const credentialAccess = useTrackingFeatureAccess(TRACKING_FEATURE.credentials)
  const user = useSession((state) => state.user)
  const target = staffStateFromLocation(location.state)
  const detail = useStaffRow(target?.id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<StaffDetailTab>('profile')
  //#endregion

  //#region Functions
  const staff = detail.data?.staff
  const isAdmin = user?.roleId === ADMIN_PORTAL_ROLE
  const showAccess = isAdmin && staff?.canSignIn === true
  const sourceLabel = STAFF_SOURCE_OPTIONS.find((option) => option.value === String(staff?.source ?? ''))?.label ?? '-'
  //#endregion

  //#region Render
  if (!target) return <Alert tone="danger" title={PAGE_TITLE}>Open a staff person from the Staff list.</Alert>
  if (detail.isLoading) return <PageSpinner />
  if (detail.error || !staff) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={`${staff.lastName}, ${staff.firstName} - ${staff.jobRoleName}`}
        actions={
          <Row gap={2}>
            <Button id="btnBackToStaff" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(STAFF_PATHS.list) }}>Back</Button>
            <Show when={access.canWrite && !staff.isReadOnly && staff.dateTo === null}>
              <Button id="btnEditStaff" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(STAFF_PATHS.edit, { state: { id: staff.id } }) }}>Edit</Button>
            </Show>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard id="cardStaffHero">
          <Row gap={4} wrap>
            <Avatar name={`${staff.firstName} ${staff.lastName}`} size="lg" />
            <Stack gap={1}>
              <Text id="txtStaffHeroName" size="xl" weight="semibold">{`${staff.firstName} ${staff.lastName}`}</Text>
              <Text id="txtStaffHeroRole" tone="muted">{staff.jobRoleName}</Text>
              <Row gap={2} wrap>
                <Badge tone={staff.dateTo === null ? 'success' : 'neutral'} dot>{staff.dateTo === null ? 'Current' : 'Ended'}</Badge>
                <Show when={staff.canSignIn}>
                  <Badge tone="info">Can Sign In</Badge>
                </Show>
                <Show when={staff.isPortalAdmin}>
                  <Badge tone="primary">Admin</Badge>
                </Show>
                <Badge tone="neutral">{sourceLabel}</Badge>
              </Row>
            </Stack>
          </Row>
        </SecondaryCard>
        <ButtonNavbar
          id={TABS_ID}
          ariaLabel="Choose Section"
          value={tab}
          onChange={setTab}
          items={[
            { key: 'profile', id: 'tabStaffProfile', label: 'Profile' },
            { key: 'roleHistory', id: 'tabStaffRoleHistory', label: 'Role History' },
            ...(safeAccess.canRead ? [{ key: 'safeEnvironment' as const, id: 'tabStaffSafeEnvironment', label: 'Safe Environment' }] : []),
            ...(credentialAccess.canRead
              ? [
                  { key: 'credentials' as const, id: 'tabStaffCredentials', label: 'Licences And Certifications' },
                  { key: 'catechist' as const, id: 'tabStaffCatechist', label: 'Catechist Certification' },
                ]
              : []),
            { key: 'recognition', id: 'tabStaffRecognition', label: 'Recognition' },
            { key: 'exit', id: 'tabStaffExit', label: 'Exit' },
            ...(showAccess ? [{ key: 'access' as const, id: 'tabStaffAccess', label: 'Access' }] : []),
          ]}
        />
        <Show when={tab === 'profile'}>
          <TabPanel tabsId={TABS_ID} tabKey="profile" tabId="tabStaffProfile">
            <Stack gap={6}>
              <Grid cols={3}>
                <SecondaryCard title="Contact">
                  <Stack gap={4}>
                    <Fact id="txtStaffName" label="Name" value={`${staff.firstName} ${staff.lastName}`} />
                    <Fact id="txtStaffEmail" label="Email" value={staff.email ?? '-'} />
                    <Fact id="txtStaffPhone" label="Phone" value={staff.phone ?? '-'} />
                  </Stack>
                </SecondaryCard>
                <SecondaryCard title="Role">
                  <Stack gap={4}>
                    <Fact id="txtStaffJobRole" label="Job Role" value={staff.jobRoleName} />
                    <Fact id="txtStaffSource" label="Source" value={sourceLabel} />
                    <Fact id="txtStaffDates" label="Date From" value={formatDate(staff.dateFrom)} />
                    <Fact id="txtStaffDateTo" label="Date To" value={staff.dateTo ? formatDate(staff.dateTo) : 'Current'} />
                  </Stack>
                </SecondaryCard>
                <SecondaryCard title="Sign In">
                  <Stack gap={4}>
                    <Fact id="txtStaffCanSignIn" label="Can Sign In" value={staff.canSignIn ? 'Yes' : 'No'} />
                    <Fact id="txtStaffAdmin" label="Admin" value={staff.isPortalAdmin ? 'Yes' : 'No'} />
                  </Stack>
                </SecondaryCard>
              </Grid>
              <SecondaryCard title="Notes">
                <Fact id="txtStaffNotes" label="Notes" value={staff.notes ?? '-'} multiline />
              </SecondaryCard>
              <Show when={staff.isReadOnly}>
                <Alert tone="info" title="Assigned By Congregation">This row is kept by the congregation&apos;s assignment; only Can Sign In and Admin are changed here.</Alert>
              </Show>
            </Stack>
          </TabPanel>
        </Show>
        <Show when={tab === 'roleHistory'}>
          <TabPanel tabsId={TABS_ID} tabKey="roleHistory" tabId="tabStaffRoleHistory">
            <RoleHistoryTab staffId={staff.id} pageTitle={PAGE_TITLE} />
          </TabPanel>
        </Show>
        <Show when={tab === 'safeEnvironment' && safeAccess.canRead}>
          <TabPanel tabsId={TABS_ID} tabKey="safeEnvironment" tabId="tabStaffSafeEnvironment">
            <SafeEnvironmentTab staffId={staff.id} pageTitle={PAGE_TITLE} canWrite={safeAccess.canWrite} />
          </TabPanel>
        </Show>
        <Show when={tab === 'credentials' && credentialAccess.canRead}>
          <TabPanel tabsId={TABS_ID} tabKey="credentials" tabId="tabStaffCredentials">
            <Stack gap={6}>
              <StaffCredentialTable staffId={staff.id} kind={CREDENTIAL_KIND.licence} title="Licences" pageTitle={PAGE_TITLE} canWrite={credentialAccess.canWrite} />
              <StaffCredentialTable staffId={staff.id} kind={CREDENTIAL_KIND.certification} title="Certifications" pageTitle={PAGE_TITLE} canWrite={credentialAccess.canWrite} />
            </Stack>
          </TabPanel>
        </Show>
        <Show when={tab === 'catechist' && credentialAccess.canRead}>
          <TabPanel tabsId={TABS_ID} tabKey="catechist" tabId="tabStaffCatechist">
            <StaffCredentialTable staffId={staff.id} kind={CREDENTIAL_KIND.catechist} title="Catechist Certifications" pageTitle={PAGE_TITLE} canWrite={credentialAccess.canWrite} />
          </TabPanel>
        </Show>
        <Show when={tab === 'recognition'}>
          <TabPanel tabsId={TABS_ID} tabKey="recognition" tabId="tabStaffRecognition">
            <RecognitionTab staffId={staff.id} pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
          </TabPanel>
        </Show>
        <Show when={tab === 'exit'}>
          <TabPanel tabsId={TABS_ID} tabKey="exit" tabId="tabStaffExit">
            <ExitTab staffId={staff.id} pageTitle={PAGE_TITLE} canWrite={access.canWrite} isAdmin={isAdmin} />
          </TabPanel>
        </Show>
        <Show when={tab === 'access' && showAccess}>
          <TabPanel tabsId={TABS_ID} tabKey="access" tabId="tabStaffAccess">
            <StaffAccessTab staffId={staff.id} pageTitle={PAGE_TITLE} />
          </TabPanel>
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
