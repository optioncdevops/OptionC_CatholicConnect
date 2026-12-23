import { useMemo } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDioceseLeadership } from '../../hooks/useDioceseLeadership'
import type { DioceseLeadershipRow } from '../../types/Diocese.types'
import { leadershipRoleLabel } from '../../utils/dioceseUtils'

export interface LeadershipHistoryCardProps {
  pageTitle: string
  /** Opens the edit dialog of a row; with it the table gets the Edit action (the Diocese Details form passes it for a user who may write). */
  onEdit?: (row: DioceseLeadershipRow) => void
  /** Asks to delete a past row; with it the table gets the Delete action on a past row. */
  onDelete?: (row: DioceseLeadershipRow) => void
}

/**
 * The Leadership History table: every holder, current and past, of the bishop, bishop's secretary, vicar general and administrator offices, in the order the API sends them
 * (current first within each office). On the read-only view it only shows them; on the form the page passes `onEdit` and `onDelete`, and a past holder is added with the Add button
 * of that office's field.
 */
export function LeadershipHistoryCard({ pageTitle, onEdit, onDelete }: LeadershipHistoryCardProps) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useDioceseLeadership()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DioceseLeadershipRow>[]>(() => [
    ...(onEdit
      ? [actionsColumn<DioceseLeadershipRow>((row) => [
          { key: 'edit', id: 'menuItemEditLeadership', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(row) } },
          ...(row.isCurrent || !onDelete ? [] : [{ key: 'delete', id: 'menuItemDeleteLeadership', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(row) } }]),
        ])]
      : []),
    { id: 'role', header: 'Role', accessorFn: (row) => leadershipRoleLabel(row.roleKind), enableSorting: false },
    { id: 'name', header: 'Name', accessorKey: 'personName', enableSorting: false },
    {
      id: 'joinedOn',
      header: 'Start Date',
      enableSorting: false,
      accessorFn: (row) => (row.startDate ? formatDate(row.startDate) : 'Not recorded'),
      cell: ({ row }) => (row.original.startDate ? formatDate(row.original.startDate) : <Text as="span" tone="muted">Not recorded</Text>),
    },
    {
      id: 'endedOn',
      header: 'End Date',
      enableSorting: false,
      accessorFn: (row) => (row.isCurrent ? 'Current' : formatDate(row.endDate)),
      cell: ({ row }) => (row.original.isCurrent ? <Badge tone="success" dot>Current</Badge> : formatDate(row.original.endDate)),
    },
    { id: 'notes', header: 'Notes', enableSorting: false, accessorFn: (row) => row.notes || '-' },
  ], [onEdit, onDelete])
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardLeadershipHistory" title="Leadership History">
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblLeadershipHistory"
          level="secondary"
          columns={columns}
          data={data ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchable={false}
          emptyTitle="No Leadership History"
          emptyDescription={onEdit ? 'Use the + beside an office to add a previous holder.' : 'No leadership history is recorded.'}
        />
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
