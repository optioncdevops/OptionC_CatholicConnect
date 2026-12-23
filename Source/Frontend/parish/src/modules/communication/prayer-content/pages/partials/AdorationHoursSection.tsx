import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText } from '@app/utilities/valueConvert'
import { useAdorationHours, useDeleteAdorationHour } from '../../hooks/usePrayerContent'
import type { AdorationHourRow } from '../../types/PrayerContent.types'
import { hourLabel, isAccessDenied } from '../../utils/prayerContentUtils'
import { AdorationHourModal } from './AdorationHourModal'

interface AdorationHoursSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The location shown for an hour that has none. */
const DEFAULT_LOCATION = 'Parish Chapel'

/** Adoration Hours in one table (date, time, location, adorers), searched and paged on the server. */
export function AdorationHoursSection({ pageTitle, canWrite }: AdorationHoursSectionProps) {
  //#region Hooks
  const remove = useDeleteAdorationHour()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<AdorationHourRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<AdorationHourRow | null>(null)
  const { data, isLoading, isFetching, error } = useAdorationHours({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search) })
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AdorationHourRow>[]>(() => [
    { id: 'dayDate', header: 'Date', accessorFn: (row) => formatDate(row.dayDate), enableSorting: false },
    { id: 'startHour', header: 'Time', accessorFn: (row) => hourLabel(row.startHour), enableSorting: false },
    { id: 'location', header: 'Location', accessorFn: (row) => row.location?.trim() || DEFAULT_LOCATION, enableSorting: false },
    { id: 'adorers', header: 'Adorers', accessorFn: (row) => intToText(row.adorers), enableSorting: false },
    actionsColumn<AdorationHourRow>((row) => [
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditAdorationHour', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteAdorationHour', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={canWrite && !isAccessDenied(error) ? <Button id="btnAddAdorationHour" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Hours</Button> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblAdorationHours"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="adoration-hours"
          emptyTitle="No Adoration Hours"
          emptyDescription="Add the hours of Eucharistic Adoration members can sign up for."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      {adding ? <AdorationHourModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <AdorationHourModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteAdorationHour"
        open={toDelete !== null}
        title="Delete Adoration Hour"
        message="Are you sure to delete this adoration hour?"
        recordName={toDelete ? `${formatDate(toDelete.dayDate)} ${hourLabel(toDelete.startHour)}` : undefined}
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
