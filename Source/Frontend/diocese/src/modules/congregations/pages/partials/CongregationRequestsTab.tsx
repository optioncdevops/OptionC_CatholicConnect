import { useMemo, useState } from 'react'
import { Undo2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCongregationRequests, useWithdrawCongregationRequest } from '../../hooks/useCongregations'
import type { CongregationRequestSummary } from '../../types/Congregation.types'
import { CANONICAL_RIGHT_OPTIONS, INSTITUTE_FORM_OPTIONS, REQUEST_STATUS_OPTIONS, REQUEST_STATUS_PENDING, clericalText, requestStatusTone, statedText, statusText, toCongregationListQuery, type CongregationKindConfig } from '../../utils/congregationUtils'

export interface CongregationRequestsTabProps {
  kind: CongregationKindConfig
  canWrite: boolean
}

/** The My Requests tab: the diocese's requests of the type (pending first, newest first), paged on the server, with a Status filter and Withdraw on a pending request. */
export function CongregationRequestsTab({ kind, canWrite }: CongregationRequestsTabProps) {
  //#region Hooks
  const withdraw = useWithdrawCongregationRequest(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [toWithdraw, setToWithdraw] = useState<CongregationRequestSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationRequests(kind, toCongregationListQuery(state, status))
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmWithdraw = () => {
    if (!toWithdraw) return
    withdraw.mutate(toWithdraw.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToWithdraw(null) },
      onError: (e) => { notify.failure(kind.title, e); setToWithdraw(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationRequestSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'abbreviation', header: 'Abbreviation', accessorFn: (row) => row.abbreviation ?? '-', enableSorting: false },
    { id: 'provinceName', header: 'Province', accessorFn: (row) => row.provinceName ?? '-', enableSorting: false },
    { id: 'canonicalRight', header: 'Canonical Right', accessorFn: (row) => statedText(CANONICAL_RIGHT_OPTIONS, row.canonicalRight), enableSorting: false },
    { id: 'instituteForm', header: 'Form', accessorFn: (row) => statedText(INSTITUTE_FORM_OPTIONS, row.instituteForm), enableSorting: false },
    ...(kind.key === 'men' ? [{ id: 'isClerical', header: 'Clerical Or Lay', accessorFn: (row: CongregationRequestSummary) => clericalText(row.isClerical) || '-', enableSorting: false }] : []),
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(REQUEST_STATUS_OPTIONS, row.status),
      cell: ({ row }) => <Badge tone={requestStatusTone(row.original.status)} dot>{statusText(REQUEST_STATUS_OPTIONS, row.original.status)}</Badge>,
    },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatDate(row.requestedAt) },
    { id: 'reviewedAt', header: 'Reviewed On', accessorFn: (row) => formatDate(row.reviewedAt), enableSorting: false },
    { id: 'reviewNote', header: 'Note', accessorFn: (row) => row.reviewNote ?? '-', enableSorting: false },
    { id: 'congregationName', header: 'Congregation', accessorFn: (row) => row.congregationName ?? '-', enableSorting: false },
    ...(canWrite
      ? [actionsColumn<CongregationRequestSummary>((row) => (row.status === REQUEST_STATUS_PENDING
          ? [{ key: 'withdraw', id: `menuItemWithdraw${kind.label}CongregationRequest`, label: 'Withdraw', icon: <Icon as={Undo2} />, tone: 'danger' as const, onSelect: () => { setToWithdraw(row) } }]
          : []))]
      : []),
  ], [canWrite, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}RequestStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...REQUEST_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}CongregationRequests`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name..."
        exportFileName={`${kind.exportFileName}-requests`}
        emptyTitle="No Requests Found"
        emptyDescription="Try a different search or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgWithdraw${kind.label}CongregationRequest`}
        open={toWithdraw !== null}
        title="Withdraw Request"
        message={`Withdraw The Request For ${toWithdraw?.name ?? 'This Congregation'}?`}
        confirmLabel="Withdraw"
        tone="danger"
        loading={withdraw.isPending}
        onConfirm={handleConfirmWithdraw}
        onCancel={() => { setToWithdraw(null) }}
      />
    </Stack>
  )
  //#endregion
}
