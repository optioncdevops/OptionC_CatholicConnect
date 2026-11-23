import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useDeleteWorshipTeam, useWorshipTeams } from '../../hooks/useWorshipPlanner'
import type { WorshipTeamRow } from '../../types/WorshipPlanner.types'

export interface WorshipTeamsTableProps {
  /** The service of the teams; undefined for the parish-level teams. */
  serviceId?: number
  canWrite: boolean
  pageTitle: string
}

/** The teams of the parish or of one service (legacy "Teams And Roles" list): the active and inactive member counts; a team opens in the team form. */
export function WorshipTeamsTable({ serviceId, canWrite, pageTitle }: WorshipTeamsTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  const teams = useWorshipTeams(serviceId)
  const remove = useDeleteWorshipTeam(serviceId)
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<WorshipTeamRow | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WorshipTeamRow>[]>(() => [
    { id: 'name', header: 'Team Name', accessorKey: 'name' },
    { id: 'activeCount', header: 'Active Member Count', accessorKey: 'activeCount' },
    { id: 'inactiveCount', header: 'Inactive Member Count', accessorKey: 'inactiveCount' },
    actionsColumn<WorshipTeamRow>((row) => [
      { key: 'edit', id: canWrite ? 'menuItemEditWorshipTeam' : 'menuItemViewWorshipTeam', label: canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-worship-team', { state: { serviceId, id: row.id } }) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteWorshipTeam', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, canWrite, serviceId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={teams.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(teams.error)}</Alert>
      </Show>
      <SecondaryCard title="Teams" actions={canWrite ? <Button size="sm" id="btnAddWorshipTeam" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-worship-team', { state: { serviceId } }) }}>Add Team</Button> : undefined}>
        <DataTable
          level="tertiary"
          id="tblWorshipTeams"
          columns={columns}
          data={teams.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={teams.isLoading || teams.isFetching}
          searchPlaceholder="Search by team name"
          exportFileName="teams-and-roles"
          emptyTitle="No Teams Found"
          emptyDescription={canWrite ? 'Add the first team.' : 'No teams are recorded.'}
        />
      </SecondaryCard>
      <ConfirmDialog
        id="dlgDeleteWorshipTeam"
        open={toDelete !== null}
        title="Delete Team"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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