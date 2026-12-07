import { useMemo, useState } from 'react'
import { ChevronDown, ChevronRight, CirclePause, Pencil, Repeat, Square } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { FormPanelSection } from '@app/components/form/FormPanel'
import { Show, Stack } from '@app/components/layout'
import { Alert, Icon, IconButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRecurringGiving } from '../../hooks/useGiving'
import type { RecurringGiving } from '../../types/Giving.types'
import { eventOrOrganization, frequencyLabel, orDash, toPageQuery } from '../../utils/givingUtils'
import { PAY_AS_IDS } from '../../validators/Giving.validator'
import { InstalmentsTable } from './InstalmentsTable'

interface RecurringGivingTableProps {
  /** Donor Type: 1 the caller's own schedules, 2 those of his groups. */
  donorTypeId: string
  /** True for the active schedules (Edit and Stop), false for the inactive ones (stopped or finished). */
  isActive: boolean
  pageTitle: string
  /** False when the donor may only read: no Edit or Stop. */
  canWrite: boolean
  onEdit: (row: RecurringGiving) => void
  onStop: (row: RecurringGiving) => void
}

/**
 * One list of My Giving, Recurring Transaction (legacy "Active Recurring Transactions" / "Inactive Recurring Transactions"): the caller's
 * schedules, paged, sorted (`from`, the default newest first, `event`, `until`, `amount`, `frequency`) and searched (event name) on the server.
 * Each schedule expands to its instalments (funded ones included). An active schedule has Edit (Make Donation in edit mode) and Stop.
 * Drawn as a titled section of the page panel (icon, bold title, rule), not a card of its own inside it, and `flush`: the panel already pads it (owner
 * request 2026-12-07).
 */
export function RecurringGivingTable({ donorTypeId, isActive, pageTitle, canWrite, onEdit, onStop }: RecurringGivingTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [expanded, setExpanded] = useState<readonly number[]>([])
  const { data, isLoading, isFetching, error } = useRecurringGiving({ ...toPageQuery(state), donorTypeId: toPositiveInt(donorTypeId) ?? 1, isActive })
  const isGroup = donorTypeId === PAY_AS_IDS.group
  const name = isActive ? 'Active' : 'Inactive'
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<RecurringGiving>[]>(() => {
    const expand: ColumnDef<RecurringGiving> = {
      id: 'expand',
      header: 'Instalments',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => {
        const open = expanded.includes(row.original.scheduleId)
        return (
          <IconButton
            id={`ibtnInstalments${name}${row.id}`}
            label={open ? 'Hide Instalments' : 'Show Instalments'}
            size="sm"
            aria-expanded={open}
            icon={<Icon as={open ? ChevronDown : ChevronRight} />}
            onClick={() => {
              const scheduleId = row.original.scheduleId
              setExpanded((current) => (current.includes(scheduleId) ? current.filter((key) => key !== scheduleId) : [...current, scheduleId]))
            }}
          />
        )
      },
    }
    const action = actionsColumn<RecurringGiving>((row) => [
      { key: 'edit', id: 'menuItemEditRecurring', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(row) } },
      { key: 'stop', id: 'menuItemStopRecurring', label: 'Stop', icon: <Icon as={Square} />, tone: 'danger', onSelect: () => { onStop(row) } },
    ])
    return [
      expand,
      ...(isActive && canWrite ? [action] : []),
      { id: 'event', header: 'Event Name', accessorFn: (row) => eventOrOrganization(row) },
      ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: RecurringGiving) => orDash(row.groupName), enableSorting: false }] : []),
      { id: 'frequency', header: 'Donation Frequency', accessorFn: (row) => frequencyLabel(row.donationFrequency) },
      { id: 'from', header: 'Start Date', accessorFn: (row) => formatDate(row.effectiveFrom) },
      { id: 'until', header: 'End Date', accessorFn: (row) => formatDate(row.authorizedUntil) },
      ...(isActive
        ? [{ id: 'next', header: 'Next Instalment', accessorFn: (row: RecurringGiving) => formatDate(row.nextInstalmentOn), enableSorting: false }]
        : [
            { id: 'stoppedOn', header: 'Stopped On', accessorFn: (row: RecurringGiving) => formatDate(row.stoppedOn), enableSorting: false },
            { id: 'stopComment', header: 'Comments', accessorFn: (row: RecurringGiving) => orDash(row.stopComment), enableSorting: false },
          ]),
      { id: 'paid', header: 'Paid Instalments', accessorFn: (row) => `${String(row.paidCount)} / ${String(row.instalmentCount)}`, enableSorting: false, meta: { align: 'right' } },
      { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
    ]
  }, [canWrite, expanded, isActive, isGroup, name, onEdit, onStop])
  //#endregion

  //#region Render
  return (
    <FormPanelSection flush id={`section${name}Recurring`} icon={<Icon as={isActive ? Repeat : CirclePause} />} title={`${name} Recurring Transactions`}>
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          level="secondary"
          id={`tbl${name}Recurring`}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.scheduleId)}
          loading={isLoading || isFetching}
          exportFileName={isActive ? 'active-recurring-transactions' : 'inactive-recurring-transactions'}
          emptyTitle={`No ${name} Recurring Transactions`}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          renderSubRow={(row) => (expanded.includes(row.scheduleId) ? <InstalmentsTable scheduleId={row.scheduleId} instalments={row.instalments} /> : null)}
        />
      </Stack>
    </FormPanelSection>
  )
  //#endregion
}
