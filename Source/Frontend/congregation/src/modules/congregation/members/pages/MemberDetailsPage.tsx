import { useState, type ReactNode } from 'react'
import { ArrowLeft, ArrowRightLeft, Briefcase, GraduationCap, IdCard, MapPin, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, ButtonNavbar, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { toPascalCase } from '@app/utilities/valueConvert'
import { MemberAbsencesTab } from '../components/AbsencesList'
import { MemberAssignmentsTab } from '../components/AssignmentsList'
import { TransferMemberModal } from '../components/TransferMemberModal'
import { useMember } from '../hooks/useMembers'
import type { MemberTab, MemberTabKey } from '../types/Member.types'
import { MEMBER_PATHS, memberIdFromState, memberName, memberTabFromState } from '../utils/memberUtils'
import { MemberDetailsTab } from './partials/MemberDetailsTab'
import { MemberFormationTab } from './partials/MemberFormationTab'

const PAGE_TITLE = 'Member Details'

/** The icon at the end of each tab button, by tab key. */
const TAB_ICONS: Record<MemberTabKey, ReactNode> = { details: <Icon as={IdCard} />, formation: <Icon as={GraduationCap} />, assignments: <Icon as={Briefcase} />, absences: <Icon as={MapPin} /> }

/** The tabs of the page, in order. */
const MEMBER_TABS: readonly MemberTab[] = [
  { key: 'details', label: 'Details', render: (props) => <MemberDetailsTab {...props} /> },
  { key: 'formation', label: 'Formation', render: (props) => <MemberFormationTab {...props} /> },
  { key: 'assignments', label: 'Assignments', render: (props) => <MemberAssignmentsTab {...props} /> },
  { key: 'absences', label: 'Away & Abroad', render: (props) => <MemberAbsencesTab {...props} /> },
]

/** Member Details: one member of the congregation with the tabs of `MEMBER_TABS`, Edit and (Provincial) Transfer. */
function MemberDetails({ id, initialTab }: { id: number; /** The tab to open on (a record form page returns to its tab). */ initialTab: MemberTabKey }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.members)
  const role = usePortalRole()
  const member = useMember(id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<MemberTabKey>(initialTab)
  const [transferring, setTransferring] = useState(false)
  //#endregion

  //#region Render
  if (member.isLoading) return <PageSpinner />
  if (member.error || !member.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(member.error)}</Alert>
  const data = member.data
  const canManage = access.canWrite && role.isProvincial
  const active = MEMBER_TABS.find((item) => item.key === tab) ?? MEMBER_TABS[0]

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={`${memberName(data)} - ${data.dioceseName}`}
        actions={(
          <Row gap={2}>
            <Show when={access.canWrite}>
              <Button id="btnEditMember" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(MEMBER_PATHS.edit, { state: { id: data.id } }) }}>Edit</Button>
            </Show>
            <Show when={canManage}>
              <Button id="btnTransferMember" variant="outline" startIcon={<Icon as={ArrowRightLeft} />} onClick={() => { setTransferring(true) }}>Transfer</Button>
            </Show>
            <Button id="btnBackMember" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(MEMBER_PATHS.list) }}>Back</Button>
          </Row>
        )}
      />
      <PagePanel>
        <ButtonNavbar id="navMemberDetails" ariaLabel="Choose Member Section" items={MEMBER_TABS.map((item) => ({ key: item.key, id: `tabMember${toPascalCase(item.label)}`, label: item.label, icon: TAB_ICONS[item.key] }))} value={tab} onChange={setTab} />
        {/* The open tab sits in the same panel as the tabs (one page panel, the Donor / Parish-Acutis look of 2026-12-04). */}
        {active?.render({ member: data, canWrite: access.canWrite, canManage })}
      </PagePanel>
      {transferring ? <TransferMemberModal pageTitle={PAGE_TITLE} member={data} onClose={() => { setTransferring(false) }} /> : null}
    </Stack>
  )
  //#endregion
}

/** The page of `/member-details`: the member id and, after a record form page, the tab to open (`{ id, tab }`) from `location.state`. */
export default function MemberDetailsPage() {
  const location = useLocation()
  const id = memberIdFromState(location.state)
  if (id === undefined) return <Navigate to={MEMBER_PATHS.list} replace />
  return <MemberDetails key={id} id={id} initialTab={memberTabFromState(location.state)} />
}
