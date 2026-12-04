import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteFormationStage, useMemberFormation } from '../../hooks/useMembers'
import type { FormationStage, MemberTabProps } from '../../types/Member.types'
import { MEMBER_PATHS } from '../../utils/memberUtils'

const PAGE_TITLE = 'Member Details'

/**
 * The Formation tab of Member Details: every formation row of the member in date order, edited here (the portal owns the person, RC18): Add Stage, Edit and
 * Delete through `Formation`; the buttons follow the role's right on the Formation feature (the API checks it again).
 */
export function MemberFormationTab({ member }: MemberTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { canWrite } = useFeatureAccess(PORTAL_PATHS.formation)
  const { data, isLoading, isFetching, error } = useMemberFormation(member.id)
  const remove = useDeleteFormationStage()
  //#endregion

  //#region States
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
          { key: 'edit', id: 'menuItemEditFormationStage', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MEMBER_PATHS.editFormationStage, { state: { memberId: member.id, id: row.id, tab: 'formation' } }) } },
          { key: 'delete', id: 'menuItemDeleteFormationStage', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canWrite, member.id, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <SecondaryCard
        id="cardMemberFormation"
        title="Formation"
        actions={canWrite ? <Button id="btnAddFormationStage" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.addFormationStage, { state: { memberId: member.id, tab: 'formation' } }) }}>Add Stage</Button> : undefined}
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
      </SecondaryCard>
      <ConfirmDialog
        id="dlgDeleteFormationStage"
        open={toDelete !== null}
        title="Delete Formation Stage"
        message="Are you sure to delete this Formation Stage? This cannot be undone."
        recordName={toDelete?.formationStageName}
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
