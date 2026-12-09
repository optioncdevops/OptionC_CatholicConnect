import { useEffect, useState, type ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Briefcase, CalendarDays, CheckCircle2, ClipboardCheck, ClipboardList, Pencil, Play, Save, ShieldCheck, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormTextField } from '@app/components/formControls'
import { IdentityCard, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon, Modal, PageSpinner } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePlacement, useRecordSiteApproval, useStartPlacement } from '../hooks/useInternships'
import type { PlacementTab, SponsorApprovalValues } from '../types/Internships.types'
import { INTERNSHIPS_PATHS, PLACEMENT_STATUS, methodLabel, placementStatusLabel, placementTone, termLabel } from '../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, sponsorApprovalSchema } from '../validators/Internships.validator'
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

const EMPTY_APPROVAL: SponsorApprovalValues = { approvedBy: '', approvedOn: '' }

/**
 * One placement: Overview, Weekly Logs, Supervisor Evaluations and Admin Review. The Admin (Administration group) edits a proposed placement, records the sponsor's
 * approval of the site and starts the placement; a Formator only reads it.
 */
export default function PlacementDetailsPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = usePlacement(id)
  const approve = useRecordSiteApproval()
  const start = useStartPlacement()
  //#endregion

  //#region States
  const [tab, setTab] = useState<PlacementTab>('overview')
  const [editing, setEditing] = useState(false)
  const [approving, setApproving] = useState(false)
  const [starting, setStarting] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SponsorApprovalValues>({ resolver: zodResolver(sponsorApprovalSchema), mode: 'onBlur', defaultValues: EMPTY_APPROVAL })
  //#endregion

  //#region Effects
  useEffect(() => { if (approving) reset(EMPTY_APPROVAL) }, [approving, reset])
  //#endregion

  //#region Handlers
  const placement = detail?.placement ?? null
  const submitApproval = handleSubmit((values) => {
    if (!placement) return
    approve.mutate({ id: placement.id, approvedBy: values.approvedBy.trim(), approvedOn: values.approvedOn }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setApproving(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, (errors) => { notify.error('Record Sponsor Approval', collectFieldErrorMessages(errors)) })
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
        title={placement ? `${PAGE_TITLE} · ${placement.seminarianName}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Internships', to: INTERNSHIPS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={placement ? (
          <Show when={placement.canManage} fallback={<Badge tone="neutral">View Only</Badge>}>
            <Row gap={2}>
              <Show when={placement.status === PLACEMENT_STATUS.proposed}>
                <Button id="btnEditPlacement" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit</Button>
                <Button id="btnRecordSponsorApproval" variant="secondary" startIcon={<Icon as={CheckCircle2} />} onClick={() => { setApproving(true) }}>Record Sponsor Approval</Button>
              </Show>
              <Show when={placement.status === PLACEMENT_STATUS.sponsorApproved}>
                <Button id="btnStartPlacement" startIcon={<Icon as={Play} />} onClick={() => { setStarting(true) }}>Start Placement</Button>
              </Show>
            </Row>
          </Show>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {detail && placement ? (
        <>
          <PagePanel>
            <IdentityCard
              id="cardPlacement"
              title={placement.seminarianName}
              subtitle={[placement.siteName, termLabel(placement.term)].filter(Boolean).join(' · ')}
              icon={<Icon as={Briefcase} size="lg" />}
              facts={[{ label: 'Site Type', value: placement.typeName }, { label: 'Supervisor', value: placement.supervisorName ?? '' }, { label: 'Evaluation Method', value: methodLabel(placement.evaluationMethod) }]}
              aside={<Badge tone={placementTone(placement.status)} dot>{placementStatusLabel(placement.status)}</Badge>}
            />
            <ButtonNavbar id="navPlacement" ariaLabel="Choose Section" value={tab} onChange={setTab} items={TABS} />
            <Show when={tab === 'overview'}><OverviewTab placement={placement} history={detail.history} /></Show>
            <Show when={tab === 'logs'}><WeeklyLogsTab placement={placement} logs={detail.logs} /></Show>
            <Show when={tab === 'evaluations'}><SupervisorEvaluationsTab placement={placement} evaluations={detail.evaluations} items={detail.items} /></Show>
            <Show when={tab === 'review'}><ReviewTab placement={placement} evaluations={detail.evaluations} /></Show>
          </PagePanel>
          <PlacementFormModal open={editing} placement={placement} onClose={() => { setEditing(false) }} />
          <Modal
            id="dlgSponsorApproval"
            open={approving}
            onClose={() => { setApproving(false) }}
            title="Record Sponsor Approval"
            description={`The sponsor's approval of ${placement.siteName}.`}
            footer={(
              <>
                <Button id="btnSaveSponsorApproval" type="submit" form="formSponsorApproval" startIcon={<Icon as={Save} />} loading={approve.isPending}>Save</Button>
                <Button id="btnCancelSponsorApproval" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setApproving(false) }}>Cancel</Button>
              </>
            )}
          >
            <Form id="formSponsorApproval" onSubmit={(e) => { void submitApproval(e) }}>
              <FormGrid cols={2}>
                <FormTextField control={control} id="txtApprovedBy" name="approvedBy" label="Approved By" placeholder="Enter approved by" maxLength={INTERNSHIP_FIELD_LIMITS.name} autoFocus required />
                <FormTextField control={control} id="dtpApprovedOn" name="approvedOn" label="Approved On" type="date" placeholder="Select approved on" max={todayIsoDate()} required />
              </FormGrid>
            </Form>
          </Modal>
          <ConfirmDialog
            id="dlgStartPlacement"
            open={starting}
            title="Start Placement"
            message="Are you sure to start this placement? The seminarian then logs the hours each week."
            recordName={placement.siteName}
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
