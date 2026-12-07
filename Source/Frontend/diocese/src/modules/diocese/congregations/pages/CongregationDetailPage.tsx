import { useState } from 'react'
import { ArrowLeft, Briefcase, Building2, CircleCheck, FileText, GraduationCap, Church, ClipboardList, Globe, UserRound, Users } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalManaged } from '../hooks/useCongregationApprovals'
import { useCongregationPresence } from '../hooks/useCongregationDetails'
import type { CongregationDetailTab } from '../types/Congregation.types'
import { CONGREGATION_DETAIL_TAB_KEYS, PORTAL_MANAGED_TABS, congregationKindFromDetailPath, presenceIdFromState, tabFromState, type CongregationDetailTabKey, type CongregationKindConfig } from '../utils/congregationUtils'
import { CongregationAbsencesTab } from './partials/AbsencesTab'
import { CongregationApprovalsTab } from './partials/CongregationApprovalsTab'
import { CongregationAssignmentsTab } from './partials/AssignmentsTab'
import { CongregationDocumentsTab } from './partials/CongregationDocumentsTab'
import { CongregationFormationTab } from './partials/CongregationFormationTab'
import { CongregationHousesTab } from './partials/CongregationHousesTab'
import { CongregationInstitutionsTab } from './partials/CongregationInstitutionsTab'
import { CongregationMembersTab } from './partials/CongregationMembersTab'
import { CongregationParishesTab } from './partials/CongregationParishesTab'
import { CongregationProfileTab } from './partials/CongregationProfileTab'

const PAGE_TITLE = 'Congregation Details'

/**
 * The tabs of the page, in order (README 7.1). RC2 added Members, RC3 Formation, RC4 Assignments and Away & Abroad, RC5 Works (before Parishes, the design's order; IN1 made it
 * Institutions, the presence's institutions of the register, read only), RC8 Approvals.
 */
const DETAIL_TABS: readonly CongregationDetailTab[] = [
  { key: 'profile', label: 'Profile', icon: <Icon as={UserRound} />, render: (props) => <CongregationProfileTab presence={props.presence} /> },
  { key: 'houses', label: 'Houses', icon: <Icon as={Building2} />, render: (props) => <CongregationHousesTab {...props} /> },
  { key: 'members', label: 'Members', icon: <Icon as={Users} />, render: (props) => <CongregationMembersTab {...props} /> },
  { key: 'formation', label: 'Formation', icon: <Icon as={GraduationCap} />, render: (props) => <CongregationFormationTab {...props} /> },
  { key: 'assignments', label: 'Assignments', icon: <Icon as={ClipboardList} />, render: (props) => <CongregationAssignmentsTab {...props} /> },
  { key: 'absences', label: 'Away & Abroad', icon: <Icon as={Globe} />, render: (props) => <CongregationAbsencesTab {...props} /> },
  { key: 'institutions', label: 'Institutions', icon: <Icon as={Briefcase} />, render: (props) => <CongregationInstitutionsTab kind={props.kind} presence={props.presence} /> },
  { key: 'parishes', label: 'Parishes', icon: <Icon as={Church} />, render: (props) => <CongregationParishesTab {...props} /> },
  { key: 'documents', label: 'Documents', icon: <Icon as={FileText} />, render: (props) => <CongregationDocumentsTab {...props} /> },
  { key: 'approvals', label: 'Approvals', icon: <Icon as={CircleCheck} />, render: (props) => <CongregationApprovalsTab kind={props.kind} canWrite={props.canWrite} presenceId={props.presence.id} /> },
]

/** Congregation Details: the congregation's profile (the master card, read only, and the presence) and its houses, members, institutions, parish links and documents in the diocese. */
function CongregationDetail({ kind, id, initialTab }: { kind: CongregationKindConfig; id: number; initialTab: CongregationDetailTabKey }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const presence = useCongregationPresence(kind, id)
  const portalManaged = usePortalManaged(kind, id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<CongregationDetailTabKey>(initialTab)
  //#endregion

  //#region Render
  if (presence.isLoading) return <PageSpinner />
  if (presence.error || !presence.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(presence.error)}</Alert>
  const data = presence.data
  const active = DETAIL_TABS.find((item) => item.key === tab) ?? DETAIL_TABS[0]
  // RC20: once the congregation has an active portal user, its houses, members, formation, assignments and absences are read only here (the server refuses the writes, 409).
  // Until the answer arrives (or when it fails) those tabs offer no write, so an Add or Edit is never shown and then refused.
  const managedTab = PORTAL_MANAGED_TABS.includes(tab)
  const readOnlyHere = portalManaged.data === true && managedTab
  const writableHere = !managedTab || portalManaged.data === false

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={data.abbreviation ? `${data.congregationName} (${data.abbreviation})` : data.congregationName}
        actions={<Button id={`btnBack${kind.label}Congregation`} variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(kind.path) }}>Back</Button>}
      />
      <PagePanel>
        <ButtonNavbar id={`nav${kind.label}CongregationDetails`} ariaLabel="Choose Section" items={DETAIL_TABS.map((item) => ({ key: item.key, id: `tab${kind.label}Congregation${item.label.replace(/\W/g, '')}`, label: item.label, icon: item.icon }))} value={tab} onChange={setTab} />
      </PagePanel>
      <Show when={readOnlyHere}>
        <Alert tone="info" title="Managed In The Congregation Portal">The congregation keeps these records in its own portal; the diocese reads them here.</Alert>
      </Show>
      {active?.render({ kind, presence: data, canWrite: access.canWrite && writableHere })}
    </Stack>
  )
  //#endregion
}

/** The page of `/religious-men-congregation` and `/religious-women-congregation`: the type from the route, the presence id (and the open tab, `tab`, when a form page returns here) from `location.state`. */
export default function CongregationDetailPage() {
  const location = useLocation()
  const kind = congregationKindFromDetailPath(location.pathname)
  const id = presenceIdFromState(location.state)
  if (!kind) return <Navigate to="/" replace />
  if (id === undefined) return <Navigate to={kind.path} replace />
  return <CongregationDetail key={`${kind.key}-${String(id)}`} kind={kind} id={id} initialTab={tabFromState(location.state, CONGREGATION_DETAIL_TAB_KEYS) ?? 'profile'} />
}
