import { useMemo, useState } from 'react'
import { Check, X } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/form'
import { Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, PrimaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useSacramentRequests } from '../../hooks/useSacramentRequests'
import type { SacramentRequestRow } from '../../types/Registration.types'
import { REGISTER_OPTIONS, STATUS_OPTIONS, registerLabel, requestForLabel, requestStatus, toSacramentRequestQuery } from '../../utils/registrationUtils'
import { SacramentDecisionDialog, type SacramentDecision } from './SacramentDecisionDialog'

export interface SacramentRequestsTableProps {
  /** True when the signed-in role may approve and reject (Read/Write on Registrations). */
  canWrite: boolean
  pageTitle: string
}

/**
 * The Sacramental Requests tab of Registrations (legacy "Sacramental Requests"): the requests for a certificate or a correction of a register entry, newest
 * first, paged and searched (prefix of the entry id or of the requester's name) on the server, filtered by register and status. A Read/Write role approves
 * or rejects a request that is still open; the requester is told the decision in a notification.
 */
export function SacramentRequestsTable({ canWrite, pageTitle }: SacramentRequestsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [kind, setKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [toDecide, setToDecide] = useState<{ request: SacramentRequestRow; decision: SacramentDecision } | null>(null)
  const { data, isLoading, isFetching, error } = useSacramentRequests(toSacramentRequestQuery(state, kind, status))
  //#endregion

  //#region Handlers
  const firstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeKind = (value: string | null) => { setKind(value); firstPage() }
  const changeStatus = (value: string | null) => { setStatus(value); firstPage() }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SacramentRequestRow>[]>(() => [
    { id: 'kind', header: 'Register', accessorFn: (row) => registerLabel(row.kind), enableSorting: false },
    { id: 'entryCode', header: 'Entry Id', accessorFn: (row) => row.entryCode ?? '-', enableSorting: false },
    { id: 'personName', header: 'Name', accessorFn: (row) => row.personName ?? '-', enableSorting: false },
    { id: 'requestFor', header: 'Request For', accessorFn: (row) => requestForLabel(row.requestFor), enableSorting: false },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
    { id: 'requestedByName', header: 'Requested By', accessorFn: (row) => row.requestedByName ?? '-', enableSorting: false },
    { id: 'requestedAt', header: 'Requested At', accessorFn: (row) => formatDateTime(row.requestedAt) },
    {
      id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => requestStatus(row.status).label,
      cell: ({ row }) => <Badge tone={requestStatus(row.original.status).tone}>{requestStatus(row.original.status).label}</Badge>,
    },
    { id: 'decisionNote', header: 'Decision Note', accessorFn: (row) => row.decisionNote ?? '', enableSorting: false },
    actionsColumn<SacramentRequestRow>((row) => (canWrite && row.status === 1
      ? [
        { key: 'approve', id: 'menuItemApproveSacramentRequest', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setToDecide({ request: row, decision: 'approve' }) } },
        { key: 'reject', id: 'menuItemRejectSacramentRequest', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setToDecide({ request: row, decision: 'reject' }) } },
      ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard>
        <Grid cols={3}>
          <Select id="filterRegister" label="Register" placeholder="Select register" options={REGISTER_OPTIONS} value={kind} onChange={changeKind} />
          <Select id="filterRequestStatus" label="Status" placeholder="Select status" options={STATUS_OPTIONS} value={status} onChange={changeStatus} />
        </Grid>
      </PrimaryCard>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSacramentRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by entry id or requester"
        exportFileName="sacramental-requests"
        emptyTitle="No Requests Found"
        emptyDescription="Try a different search, register or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SacramentDecisionDialog request={toDecide?.request ?? null} decision={toDecide?.decision ?? 'approve'} pageTitle={pageTitle} onClose={() => { setToDecide(null) }} />
    </Stack>
  )
  //#endregion
}
