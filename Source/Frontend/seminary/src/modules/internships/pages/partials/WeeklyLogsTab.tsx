import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { CheckCheck } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useSimulateLogConfirmed } from '../../hooks/useInternships'
import type { PlacementDetail, WeeklyLog } from '../../types/Internships.types'

const TITLE = 'Weekly Logs'

/** Weekly Logs: the hours the seminarian entered (in Phase 10, My Formation) and whether the supervisor confirmed them; the supervisor's confirmation is simulated here. */
export function WeeklyLogsTab({ placement }: { placement: PlacementDetail }) {
  //#region Hooks
  const { mutate: confirm, isPending } = useSimulateLogConfirmed()
  //#endregion

  //#region Columns
  const canConfirm = placement.canManage && (placement.status === 'Running' || placement.status === 'Final Submitted')
  const placementId = placement.id
  const columns = useMemo<ColumnDef<WeeklyLog>[]>(() => [
    { id: 'week', header: 'Week', accessorKey: 'week' },
    { id: 'dates', header: 'Dates', accessorKey: 'dates' },
    { id: 'hours', header: 'Hours', accessorKey: 'hours', meta: { align: 'right' } },
    {
      id: 'activities',
      header: 'Activities',
      accessorKey: 'activities',
      cell: ({ row }) => <Stack gap={0}><Text>{row.original.activities}</Text><Text size="xs" tone="muted">{row.original.reflection}</Text></Stack>,
    },
    { id: 'confirmed', header: 'Supervisor Confirmed', accessorFn: (log) => (log.confirmed ? 'Yes' : 'Pending'), cell: ({ row }) => <Badge tone={row.original.confirmed ? 'success' : 'warning'} dot>{row.original.confirmed ? 'Yes' : 'Pending'}</Badge> },
    actionsColumn<WeeklyLog>((log) => [
      {
        key: 'confirm', id: 'menuItemSimulateConfirmed', label: 'Simulate: Supervisor Confirmed', icon: <Icon as={CheckCheck} />,
        disabled: !canConfirm || log.confirmed, disabledReason: log.confirmed ? 'Already Confirmed.' : 'Only The Admin Simulates The Supervisor While The Placement Runs.',
        onSelect: () => {
          confirm({ id: placementId, logId: log.id }, { onSuccess: (result) => { notify.result(TITLE, result) }, onError: (e) => { notify.failure(TITLE, e) } })
        },
      },
    ], (log) => `Week ${intToText(log.week)}`),
  ], [canConfirm, placementId, confirm])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Alert tone="info" title="Entered By The Seminarian">He adds a log each week in My Formation; it waits for the supervisor's confirmation.</Alert>
      <DataTable
        id="tblWeeklyLogs"
        columns={columns}
        data={placement.logs}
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
