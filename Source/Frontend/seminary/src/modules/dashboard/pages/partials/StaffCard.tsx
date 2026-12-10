import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { PrimaryCard } from '@app/components/ui'
import { CardLink } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { DashboardStaff } from '../../types/Dashboard.types'
import { DASHBOARD_PATHS } from '../../utils/dashboardUtils'

/** Staff: the first active staff members by name with their roles and permission groups (read only); the full list is on Staff Rights. */
export function StaffCard({ staff, total }: { staff: DashboardStaff[]; total: number }) {
  //#region Columns
  const columns = useMemo<ColumnDef<DashboardStaff>[]>(() => [
    { id: 'staffName', header: 'Name', accessorKey: 'staffName' },
    { id: 'roles', header: 'Role', accessorKey: 'roles' },
    { id: 'permissionGroups', header: 'Permission Groups', accessorFn: (row) => row.permissionGroups || '-' },
    { id: 'startDate', header: 'Start Date', accessorKey: 'startDate', cell: ({ row }) => formatDate(row.original.startDate) },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="cardStaff"
      title="Staff"
      description={`${intToText(staff.length)} of ${intToText(total)} active staff members.`}
      actions={<CardLink id="lnkStaffRights" to={DASHBOARD_PATHS.staff} arrow outline description="View all staff">View All</CardLink>}
    >
      <DataTable id="tblDashboardStaff" columns={columns} data={staff} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Staff" />
    </PrimaryCard>
  )
  //#endregion
}
