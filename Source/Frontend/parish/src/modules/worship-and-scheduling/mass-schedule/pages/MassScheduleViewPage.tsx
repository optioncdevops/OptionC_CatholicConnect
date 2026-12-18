import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useMassChurches, useMassScheduleRows } from '../hooks/useMassSchedule'
import { massScheduleStateFrom } from '../utils/massScheduleUtils'
import { MassScheduleTable } from './partials/MassScheduleTable'

const PAGE_TITLE = 'View Mass Schedule'

/** The read-only schedule of one church (legacy `view-mass-schedule`); the church comes in `location.state`. */
export default function MassScheduleViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const route = massScheduleStateFrom(state)
  const churches = useMassChurches()
  const rows = useMassScheduleRows(route?.churchId ?? 0)
  //#endregion

  //#region Render
  if (!route) return <Navigate to="/mass-schedule" replace />
  const church = churches.data?.find((item) => item.id === route.churchId)
  const error = rows.error ?? churches.error

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={church?.name}
        actions={<Button id="btnBackToList" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/mass-schedule') }}>Back</Button>}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PagePanel>
        <MassScheduleTable id="tblMassSchedule" rows={rows.data ?? []} loading={rows.isLoading || rows.isFetching} emptyDescription="No mass schedule is recorded for this church." />
      </PagePanel>
    </Stack>
  )
  //#endregion
}