import { useMemo, useState } from 'react'
import { Ban, Eye } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCancelParishNotification, useParishNotificationList } from '../../hooks/useNotifications'
import type { ParishNotificationSummary } from '../../types/Notification.types'
import { NOTIFICATION_TITLE, parishAudienceText, parishScopeText, toParishNotificationQuery } from '../../utils/notificationUtils'
import { ParishNotificationViewModal } from './ParishNotificationViewModal'

interface ParishNotificationsTabProps {
  /** Whether the user may change notifications (Read/Write on the menu feature). */
  canWrite: boolean
}

/**
 * The notifications the diocese sent to its parishes (Diocese API): paged, sorted (Title, Sent On) and searched (title) on the server, newest
 * first. View opens the notification with its text and parishes; Cancel asks first and is offered to a writer on an active notification only.
 */
export function ParishNotificationsTab({ canWrite }: ParishNotificationsTabProps) {
  //#region Hooks
  const cancel = useCancelParishNotification()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewId, setViewId] = useState<number | null>(null)
  const [toCancel, setToCancel] = useState<ParishNotificationSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useParishNotificationList(toParishNotificationQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmCancel = () => {
    if (!toCancel) return
    cancel.mutate(toCancel.id, {
      onSuccess: (result) => { notify.result(NOTIFICATION_TITLE, result); setToCancel(null) },
      onError: (e) => { notify.failure(NOTIFICATION_TITLE, e); setToCancel(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishNotificationSummary>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startDate', header: 'Start Date', accessorFn: (notification) => formatDate(notification.startDate), enableSorting: false },
    { id: 'endDate', header: 'End Date', accessorFn: (notification) => formatDate(notification.endDate), enableSorting: false },
    { id: 'sentTo', header: 'Sent To', accessorFn: (notification) => parishScopeText(notification), enableSorting: false },
    { id: 'recipientCount', header: 'Recipients', accessorKey: 'recipientCount', enableSorting: false },
    { id: 'parishUsers', header: 'Parish Users', accessorFn: (notification) => parishAudienceText(notification), enableSorting: false },
    { id: 'createdAt', header: 'Sent On', accessorFn: (notification) => formatDate(notification.createdAt) },
    { id: 'createdByName', header: 'Sent By', accessorFn: (notification) => notification.createdByName ?? '', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (notification) => (notification.cancelledAt ? 'Cancelled' : 'Active'),
      cell: ({ row }) => (row.original.cancelledAt ? <Badge tone="danger">Cancelled</Badge> : <Badge tone="success">Active</Badge>),
      enableSorting: false,
    },
    actionsColumn<ParishNotificationSummary>((notification) => [
      { key: 'view', id: 'menuItemViewParishNotification', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(notification.id) } },
      ...(canWrite && !notification.cancelledAt
        ? [{ key: 'cancel', id: 'menuItemCancelParishNotification', label: 'Cancel Notification', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(notification) } }]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishNotifications"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="parish-notifications"
        onRowClick={(row) => { setViewId(row.id) }}
        emptyTitle="No Notifications Found"
        emptyDescription={canWrite ? 'Try a different search, or send the first notification to the parishes.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ParishNotificationViewModal id={viewId} onClose={() => { setViewId(null) }} />
      <ConfirmDialog
        id="dlgCancelParishNotification"
        open={toCancel !== null}
        title="Cancel Notification"
        message="Are you sure to cancel this Notification?"
        recordName={toCancel?.title}
        confirmLabel="Cancel Notification"
        confirmIcon={<Icon as={Ban} />}
        tone="danger"
        loading={cancel.isPending}
        onConfirm={handleConfirmCancel}
        onCancel={() => { setToCancel(null) }}
      />
    </Stack>
  )
  //#endregion
}
