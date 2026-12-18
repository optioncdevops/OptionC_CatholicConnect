import { useMemo, useState } from 'react'
import { ArrowRightLeft, Eye, RotateCcw } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { browserTimeZoneId, formatUtcInstantInZone, timeZoneLabel } from '@app/utilities/timeZone'
import { useBishopMessageHistory, useRestoreBishopMessageVersion } from '../../hooks/useBishopMessage'
import type { BishopMessageVersionRow } from '../../types/BishopMessage.types'
import { BISHOP_MESSAGE_CHANGE, BISHOP_MESSAGE_TITLE, toBishopMessageHistoryQuery } from '../../utils/bishopMessageUtils'
import { BishopMessageCompareDrawer } from './BishopMessageCompareDrawer'
import { BishopMessageVersionDrawer } from './BishopMessageVersionDrawer'

export interface BishopMessageHistoryCardProps {
  /** A role that may edit the message may also restore an older version. */
  canRestore: boolean
  /** The current version the page shows; a restore is refused by the API when a newer one was saved meanwhile. */
  currentVersionNo: number | undefined
  /** The time zone of the diocese: the dates and the date filter use it. Null while none is configured (the browser's zone is then used and sent to the API). */
  timeZoneId: string | null | undefined
}

/**
 * The Message History under the editor: every saved version, newest first, in a table paged, searched and filtered by date on the server. A row can be viewed (read only),
 * compared with the version before it, or (for a role that may edit) restored, which writes a new version and keeps the history.
 */
export function BishopMessageHistoryCard({ canRestore, currentVersionNo, timeZoneId }: BishopMessageHistoryCardProps) {
  //#region Hooks
  const restore = useRestoreBishopMessageVersion()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState({ from: '', to: '' })
  const [viewing, setViewing] = useState<number>()
  const [comparing, setComparing] = useState<BishopMessageVersionRow>()
  const [restoring, setRestoring] = useState<BishopMessageVersionRow>()
  //#endregion

  //#region Functions
  const history = useBishopMessageHistory(toBishopMessageHistoryQuery(state, range.from, range.to, timeZoneId ? undefined : browserTimeZoneId()))
  const hasFilters = range.from !== '' || range.to !== '' || state.search.trim() !== ''
  //#endregion

  //#region Handlers
  const handleRange = (next: { from: string; to: string }) => {
    setRange(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleConfirmRestore = () => {
    if (!restoring) return
    restore.mutate({ versionNo: restoring.versionNo, expectedVersionNo: currentVersionNo }, {
      onSuccess: (result) => { notify.result(BISHOP_MESSAGE_TITLE, result); setRestoring(undefined) },
      onError: (error) => { notify.failure(BISHOP_MESSAGE_TITLE, error); setRestoring(undefined) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BishopMessageVersionRow>[]>(() => [
    {
      id: 'versionNo',
      header: 'Version',
      enableSorting: false,
      cell: ({ row }) => (
        <Row gap={2}>
          <Text as="span" weight="semibold">{`v${String(row.original.versionNo)}`}</Text>
          <Show when={row.original.isCurrent}><Badge tone="success">Current</Badge></Show>
        </Row>
      ),
    },
    { id: 'updatedOn', header: 'Updated On', enableSorting: false, cell: ({ row }) => formatUtcInstantInZone(row.original.updatedOn, timeZoneId) },
    { id: 'updatedByName', header: 'Updated By', enableSorting: false, accessorKey: 'updatedByName' },
    {
      id: 'changeSummary',
      header: 'Change Summary',
      enableSorting: false,
      cell: ({ row }) => (
        <Row gap={2}>
          <Show when={row.original.changeType === BISHOP_MESSAGE_CHANGE.restored}><Badge tone="info">Restored</Badge></Show>
          <Text as="span">{row.original.changeSummary ?? '-'}</Text>
        </Row>
      ),
    },
    actionsColumn<BishopMessageVersionRow>((version) => [
      { key: 'view', id: 'menuItemViewVersion', label: 'View', icon: <Icon as={Eye} size="sm" />, onSelect: () => { setViewing(version.versionNo) } },
      { key: 'compare', id: 'menuItemCompareVersion', label: 'Compare', icon: <Icon as={ArrowRightLeft} size="sm" />, onSelect: () => { setComparing(version) } },
      ...(canRestore && !version.isCurrent ? [{ key: 'restore', id: 'menuItemRestoreVersion', label: 'Restore', icon: <Icon as={RotateCcw} size="sm" />, onSelect: () => { setRestoring(version) } }] : []),
    ], (version) => `Version ${String(version.versionNo)}`),
  ], [canRestore, timeZoneId])
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardBishopMessageHistory"
      title="Message History"
      description="View previous updates, compare changes, and track the history of the Bishop's message."
      actions={<Badge tone="primary">{`${String(history.data?.totalCount ?? 0)} ${history.data?.totalCount === 1 ? 'Version' : 'Versions'}`}</Badge>}
    >
      {/* The note, the date filters and the table start at the same edge: the card keeps its padding and the table is embedded in it. */}
      <Stack gap={3}>
        <Show when={timeZoneId}><Text id="txtBishopMessageTimeZone" tone="subtle">{`Dates and times are shown in ${timeZoneLabel(timeZoneId)}.`}</Text></Show>
        <Show when={!timeZoneId}><Alert tone="info" title="Time Zone">{`No diocese time zone is set, so dates follow your browser (${browserTimeZoneId()}). An administrator can set it in General Settings.`}</Alert></Show>
        <Show when={history.error}><Alert tone="danger" title="Message History">{errorMessage(history.error)}</Alert></Show>
        <FilterBar fit>
          <DatePicker name="dtpBishopMessageFrom" label="Updated From" placeholder="Select start date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { handleRange({ ...range, from: from ?? '' }) }} />
          <DatePicker name="dtpBishopMessageTo" label="Updated To" placeholder="Select end date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { handleRange({ ...range, to: to ?? '' }) }} />
          <Show when={range.from !== '' || range.to !== ''}>
            <FilterAction flush><Button id="btnResetBishopMessageFilters" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { handleRange({ from: '', to: '' }) }}>Reset</Button></FilterAction>
          </Show>
        </FilterBar>
        <DataTable
          id="tblBishopMessageHistory"
          embedded
          columns={columns}
          data={history.data?.items ?? []}
          getRowId={(version) => String(version.versionNo)}
          loading={history.isLoading || history.isFetching}
          columnMenu={false}
          emptyTitle={hasFilters ? 'No Matching Updates' : 'No History Available'}
          emptyDescription={hasFilters ? 'No message updates match the selected filters.' : 'Message history will appear here after the first message is saved.'}
          server={{ total: history.data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
      <BishopMessageVersionDrawer versionNo={viewing} timeZoneId={timeZoneId} onClose={() => { setViewing(undefined) }} />
      <BishopMessageCompareDrawer row={comparing} timeZoneId={timeZoneId} onClose={() => { setComparing(undefined) }} />
      <ConfirmDialog
        id="dlgRestoreBishopMessage"
        open={restoring !== undefined}
        title="Restore Bishop's Message?"
        message={`You are about to restore Version ${String(restoring?.versionNo ?? 0)}, saved on ${formatUtcInstantInZone(restoring?.updatedOn, timeZoneId)}. The restored content will become the current message and a new version will be recorded.`}
        confirmLabel="Restore Version"
        cancelLabel="Cancel"
        confirmIcon={<Icon as={RotateCcw} size="sm" />}
        loading={restore.isPending}
        onConfirm={handleConfirmRestore}
        onCancel={() => { setRestoring(undefined) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
