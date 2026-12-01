import { useState } from 'react'
import { ArrowLeft, ClipboardList, GraduationCap, Globe, UserRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalManaged } from '../hooks/useCongregationApprovals'
import { useCongregationMember } from '../hooks/useCongregationDetails'
import type { CongregationMemberTab } from '../types/Congregation.types'
import { CONGREGATION_MEMBER_TAB_KEYS, congregationKindFromMemberPath, memberName, presenceIdFromState, tabFromState, type CongregationKindConfig, type CongregationMemberTabKey } from '../utils/congregationUtils'
import { MemberAbsencesTab } from './partials/AbsencesTab'
import { MemberAssignmentsTab } from './partials/AssignmentsTab'
import { MemberDetailsTab } from './partials/MemberDetailsTab'
import { MemberFormationTab } from './partials/MemberFormationTab'

const PAGE_TITLE = 'Member Details'

/**
 * The tabs of the page, in order. RC3 added Formation, RC4 Assignments and Away & Abroad (and their keys to `CongregationMemberTabKey`); the page itself does not change.
 */
const MEMBER_TABS: readonly CongregationMemberTab[] = [
  { key: 'details', label: 'Details', icon: <Icon as={UserRound} />, render: (props) => <MemberDetailsTab {...props} /> },
  { key: 'formation', label: 'Formation', icon: <Icon as={GraduationCap} />, render: (props) => <MemberFormationTab {...props} /> },
  { key: 'assignments', label: 'Assignments', icon: <Icon as={ClipboardList} />, render: (props) => <MemberAssignmentsTab {...props} /> },
  { key: 'absences', label: 'Away & Abroad', icon: <Icon as={Globe} />, render: (props) => <MemberAbsencesTab {...props} /> },
]

/** Member Details: one member of a congregation in the diocese, with the tabs of `MEMBER_TABS`. */
function CongregationMember({ kind, id, initialTab }: { kind: CongregationKindConfig; id: number; initialTab: CongregationMemberTabKey }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const member = useCongregationMember(kind, id)
  const portalManaged = usePortalManaged(kind, member.data?.presenceId ?? 0)
  //#endregion

  //#region States
  const [tab, setTab] = useState<CongregationMemberTabKey>(initialTab)
  //#endregion

  //#region Render
  if (member.isLoading) return <PageSpinner />
  if (member.error || !member.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(member.error)}</Alert>
  const data = member.data
  const active = MEMBER_TABS.find((item) => item.key === tab) ?? MEMBER_TABS[0]
  const congregation = data.abbreviation ? `${data.congregationName} (${data.abbreviation})` : data.congregationName

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={`${memberName(data)} - ${congregation}`}
        actions={(
          <Button id={`btnBack${kind.label}Member`} variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(kind.detailPath, { state: { id: data.presenceId } }) }}>Back</Button>
        )}
      />
      <PagePanel>
        <ButtonNavbar id={`nav${kind.label}MemberDetails`} ariaLabel="Choose Section" items={MEMBER_TABS.map((item) => ({ key: item.key, id: `tab${kind.label}Member${item.label.replace(/\W/g, '')}`, label: item.label, icon: item.icon }))} value={tab} onChange={setTab} />
      </PagePanel>
      <Show when={portalManaged.data === true}>
        <Alert tone="info" title="Managed In The Congregation Portal">The congregation keeps these records in its own portal; the diocese reads them here.</Alert>
      </Show>
      {/* RC20: a member of a congregation with an active portal user is read only here (the server refuses the writes, 409); no write is offered until the answer arrives. */}
      {active?.render({ kind, member: data, canWrite: access.canWrite && portalManaged.data === false })}
    </Stack>
  )
  //#endregion
}

/** The page of `/religious-men-congregation-member` and `/religious-women-congregation-member`: the type from the route, the member id (and the open tab, `tab`, when a form page returns here) from `location.state`. */
export default function CongregationMemberPage() {
  const location = useLocation()
  const kind = congregationKindFromMemberPath(location.pathname)
  const id = presenceIdFromState(location.state)
  if (!kind) return <Navigate to="/" replace />
  if (id === undefined) return <Navigate to={kind.path} replace />
  return <CongregationMember key={`${kind.key}-${String(id)}`} kind={kind} id={id} initialTab={tabFromState(location.state, CONGREGATION_MEMBER_TAB_KEYS) ?? 'details'} />
}
