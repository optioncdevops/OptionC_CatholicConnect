import { useMemo } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useFamilyFormationHistory, useFamilyHeadHistory, useFamilyHistory } from '../hooks/useFamilies'
import type { FamilyFormationRecord, FamilyHeadHistory, FamilyTransferHistory } from '../types/Family.types'
import { familyHeadSourceLabel, familyIdFromState } from '../utils/familyUtils'

const PAGE_TITLE = 'Family History'

/**
 * Family History (`/family-history`, the id in `location.state`): the transfer requests and the direct transfers made before phase 16 step E of a family of the signed-in user's parish and the changes of its Head
 * of Family (phase 16 step A), each latest first (bounded lists, bound in the browser). The Back button returns to the list.
 */
export default function FamilyHistoryPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = familyIdFromState(location.state)
  const history = useFamilyHistory(id)
  const headHistory = useFamilyHeadHistory(id)
  const formationHistory = useFamilyFormationHistory(id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyTransferHistory>[]>(() => [
    { id: 'code', header: 'Request Ref', accessorFn: (row) => row.code ?? '-' },
    { id: 'from', header: 'From Parish', accessorFn: (row) => `${row.fromParishName} (${row.fromDioceseName})` },
    { id: 'to', header: 'To Parish', accessorFn: (row) => `${row.toParishName} (${row.toDioceseName})` },
    { id: 'transferDate', header: 'Transfer Date', accessorFn: (row) => formatDate(row.transferDate) },
    { id: 'reason', header: 'Reason', accessorFn: (row) => row.reason ?? '-', enableSorting: false },
    { id: 'initiatedByName', header: 'Initiated By', accessorFn: (row) => row.initiatedByName ?? '-' },
    { id: 'approvedByName', header: 'Approved By', accessorFn: (row) => row.approvedByName ?? '-' },
    { id: 'acceptedByName', header: 'Accepted By', accessorFn: (row) => row.acceptedByName ?? '-' },
    { id: 'statusName', header: 'Status', accessorKey: 'statusName' },
  ], [])

  const headColumns = useMemo<ColumnDef<FamilyHeadHistory>[]>(() => [
    { id: 'effectiveOn', header: 'Effective Date', accessorFn: (row) => formatDate(row.effectiveOn) },
    { id: 'previousHeadName', header: 'Previous Head', accessorFn: (row) => row.previousHeadName ?? '-' },
    { id: 'newHeadName', header: 'New Head', accessorFn: (row) => row.newHeadName ?? '-' },
    { id: 'reason', header: 'Reason', accessorFn: (row) => row.reason ?? '-', enableSorting: false },
    { id: 'source', header: 'Changed Through', accessorFn: (row) => familyHeadSourceLabel(row.source) },
    { id: 'changedByName', header: 'Changed By', accessorFn: (row) => row.changedByName ?? '-' },
    { id: 'changedAt', header: 'Changed At', accessorFn: (row) => formatDateTime(row.changedAt) },
  ], [])

  const formationColumns = useMemo<ColumnDef<FamilyFormationRecord>[]>(() => [
    { id: 'code', header: 'Formation Ref', accessorKey: 'code' },
    { id: 'newFamily', header: 'New Family', accessorFn: (row) => (row.newFamilyCode ? `${row.familyName} (${row.newFamilyCode})` : row.familyName) },
    { id: 'firstMember', header: 'First Member', accessorFn: (row) => `${row.firstMemberName} · ${row.firstPreviousFamilyName} · ${row.firstPreviousParishName}` },
    { id: 'secondMember', header: 'Second Member', accessorFn: (row) => `${row.secondMemberName} · ${row.secondPreviousFamilyName} · ${row.secondPreviousParishName}` },
    { id: 'destination', header: 'Parish Of The New Family', accessorFn: (row) => `${row.destinationParishName} (${row.destinationDioceseName})` },
    { id: 'effectiveOn', header: 'Effective Date', accessorFn: (row) => formatDate(row.effectiveOn) },
    { id: 'approvals', header: 'Approved By', accessorFn: (row) => [row.partnerDecidedByName, row.destinationDecidedByName].filter(Boolean).join(', ') || '-' },
    { id: 'statusName', header: 'Status', accessorKey: 'statusName' },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/families" replace />
  if (history.isLoading || headHistory.isLoading || formationHistory.isLoading) return <PageSpinner />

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
      <PrimaryCard title="Transfer History">
        <DataTable
          id="tblFamilyHistory"
          embedded
          columns={columns}
          data={history.data ?? []}
          getRowId={(row) => String(row.id)}
          searchable={false}
          exportFileName="family-history"
          emptyTitle="No Transfers Found"
          emptyDescription="The family has no transfer request and has not been transferred."
        />
      </PrimaryCard>
      <Show when={headHistory.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(headHistory.error)}</Alert>
      </Show>
      <PrimaryCard title="Head Of Family History">
        <DataTable
          id="tblFamilyHeadHistory"
          embedded
          columns={headColumns}
          data={headHistory.data ?? []}
          getRowId={(row) => String(row.id)}
          searchable={false}
          exportFileName="family-head-history"
          emptyTitle="No Head Of Family Changes Found"
          emptyDescription="The Head of Family of this family has not changed since the history began."
        />
      </PrimaryCard>
      <Show when={formationHistory.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(formationHistory.error)}</Alert>
      </Show>
      <PrimaryCard title="Family Formation History">
        <DataTable
          id="tblFamilyFormationHistory"
          embedded
          columns={formationColumns}
          data={formationHistory.data ?? []}
          getRowId={(row) => String(row.id)}
          searchable={false}
          exportFileName="family-formation-history"
          emptyTitle="No Family Formations Found"
          emptyDescription="No member of this family has formed a new family, and the family was not formed from two members."
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
