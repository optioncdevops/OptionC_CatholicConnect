import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { CheckCheck } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useConfirmWeek } from '../../hooks/useInternships'
import type { Placement, WeeklyLog } from '../../types/Internships.types'
import { PLACEMENT_STATUS, hoursText } from '../../utils/internshipsUtils'

const TITLE = 'Weekly Logs'

/** Weekly Logs: the hours the seminarian entered on his own pages and whether they are confirmed; the Admin confirms a week for a supervisor without a login. */
export function WeeklyLogsTab({ placement, logs }: { placement: Placement; logs: WeeklyLog[] }) {
  //#region Hooks
  const { mutate: confirm, isPending } = useConfirmWeek()
  //#endregion

  //#region Columns
  const canConfirm = placement.canManage && (placement.status === PLACEMENT_STATUS.running || placement.status === PLACEMENT_STATUS.finalSubmitted)
  const placementId = placement.id
  const columns = useMemo<ColumnDef<WeeklyLog>[]>(() => [
    { id: 'weekStarting', header: 'Week Starting', accessorKey: 'weekStarting', cell: ({ row }) => formatDate(row.original.weekStarting) },
    { id: 'hours', header: 'Hours', accessorFn: (log) => hoursText(log.hours), meta: { align: 'right' } },
    { id: 'activities', header: 'Activities', accessorFn: (log) => log.activities ?? '' },
    {
      id: 'confirmed',
      header: 'Confirmed',
      accessorFn: (log) => (log.isConfirmed ? 'Yes' : 'Pending'),
      cell: ({ row }) => <Badge tone={row.original.isConfirmed ? 'success' : 'warning'} dot>{row.original.isConfirmed ? (row.original.confirmedByAdmin ? 'Yes (By Admin)' : 'Yes') : 'Pending'}</Badge>,
    },
    actionsColumn<WeeklyLog>((log) => [
      {
        key: 'confirm', id: 'menuItemConfirmWeek', label: 'Confirm Week', icon: <Icon as={CheckCheck} />,
        disabled: !canConfirm || log.isConfirmed, disabledReason: log.isConfirmed ? 'Already Confirmed.' : 'Only The Admin Confirms A Week While The Placement Runs.',
        onSelect: () => {
          confirm({ id: placementId, logId: log.id }, { onSuccess: (result) => { notify.result(TITLE, result) }, onError: (e) => { notify.failure(TITLE, e) } })
        },
      },
    ], (log) => `Week Of ${formatDate(log.weekStarting)}`),
  ], [canConfirm, placementId, confirm])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Alert tone="info" title="Entered By The Seminarian">He adds a log each week on his own pages; it waits for the supervisor's confirmation.</Alert>
      <DataTable
        id="tblWeeklyLogs"
        level="secondary"
        columns={columns}
        data={logs}
        getRowId={(log) => String(log.id)}
        loading={isPending}
        searchable={false}
        exportFileName="weekly-logs"
        emptyTitle="No Weekly Logs Yet"
        emptyDescription="Logs start when the placement is running."
      />
    </Stack>
  )
  //#endregion
}
