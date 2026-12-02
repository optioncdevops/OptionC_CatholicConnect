import { useState, type ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { Briefcase, CalendarDays, CheckCircle2, ClipboardCheck, ClipboardList, Pencil, Play, ShieldCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { IdentityCard, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { usePlacement, useSimulateSponsorApproved, useStartPlacement } from '../hooks/useInternships'
import type { PlacementTab } from '../types/Internships.types'
import { INTERNSHIPS_PATHS, PLACEMENT_TONE } from '../utils/internshipsUtils'
import { OverviewTab } from './partials/OverviewTab'
import { PlacementFormModal } from './partials/PlacementFormModal'
import { ReviewTab } from './partials/ReviewTab'
import { SupervisorEvaluationsTab } from './partials/SupervisorEvaluationsTab'
import { WeeklyLogsTab } from './partials/WeeklyLogsTab'

const PAGE_TITLE = 'Placement Details'

const TABS: { key: PlacementTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'overview', id: 'tabPlacementOverview', label: 'Overview', icon: <Icon as={ClipboardList} /> },
  { key: 'logs', id: 'tabWeeklyLogs', label: 'Weekly Logs', icon: <Icon as={CalendarDays} /> },
  { key: 'evaluations', id: 'tabSupervisorEvaluations', label: 'Supervisor Evaluations', icon: <Icon as={ClipboardCheck} /> },
  { key: 'review', id: 'tabAdminReview', label: 'Admin Review', icon: <Icon as={ShieldCheck} /> },
]

/**
 * One placement: Overview, Weekly Logs, Supervisor Evaluations and Admin Review. The Admin (Administration group) edits a proposed placement and walks it
 * through the prototype's simulated steps (sponsor approval, start, supervisor confirmations and evaluations, review); a Formator only reads it.
 */
export default function PlacementDetailsPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: placement, isLoading, error } = usePlacement(id)
  const approve = useSimulateSponsorApproved()
  const start = useStartPlacement()
  //#endregion

  //#region States
  const [tab, setTab] = useState<PlacementTab>('overview')
  const [editing, setEditing] = useState(false)
  const [starting, setStarting] = useState(false)
  //#endregion

  //#region Handlers
  const handleApprove = () => {
    if (!placement) return
    approve.mutate(placement.id, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
  }
  const handleStart = () => {
    if (!placement) return
    start.mutate(placement.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setStarting(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setStarting(false) },
    })
  }
  //#endregion

  //#region Render
  if (!id) return <Navigate to={INTERNSHIPS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={placement ? `${PAGE_TITLE} · ${placement.seminarian}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Internships', to: INTERNSHIPS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={placement ? (
          <Show when={placement.canManage} fallback={<Badge tone="neutral">View Only</Badge>}>
            <Row gap={2}>
              <Show when={placement.status === 'Proposed'}>
                <Button id="btnEditPlacement" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit</Button>
                <Button id="btnSimulateSponsorApproved" variant="secondary" startIcon={<Icon as={CheckCircle2} />} loading={approve.isPending} onClick={handleApprove}>Simulate: Sponsor Approved Site</Button>
              </Show>
              <Show when={placement.status === 'Sponsor Approved'}>
                <Button id="btnStartPlacement" startIcon={<Icon as={Play} />} onClick={() => { setStarting(true) }}>Start Placement</Button>
              </Show>
            </Row>
          </Show>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {placement ? (
        <>
          <IdentityCard
            id="cardPlacement"
            title={placement.seminarian}
            subtitle={`${placement.siteName} · ${placement.term}`}
            icon={<Icon as={Briefcase} size="lg" />}
            facts={[{ label: 'Site Type', value: placement.siteType }, { label: 'Supervisor', value: placement.supervisorName }, { label: 'Channel', value: placement.channel }]}
            aside={<Badge tone={PLACEMENT_TONE[placement.status]} dot>{placement.status}</Badge>}
          />
          <ButtonNavbar id="navPlacement" ariaLabel="Choose Section" value={tab} onChange={setTab} items={TABS} />
          <Show when={tab === 'overview'}><OverviewTab placement={placement} /></Show>
          <Show when={tab === 'logs'}><WeeklyLogsTab placement={placement} /></Show>
          <Show when={tab === 'evaluations'}><SupervisorEvaluationsTab placement={placement} /></Show>
          <Show when={tab === 'review'}><ReviewTab placement={placement} /></Show>
          <PlacementFormModal open={editing} placement={placement} onClose={() => { setEditing(false) }} />
          <ConfirmDialog
            id="dlgStartPlacement"
            open={starting}
            title="Start Placement"
            message={`Start the placement of ${placement.seminarian} at ${placement.siteName}? He then logs his hours each week.`}
            confirmLabel="Start Placement"
            confirmIcon={<Icon as={Play} />}
            loading={start.isPending}
            onConfirm={handleStart}
            onCancel={() => { setStarting(false) }}
          />
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
