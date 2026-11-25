import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteFormationStage, useMemberFormation } from '../../hooks/useMembers'
import type { FormationStage, MemberTabProps } from '../../types/Member.types'
import { FormationStageModal } from './FormationStageModal'

const PAGE_TITLE = 'Member Details'

/** The dialog state of the tab: closed, adding a row or editing one. */
type StageDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; row: FormationStage }

/**
 * The Formation tab of Member Details: every formation row of the member in date order, edited here (the portal owns the person, RC18): Add Stage, Edit and
 * Delete through `Formation`; the buttons follow the role's right on the Formation feature (the API checks it again).
 */
export function MemberFormationTab({ member }: MemberTabProps) {
  //#region Hooks
  const { canWrite } = useFeatureAccess(PORTAL_PATHS.formation)
  const { data, isLoading, isFetching, error } = useMemberFormation(member.id)
  const remove = useDeleteFormationStage()
  //#endregion

  //#region States
  const [dialog, setDialog] = useState<StageDialog>({ mode: 'closed' })
  const [toDelete, setToDelete] = useState<FormationStage | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FormationStage>[]>(() => [
    { id: 'stage', header: 'Stage', accessorKey: 'formationStageName', enableSorting: false },
    { id: 'institution', header: 'Institution', accessorKey: 'institution', enableSorting: false },
    { id: 'headOfInstitution', header: 'Head Of Institution', accessorKey: 'headOfInstitution', enableSorting: false },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom), enableSorting: false },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    { id: 'place', header: 'Place', accessorFn: (row) => row.place ?? '-', enableSorting: false },
    ...(canWrite
      ? [actionsColumn<FormationStage>((row) => [
          { key: 'edit', id: 'menuItemEditFormationStage', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', row }) } },
          { key: 'delete', id: 'menuItemDeleteFormationStage', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PrimaryCard
        id="cardMemberFormation"
        title="Formation"
        actions={canWrite ? <Button id="btnAddFormationStage" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Add Stage</Button> : undefined}
      >
        <DataTable
          level="tertiary"
          id="tblMemberFormation"
          columns={columns}
          data={data?.stages ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Formation Recorded"
          emptyDescription={canWrite ? 'Add the first formation stage.' : 'No formation stage has been recorded.'}
        />
      </PrimaryCard>
      <Show when={dialog.mode !== 'closed'}>
        <FormationStageModal memberId={member.id} stage={dialog.mode === 'edit' ? dialog.row : undefined} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteFormationStage"
        open={toDelete !== null}
        title="Delete Formation Stage"
        message={`Delete The Stage ${toDelete ? toDelete.formationStageName : ''}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
