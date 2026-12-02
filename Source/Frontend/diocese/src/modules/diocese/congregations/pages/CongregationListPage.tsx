import { useState } from 'react'
import { CircleCheck, Church, Inbox, Plus, Send } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Button, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { CONGREGATION_TAB_KEYS, congregationKindFromPath, tabFromState, type CongregationKindConfig, type CongregationTabKey } from '../utils/congregationUtils'
import { CongregationApprovalsTab } from './partials/CongregationApprovalsTab'
import { CongregationPresenceTab } from './partials/CongregationPresenceTab'
import { CongregationRequestsTab } from './partials/CongregationRequestsTab'

/**
 * One menu of Religious Congregations (Men 71 or Women 72): the tab Congregations (the congregations of the type present in the diocese, Add Congregation from the master, Delete)
 * the tab Approvals (RC8: what the congregations proposed in their portal, Approve / Decline) and the tab My Requests (the diocese's requests for a congregation not yet in the master, Withdraw). Request New Congregation opens its page, which sends a request to
 * Acutis and returns here on My Requests (`location.state.tab`). The write buttons need Read/Write on the menu; the server checks the right again.
 */
function CongregationList({ kind, initialTab }: { kind: CongregationKindConfig; initialTab: CongregationTabKey }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  //#endregion

  //#region States
  const [tab, setTab] = useState<CongregationTabKey>(initialTab)
  //#endregion

  //#region Functions
  const tabs = [
    { key: 'congregations' as const, id: `tab${kind.label}Congregations`, label: 'Congregations', icon: <Icon as={Church} /> },
    { key: 'approvals' as const, id: `tab${kind.label}CongregationApprovals`, label: 'Approvals', icon: <Icon as={CircleCheck} /> },
    { key: 'requests' as const, id: `tab${kind.label}CongregationRequests`, label: 'My Requests', icon: <Icon as={Inbox} /> },
  ]
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={kind.title}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id={`btnAdd${kind.label}Congregation`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(kind.addPath) }}>Add Congregation</Button>
            <Button id={`btnRequest${kind.label}Congregation`} variant="outline" startIcon={<Icon as={Send} />} onClick={() => { void navigate(kind.requestPath) }}>Request New Congregation</Button>
          </Row>
        ) : undefined}
      />
      <PagePanel>
        <ButtonNavbar id={`nav${kind.label}Congregations`} ariaLabel="Choose Section" items={tabs} value={tab} onChange={setTab} />
      </PagePanel>
      <Show when={tab === 'congregations'}>
        <CongregationPresenceTab kind={kind} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'approvals'}>
        <CongregationApprovalsTab kind={kind} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'requests'}>
        <CongregationRequestsTab kind={kind} canWrite={access.canWrite} />
      </Show>
    </Stack>
  )
  //#endregion
}

/** The page of `/religious-men-congregations` and `/religious-women-congregations`: the type is chosen by the route, the open tab by `location.state.tab` (else Congregations). */
export default function CongregationListPage() {
  const location = useLocation()
  const kind = congregationKindFromPath(location.pathname)
  const tab = tabFromState(location.state, CONGREGATION_TAB_KEYS) ?? 'congregations'
  return kind ? <CongregationList key={`${kind.key}-${tab}`} kind={kind} initialTab={tab} /> : <Navigate to="/" replace />
}
