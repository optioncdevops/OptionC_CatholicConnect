import { useCallback, useMemo, useState } from 'react'
import { Clock, Pencil, Plus, Trash2, Users } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useAdorationAdorers, useAdorationHours, useDeleteAdorationHour } from '../../hooks/usePrayerContent'
import type { AdorationHourRow } from '../../types/PrayerContent.types'
import { isAccessDenied, hourLabel, sortAdorationHoursGrouped, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { AdorationHourModal } from './AdorationHourModal'
import { ContentPeopleModal } from './ContentPeopleModal'

interface AdorationHoursSectionProps {
  pageTitle: string
  canWrite: boolean
}

/**
 * Adoration Hours: groups hours by date and location, shows Time, Location, and interactive Adorers count opening the roster,
 * and keeps Add Hours for creating a range of slots.
 */
export function AdorationHoursSection({ pageTitle, canWrite }: AdorationHoursSectionProps) {
  //#region Hooks
  const remove = useDeleteAdorationHour()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<AdorationHourRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<AdorationHourRow | null>(null)
  const [adorersOf, setAdorersOf] = useState<AdorationHourRow | null>(null)
  const { data, isLoading, isFetching, error } = useAdorationHours(toPrayerContentQuery(state))
  const groupedItems = useMemo(() => sortAdorationHoursGrouped(data?.items ?? []), [data?.items])
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: AdorationHourRow): RowActionItem[] => [
    ...(canWrite
      ? [
          { key: 'edit', id: 'menuItemEditAdorationHour', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteAdorationHour', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : []),
  ], [canWrite])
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
    { id: 'hour', header: 'Time', accessorFn: (row) => hourLabel(row.startHour) },
    { id: 'location', header: 'Location', accessorFn: (row) => row.location ?? '-', enableSorting: false },
    {
      id: 'adorers',
      header: 'Adorers',
      accessorKey: 'adorers',
      enableSorting: false,
      cell: ({ row }) => (
        <Button
          id={`btnAdorersCount${intToText(row.original.id)}`}
          size="xs"
          variant="secondary"
          startIcon={<Icon as={Users} size="xs" />}
          onClick={() => { setAdorersOf(row.original) }}
        >
          {intToText(row.original.adorers)}
        </Button>
      ),
    },
    actionsColumn<AdorationHourRow>(rowActions, (row) => `${formatDate(row.dayDate)} ${hourLabel(row.startHour)}`),
  ], [rowActions])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardAdorationHours"
          title="Adoration Hours"
          description="Scheduled adoration hours grouped by date and location. Click an adorer count to view sign-ups."
          icon={<Icon as={Clock} />}
          header="band"
          actions={canWrite ? <Button id="btnAddAdorationHour" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Hours</Button> : undefined}
        >
          <DataTable
            id="tblAdorationHours"
            embedded
            columns={columns}
            data={groupedItems}
            getRowId={(row) => String(row.id)}
            groupBy={(row) => `${formatDate(row.dayDate)} · ${row.location?.trim() || 'Parish Chapel'}`}
            loading={isLoading || isFetching}
            exportFileName="adoration-hours"
            emptyTitle="No Adoration Hours"
            emptyDescription="Add the hours of Eucharistic Adoration members can sign up for."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="center" gap={2}>
                  <Stack gap={0}>
                    <Text weight="semibold">{hourLabel(row.startHour)}</Text>
                    <Text size="xs" tone="muted">{row.location ?? 'Parish Chapel'}</Text>
                  </Stack>
                  <Button
                    id={`btnMobileAdorersCount${intToText(row.id)}`}
                    size="xs"
                    variant="secondary"
                    startIcon={<Icon as={Users} size="xs" />}
                    onClick={() => { setAdorersOf(row) }}
                  >
                    {`${intToText(row.adorers)} adorers`}
                  </Button>
                </Row>
                {canWrite ? (
                  <Row justify="end">
                    <RowActionsMenu
                      rowDomId={`tblAdorationHoursRow${intToText(row.id)}`}
                      suffix={intToText(row.id)}
                      rowLabel={`${formatDate(row.dayDate)} ${hourLabel(row.startHour)}`}
                      items={rowActions(row)}
                    />
                  </Row>
                ) : null}
              </Stack>
            )}
          />
        </Card>
      </Show>
      {adding ? <AdorationHourModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <AdorationHourModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      {adorersOf ? <ContentPeopleModal pageTitle={pageTitle} title="Adorers" recordId={adorersOf.id} usePeople={useAdorationAdorers} onClose={() => { setAdorersOf(null) }} /> : null}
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
