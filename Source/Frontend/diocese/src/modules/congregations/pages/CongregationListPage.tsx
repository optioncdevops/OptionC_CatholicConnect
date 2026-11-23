import { useState } from 'react'
import { Plus, Send } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation } from 'react-router-dom'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { congregationKindFromPath, type CongregationKindConfig, type CongregationTabKey } from '../utils/congregationUtils'
import { AddCongregationModal } from './partials/AddCongregationModal'
import { CongregationApprovalsTab } from './partials/CongregationApprovalsTab'
import { CongregationPresenceTab } from './partials/CongregationPresenceTab'
import { CongregationRequestsTab } from './partials/CongregationRequestsTab'
import { RequestCongregationModal } from './partials/RequestCongregationModal'

/**
 * One menu of Religious Congregations (Men 71 or Women 72): the tab Congregations (the congregations of the type present in the diocese, Add Congregation from the master, Delete)
 * the tab Approvals (RC8: what the congregations proposed in their portal, Approve / Decline) and the tab My Requests (the diocese's requests for a congregation not yet in the master, Withdraw). Request New Congregation sends a request to Acutis. The write buttons need
 * Read/Write on the menu; the server checks the right again.
 */
function CongregationList({ kind }: { kind: CongregationKindConfig }) {
  //#region Hooks
  const access = useFeatureAccess(kind.path)
  //#endregion

  //#region States
  const [tab, setTab] = useState<CongregationTabKey>('congregations')
  const [adding, setAdding] = useState(false)
  const [requesting, setRequesting] = useState(false)
  //#endregion

  //#region Functions
  const tabs = [
    { key: 'congregations' as const, id: `tab${kind.label}Congregations`, label: 'Congregations' },
    { key: 'approvals' as const, id: `tab${kind.label}CongregationApprovals`, label: 'Approvals' },
    { key: 'requests' as const, id: `tab${kind.label}CongregationRequests`, label: 'My Requests' },
  ]
  //#endregion

  //#region Handlers
  const handleRequestSent = () => {
    setRequesting(false)
    setTab('requests')
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={kind.title}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id={`btnAdd${kind.label}Congregation`} startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Congregation</Button>
            <Button id={`btnRequest${kind.label}Congregation`} variant="outline" startIcon={<Icon as={Send} />} onClick={() => { setRequesting(true) }}>Request New Congregation</Button>
          </Row>
        ) : undefined}
      />
      <Tabs id={`tabs${kind.label}Congregations`} items={tabs} value={tab} onChange={setTab} />
      <Show when={tab === 'congregations'}>
        <CongregationPresenceTab kind={kind} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'approvals'}>
        <CongregationApprovalsTab kind={kind} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'requests'}>
        <CongregationRequestsTab kind={kind} canWrite={access.canWrite} />
      </Show>
      <Show when={adding}>
        <AddCongregationModal kind={kind} onClose={() => { setAdding(false) }} />
      </Show>
      <Show when={requesting}>
        <RequestCongregationModal kind={kind} onSent={handleRequestSent} onClose={() => { setRequesting(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}

/** The page of `/religious-men-congregations` and `/religious-women-congregations`: the type is chosen by the route. */
export default function CongregationListPage() {
  const kind = congregationKindFromPath(useLocation().pathname)
  return kind ? <CongregationList key={kind.key} kind={kind} /> : <Navigate to="/" replace />
}
