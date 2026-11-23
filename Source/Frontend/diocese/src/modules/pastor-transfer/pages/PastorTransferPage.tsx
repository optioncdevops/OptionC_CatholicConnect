import { useMemo, useState } from 'react'
import { ArrowRightLeft, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Tooltip } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { usePastorTransferList, useTransferParishes, useTransferPastors } from '../hooks/usePastorTransfer'
import type { TransferPastor } from '../types/PastorTransfer.types'
import {
  ALL_PARISHES_LABEL,
  PASTOR_TRANSFER_PATHS,
  PASTOR_TRANSFER_ROLE_OPTIONS,
  NEW_PARISH_PLACEHOLDER,
  SAME_PARISH_LABEL,
  personName,
  toParishOptions,
  toPastorTransferQuery,
  toTransferMoves,
  toTransferReviewRows,
  withTransferRole,
  withTransferTarget,
  type TransferSelection,
} from '../utils/pastorTransferUtils'
import { validatePastorTransfer } from '../validators/PastorTransfer.validator'
import { PastorTransferReviewModal } from './partials/PastorTransferReviewModal'

const PAGE_TITLE = 'Pastor Transfer'

/**
 * Pastor Transfer (legacy `/pastor-transfer`): the diocese's pastors, associate pastors and assistant pastors with the parish each serves, paged, sorted and
 * searched on the server and limited to one parish by the filter. A person is moved by choosing the parish (and the role) in his row; the choices are kept
 * while the list is paged, sorted, searched or filtered, and one Transfer button sends them all, or none when any move is refused. Read/Write only.
 */
export default function PastorTransferPage() {
  //#region Hooks
  const access = useFeatureAccess(PASTOR_TRANSFER_PATHS.list)
  const transfer = useTransferPastors()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [parishFilter, setParishFilter] = useState('')
  const [selection, setSelection] = useState<TransferSelection>(new Map())
  const [confirming, setConfirming] = useState(false)
  const [effectiveDate, setEffectiveDate] = useState('')
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = usePastorTransferList(toPastorTransferQuery(state, parishFilter))
  const { data: parishes, error: parishError } = useTransferParishes()
  const parishOptions = useMemo(() => toParishOptions(parishes ?? []), [parishes])
  const moves = toTransferMoves(selection)
  const reviewRows = useMemo(() => toTransferReviewRows(selection, parishOptions), [selection, parishOptions])
  //#endregion

  //#region Handlers
  const handleFilterChange = (value: string | null) => {
    setParishFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleTransferClick = () => {
    const problem = validatePastorTransfer(moves)
    if (problem) notify.error(PAGE_TITLE, problem)
    else {
      setEffectiveDate(formatLongDate(todayIsoDate()))
      setConfirming(true)
    }
  }

  const handleConfirmTransfer = () => {
    transfer.mutate({ moves }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setSelection(new Map()); setConfirming(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirming(false) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TransferPastor>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorFn: (pastor) => pastor.lastName ?? '-' },
    { id: 'parishName', header: 'Current Parish', accessorFn: (pastor) => pastor.parishName ?? '-' },
    { id: 'roleName', header: 'Current Role', accessorKey: 'roleName' },
    { id: 'dateFrom', header: 'Years In Post', accessorFn: (pastor) => pastor.yearsInPost || '-' },
    ...(access.canWrite
      ? [
          {
            id: 'transferTo',
            header: 'Transfer To',
            enableSorting: false,
            meta: { system: true },
            cell: ({ row }) => (
              <Select
                id={`ddlTransferTo${String(row.original.id)}`}
                label={`Transfer ${personName(row.original)} To`}
                hideLabel
                compact
                clearable={false}
                searchable={false}
                placeholder={NEW_PARISH_PLACEHOLDER}
                options={[{ value: '', label: SAME_PARISH_LABEL }, ...parishOptions]}
                value={selection.get(row.original.id)?.parishId ?? ''}
                onChange={(next) => { setSelection((current) => withTransferTarget(current, row.original, next ?? '')) }}
              />
            ),
          } satisfies ColumnDef<TransferPastor>,
          {
            id: 'transferRole',
            header: 'Role',
            enableSorting: false,
            meta: { system: true },
            cell: ({ row }) => !selection.has(row.original.id) ? <Text tone="subtle">-</Text> : (
              <Select
                id={`ddlTransferRole${String(row.original.id)}`}
                label={`Role Of ${personName(row.original)}`}
                hideLabel
                compact
                clearable={false}
                searchable={false}
                options={PASTOR_TRANSFER_ROLE_OPTIONS}
                value={selection.get(row.original.id)?.roleId ?? String(row.original.roleId)}
                onChange={(next) => { setSelection((current) => withTransferRole(current, row.original, next ?? '')) }}
              />
            ),
          } satisfies ColumnDef<TransferPastor>,
        ]
      : []),
  ], [access.canWrite, parishOptions, selection])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <>
            <Show when={moves.length > 0}>
              <Button id="btnClearTransfers" variant="outline" startIcon={<Icon as={X} />} disabled={transfer.isPending} onClick={() => { setSelection(new Map()) }}>Clear Selection</Button>
            </Show>
            <Tooltip content={moves.length === 0 ? 'Choose a new parish in a pastor row first' : `Review and send ${String(moves.length)} ${moves.length === 1 ? 'move' : 'moves'}`}>
            <Button id="btnTransferPastors" startIcon={<Icon as={ArrowRightLeft} />} disabled={moves.length === 0} loading={transfer.isPending} onClick={handleTransferClick}>{moves.length > 0 ? `Transfer (${String(moves.length)})` : 'Transfer'}</Button>
            </Tooltip>
          </>
        ) : undefined}
      />
      <Show when={error ?? parishError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? parishError)}</Alert>
      </Show>
      <DataTable
        id="tblPastorTransfer"
        filters={<Select id="ddlFilterParish" label="Parish" placeholder={ALL_PARISHES_LABEL} options={parishOptions} value={parishFilter} onChange={handleFilterChange} />}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by first or last name..."
        exportFileName="pastor-transfer"
        emptyTitle="No Pastors Found"
        emptyDescription="Try a different search or parish."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <PastorTransferReviewModal
        open={confirming}
        rows={reviewRows}
        effectiveDate={effectiveDate}
        loading={transfer.isPending}
        onConfirm={handleConfirmTransfer}
        onCancel={() => { setConfirming(false) }}
      />
    </Stack>
  )
  //#endregion
}
