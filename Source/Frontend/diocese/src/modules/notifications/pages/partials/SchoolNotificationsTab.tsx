import { useMemo, useState } from 'react'
import { Ban, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCancelNotification, useNotificationList } from '../../hooks/useNotifications'
import type { NotificationSummary } from '../../types/Notification.types'
import { NOTIFICATION_PATHS, NOTIFICATION_TITLE } from '../../utils/notificationUtils'

interface SchoolNotificationsTabProps {
  /** Whether the user may change notifications (Read/Write on the menu feature). */
  canWrite: boolean
}

/**
 * The notifications the signed-in user sent to the schools through the legacy school system (legacy `/notification-list`). The legacy API
 * cannot page, so the whole list comes at once and the table pages, sorts and searches in the browser (client mode). Edit opens the form;
 * Cancel asks first and is not offered on a cancelled notification.
 */
export function SchoolNotificationsTab({ canWrite }: SchoolNotificationsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useNotificationList()
  const cancel = useCancelNotification()
  //#endregion

  //#region States
  const [toCancel, setToCancel] = useState<NotificationSummary | null>(null)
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
  const columns = useMemo<ColumnDef<NotificationSummary>[]>(() => [
    { id: 'subject', header: 'Subject', accessorKey: 'subject' },
    { id: 'startDate', header: 'Start Date', accessorKey: 'startDate', cell: ({ row }) => formatDate(row.original.startDate) },
    { id: 'endDate', header: 'End Date', accessorKey: 'endDate', cell: ({ row }) => formatDate(row.original.endDate) },
    { id: 'schools', header: 'Schools', accessorKey: 'schools', enableSorting: false },
    { id: 'schoolUsers', header: 'School Users', accessorKey: 'schoolUsers', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (notification) => (notification.isCancelled ? 'Cancelled' : 'Active'),
      cell: ({ row }) => (row.original.isCancelled ? <Badge tone="danger">Cancelled</Badge> : <Badge tone="success">Active</Badge>),
    },
    actionsColumn<NotificationSummary>((notification) => (canWrite && !notification.isCancelled
      ? [
          { key: 'edit', id: 'menuItemEditNotification', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(NOTIFICATION_PATHS.edit, { state: { id: notification.id } }) } },
          { key: 'cancel', id: 'menuItemCancelNotification', label: 'Cancel Notification', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(notification) } },
        ]
      : [])),
  ], [navigate, canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblNotifications"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by subject or schools..."
        exportFileName="notifications"
        emptyTitle="No Notifications Found"
        emptyDescription="Notifications you sent that ended more than a week ago are not listed."
      />
      <ConfirmDialog
        id="dlgCancelNotification"
        open={toCancel !== null}
        title="Cancel Notification"
        message={`Are you sure that you want to cancel ${toCancel?.subject ?? 'this notification'}?`}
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
