import { useCallback, useState } from 'react'
import { ArrowLeft, Plus } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormSection } from '@app/components/formControls'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteMassSchedule, useMassChurches, useMassScheduleRows } from '../hooks/useMassSchedule'
import type { MassScheduleRow } from '../types/MassSchedule.types'
import { massScheduleStateFrom } from '../utils/massScheduleUtils'
import { MassPlacesCard } from './partials/MassPlacesCard'
import { MassScheduleTable } from './partials/MassScheduleTable'

const PAGE_TITLE = 'Edit Mass Schedule'

/**
 * The schedule of one church with its management (legacy `edit-mass-schedule`): add a schedule, edit or delete one (a schedule is every row of its times),
 * and the places of the parish. The church comes in `location.state`; a role that may only read is sent to the read-only page.
 */
export default function MassScheduleManagePage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const route = massScheduleStateFrom(state)
  const access = useFeatureAccess('/mass-schedule')
  const churches = useMassChurches()
  const rows = useMassScheduleRows(route?.churchId ?? 0)
  const remove = useDeleteMassSchedule()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<MassScheduleRow | null>(null)
  //#endregion

  //#region Handlers
  const churchId = route?.churchId ?? 0
  const edit = useCallback((row: MassScheduleRow) => { void navigate('/edit-mass-schedule-entry', { state: { churchId, id: row.scheduleId } }) }, [navigate, churchId])
  const askDelete = useCallback((row: MassScheduleRow) => { setToDelete(row) }, [])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.scheduleId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  if (!route) return <Navigate to="/mass-schedule" replace />
  if (!access.canWrite) return <Navigate to="/view-mass-schedule" state={{ churchId: route.churchId }} replace />
  const church = churches.data?.find((item) => item.id === route.churchId)
  const error = rows.error ?? churches.error

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={church?.name}
        actions={
          <Row gap={2}>
            <Button id="btnBackToList" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/mass-schedule') }}>Back</Button>
            <Button id="btnAddMassSchedule" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-mass-schedule-entry', { state: { churchId: route.churchId } }) }}>Add Schedule</Button>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PagePanel>
        <FormSection id="sectionMassSchedule" title="Schedule" level="secondary">
          <MassScheduleTable
            id="tblMassSchedule"
            rows={rows.data ?? []}
            loading={rows.isLoading || rows.isFetching}
            onEdit={edit}
            onDelete={askDelete}
            emptyDescription="Add the first schedule of this church."
          />
        </FormSection>
        <MassPlacesCard canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
      </PagePanel>
      <ConfirmDialog
        id="dlgDeleteMassSchedule"
        open={toDelete !== null}
        title="Delete Schedule"
        message="Are you sure to delete this Schedule? All its times are deleted too. This cannot be undone."
        recordName={toDelete?.typeName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}