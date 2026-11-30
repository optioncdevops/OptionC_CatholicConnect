import { useMemo } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useFamilyHistory } from '../hooks/useFamilies'
import type { FamilyTransferHistory } from '../types/Family.types'
import { familyIdFromState } from '../utils/familyUtils'

const PAGE_TITLE = 'Family History'

/**
 * Family History (`/family-history`, the id in `location.state`): the transfers of a family of the signed-in user's parish, latest first (a
 * bounded list, bound in the browser). The Back button returns to the list.
 */
export default function FamilyHistoryPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = familyIdFromState(location.state)
  const history = useFamilyHistory(id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyTransferHistory>[]>(() => [
    { id: 'transferredAt', header: 'Transferred At', accessorFn: (row) => formatDateTime(row.transferredAt) },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'from', header: 'From', accessorFn: (row) => joinFilled([row.fromParishName, row.fromMissionParishName]) },
    { id: 'to', header: 'To', accessorFn: (row) => joinFilled([row.toParishName, row.toMissionParishName]) },
    { id: 'pastorFeedback', header: 'Pastor Feedback', accessorKey: 'pastorFeedback', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/families" replace />
  if (history.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToFamilies" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/families') }}>Back To Families</Button>}
      />
      <Show when={history.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(history.error)}</Alert>
      </Show>
      <DataTable
        id="tblFamilyHistory"
        columns={columns}
        data={history.data ?? []}
        getRowId={(row) => String(row.id)}
        searchable={false}
        exportFileName="family-history"
        emptyTitle="No Transfers Found"
        emptyDescription="The family has not been transferred."
      />
    </Stack>
  )
  //#endregion
}
