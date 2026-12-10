import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, SecondaryCard, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { valueToText } from '@app/utilities/valueConvert'
import { useServiceRecord } from '../../hooks/useStaffTracking'
import type { StaffRoleHistoryRow } from '../../types/StaffTracking.types'

export interface RoleHistoryTabProps {
  staffId: number
  pageTitle: string
}

/**
 * The Role History tab of Staff Details (feature 3, IN5-5): the person's roles in the institution with their dates (a role change ends a row and adds one), rows of a
 * congregation assignment marked, and the years of service calculated by the server from the same rows with the gaps excluded.
 */
export function RoleHistoryTab({ staffId, pageTitle }: RoleHistoryTabProps) {
  //#region Hooks
  const record = useServiceRecord(staffId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffRoleHistoryRow>[]>(() => [
    { id: 'jobRole', header: 'Job Role', accessorKey: 'jobRoleName' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : 'Current') },
    { id: 'source', header: 'Source', enableSorting: false, cell: ({ row }) => (row.original.isCongregationAssigned ? <Badge tone="info">Congregation</Badge> : <Badge>Institution</Badge>) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={record.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={record.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(record.error)}</Alert>
      </Show>
      <Show when={record.data}>
        <SecondaryCard>
          <Grid cols={3}>
            <Fact id="txtYearsOfService" label="Years Of Service" value={valueToText(record.data?.yearsOfService)} />
            <Fact id="txtFirstDateFrom" label="First Date From" value={formatDate(record.data?.firstDateFrom)} />
            <Fact id="txtServiceIsCurrent" label="Current" value={record.data?.isCurrent ? 'Yes' : 'No'} />
          </Grid>
        </SecondaryCard>
        <DataTable
        level="secondary"
          id="tblStaffRoleHistory"
          columns={columns}
          data={record.data?.roleHistory ?? []}
          getRowId={(row) => String(row.id)}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Role History"
        />
      </Show>
    </Stack>
  )
  //#endregion
}
