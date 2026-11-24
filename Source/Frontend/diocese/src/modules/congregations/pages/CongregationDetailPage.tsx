import { useState } from 'react'
import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalManaged } from '../hooks/useCongregationApprovals'
import { useCongregationPresence } from '../hooks/useCongregationDetails'
import type { CongregationDetailTab } from '../types/Congregation.types'
import { PORTAL_MANAGED_TABS, congregationKindFromDetailPath, presenceIdFromState, type CongregationDetailTabKey, type CongregationKindConfig } from '../utils/congregationUtils'
import { CongregationAbsencesTab } from './partials/AbsencesTab'
import { CongregationApprovalsTab } from './partials/CongregationApprovalsTab'
import { CongregationAssignmentsTab } from './partials/AssignmentsTab'
import { CongregationDocumentsTab } from './partials/CongregationDocumentsTab'
import { CongregationFormationTab } from './partials/CongregationFormationTab'
import { CongregationHousesTab } from './partials/CongregationHousesTab'
import { CongregationMembersTab } from './partials/CongregationMembersTab'
import { CongregationParishesTab } from './partials/CongregationParishesTab'
import { CongregationProfileTab } from './partials/CongregationProfileTab'
import { CongregationWorksTab } from './partials/CongregationWorksTab'

const PAGE_TITLE = 'Congregation Details'

/**
 * The tabs of the page, in order (README 7.1). RC2 added Members, RC3 Formation, RC4 Assignments and Away & Abroad, RC5 Works (before Parishes, the design's order), RC8 Approvals.
 */
const DETAIL_TABS: readonly CongregationDetailTab[] = [
  { key: 'profile', label: 'Profile', render: (props) => <CongregationProfileTab presence={props.presence} /> },
  { key: 'houses', label: 'Houses', render: (props) => <CongregationHousesTab {...props} /> },
  { key: 'members', label: 'Members', render: (props) => <CongregationMembersTab {...props} /> },
  { key: 'formation', label: 'Formation', render: (props) => <CongregationFormationTab {...props} /> },
  { key: 'assignments', label: 'Assignments', render: (props) => <CongregationAssignmentsTab {...props} /> },
  { key: 'absences', label: 'Away & Abroad', render: (props) => <CongregationAbsencesTab {...props} /> },
  { key: 'works', label: 'Works', render: (props) => <CongregationWorksTab {...props} /> },
  { key: 'parishes', label: 'Parishes', render: (props) => <CongregationParishesTab {...props} /> },
  { key: 'documents', label: 'Documents', render: (props) => <CongregationDocumentsTab {...props} /> },
  { key: 'approvals', label: 'Approvals', render: (props) => <CongregationApprovalsTab kind={props.kind} canWrite={props.canWrite} presenceId={props.presence.id} /> },
]

/** Congregation Details: the congregation's profile (the master card, read only, and the presence) and its houses, members, works, parish links and documents in the diocese. */
function CongregationDetail({ kind, id }: { kind: CongregationKindConfig; id: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const presence = useCongregationPresence(kind, id)
  const portalManaged = usePortalManaged(kind, id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<CongregationDetailTabKey>('profile')
  //#endregion

  //#region Render
  if (presence.isLoading) return <PageSpinner />
  if (presence.error || !presence.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(presence.error)}</Alert>
  const data = presence.data
  const active = DETAIL_TABS.find((item) => item.key === tab) ?? DETAIL_TABS[0]
  // RC20: once the congregation has an active portal user, its houses, members, formation, assignments, absences and works are read only here (the server refuses the writes, 409).
  // Until the answer arrives (or when it fails) those tabs offer no write, so an Add or Edit is never shown and then refused.
  const managedTab = PORTAL_MANAGED_TABS.includes(tab)
  const readOnlyHere = portalManaged.data === true && managedTab
  const writableHere = !managedTab || portalManaged.data === false

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={data.abbreviation ? `${data.congregationName} (${data.abbreviation})` : data.congregationName}
        actions={(
          <>
            <Button id={`btnBack${kind.label}Congregation`} variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(kind.path) }}>Back</Button>
            {access.canWrite ? (
              <Button id={`btnEdit${kind.label}Congregation`} variant="primary" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(kind.editPath, { state: { id } }) }}>Edit</Button>
            ) : null}
          </>
        )}
      />
      <Tabs id={`tabs${kind.label}CongregationDetails`} items={DETAIL_TABS.map((item) => ({ key: item.key, id: `tab${kind.label}Congregation${item.label.replace(/\W/g, '')}`, label: item.label }))} value={tab} onChange={setTab} />
      <Show when={readOnlyHere}>
        <Alert tone="info" title="Managed In The Congregation Portal">The congregation keeps these records in its own portal; the diocese reads them here.</Alert>
      </Show>
      {active?.render({ kind, presence: data, canWrite: access.canWrite && writableHere })}
    </Stack>
  )
  //#endregion
}

/** The page of `/religious-men-congregation` and `/religious-women-congregation`: the type from the route, the presence id from `location.state`. */
export default function CongregationDetailPage() {
  const location = useLocation()
  const kind = congregationKindFromDetailPath(location.pathname)
  const id = presenceIdFromState(location.state)
  if (!kind) return <Navigate to="/" replace />
  if (id === undefined) return <Navigate to={kind.path} replace />
  return <CongregationDetail key={`${kind.key}-${String(id)}`} kind={kind} id={id} />
}
