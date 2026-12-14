import { useMemo, useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useSacramentApplicationList, useSacramentApplicationOptions } from '../hooks/useSacramentApplications'
import type { SacramentApplicationRow } from '../types/SacramentApplication.types'
import {
  SACRAMENT_APPLICATION_STATUS_FILTERS, SACRAMENT_KIND_FILTERS, sacramentApplicationStatusLabel, sacramentApplicationStatusTone, sacramentKindLabel, toSacramentApplicationQuery,
} from '../utils/sacramentApplicationUtils'
import { NewSacramentApplicationModal } from './partials/NewSacramentApplicationModal'

const PAGE_TITLE = 'Sacrament Applications'

/**
 * Sacrament Applications (`/sacrament-applications`, menu "My Family", feature 312, script 877): the applications of the member's family for Baptism, First Holy
 * Communion or Confirmation, paged, searched and filtered on the server. Only the Head of Family applies (New Application, for a member other than the head);
 * the parish office approves or rejects, and the member reads the decision and its note here.
 */
export default function SacramentApplicationsPage() {
  //#region Hooks
  const access = useFeatureAccess('/sacrament-applications')
  const options = useSacramentApplicationOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [kindFilter, setKindFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [newOpen, setNewOpen] = useState(false)
  const { data, isLoading, isFetching, error } = useSacramentApplicationList(toSacramentApplicationQuery(state, kindFilter, statusFilter))
  const isHead = access.canWrite && options.data?.isHead === true
  const canApply = isHead && (options.data?.members.length ?? 0) > 0
  //#endregion

  //#region Handlers
  const selectKind = (value: string | null) => {
    setKindFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SacramentApplicationRow>[]>(() => [
    { id: 'requestedAt', header: 'Applied On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    { id: 'memberName', header: 'Member', accessorKey: 'memberName', enableSorting: false },
    { id: 'kind', header: 'Sacrament', accessorFn: (row) => sacramentKindLabel(row.kind), enableSorting: false },
    { id: 'preferredDate', header: 'Preferred Date', accessorFn: (row) => formatDate(row.preferredDate), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => sacramentApplicationStatusLabel(row.status), enableSorting: false, cell: ({ row }) => <Badge tone={sacramentApplicationStatusTone(row.original.status)} dot>{sacramentApplicationStatusLabel(row.original.status)}</Badge> },
    { id: 'isReceived', header: 'Recorded', accessorFn: (row) => (row.isReceived ? 'Yes' : 'No'), enableSorting: false },
    { id: 'notes', header: 'Notes', accessorFn: (row) => row.notes ?? '-', enableSorting: false },
    { id: 'decisionNote', header: 'Parish Note', accessorFn: (row) => row.decisionNote ?? '-', enableSorting: false },
    { id: 'requestedByName', header: 'Applied By', accessorFn: (row) => row.requestedByName ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Apply for Baptism, First Holy Communion or Confirmation of a member of your family and follow the parish's decision."
        actions={
          <Show when={canApply}>
            <Button id="btnNewSacramentApplication" startIcon={<Icon as={Plus} />} onClick={() => { setNewOpen(true) }}>New Application</Button>
          </Show>
        }
      />
      <Show when={access.canWrite && options.data?.isHead === false}>
        <Alert tone="info" title="Head Of Family Only">Only the head of your family can apply for a sacrament. You can follow your family's applications here.</Alert>
      </Show>
      <Show when={isHead && !canApply}>
        <Alert tone="info" title="No Family Members">There is no other member in your family to apply for. A sacrament is applied for a member of your family other than you.</Alert>
      </Show>
      <FilterBar>
        <Select id="filterSacramentApplicationKind" label="Filter By Sacrament" placeholder="All sacraments" value={kindFilter} options={SACRAMENT_KIND_FILTERS} onChange={selectKind} />
        <Select id="filterSacramentApplicationStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={SACRAMENT_APPLICATION_STATUS_FILTERS} onChange={selectStatus} />
      </FilterBar>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <DataTable
        id="tblSacramentApplications"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="sacrament-applications"
        emptyTitle="No Sacrament Applications"
        emptyDescription={canApply ? 'Apply for a sacrament with New Application.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <NewSacramentApplicationModal open={newOpen} members={options.data?.members ?? []} pageTitle={PAGE_TITLE} onClose={() => { setNewOpen(false) }} />
    </Stack>
  )
  //#endregion
}
