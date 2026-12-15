import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Row, Show } from '@app/components/layout'
import { Badge, Modal } from '@app/components/ui'
import type { MyHouseholdFamily, MyHouseholdMember } from '../../types/MyHousehold.types'
import { myHouseholdStatusLabel, myHouseholdStatusTone } from '../../utils/myHouseholdUtils'

export interface HouseholdFamilyMembersDialogProps {
  /** The family whose members are shown; null keeps the dialog closed. */
  family: MyHouseholdFamily | null
  /** The members of that family (already loaded with the families). */
  members: MyHouseholdMember[]
  onClose: () => void
}

/** "Family Members": the members of one family of the household, read only (name, relationship, head flags, status). */
export function HouseholdFamilyMembersDialog({ family, members, onClose }: HouseholdFamilyMembersDialogProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<MyHouseholdMember>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'flags', header: 'Role', enableSorting: false, cell: ({ row }) => (
      <Row gap={1} wrap>
        <Show when={row.original.isHouseholdHead}><Badge tone="gold">Head Of Household</Badge></Show>
        <Show when={row.original.isFamilyHead}><Badge tone="info">Head Of Family</Badge></Show>
        <Show when={!row.original.isHouseholdHead && !row.original.isFamilyHead}>-</Show>
      </Row>
    ) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => myHouseholdStatusLabel(row.isActive), cell: ({ row }) => <Badge tone={myHouseholdStatusTone(row.original.isActive)} dot>{myHouseholdStatusLabel(row.original.isActive)}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgHouseholdFamilyMembers" open={family !== null} onClose={onClose} size="lg" title="Family Members" description={family ? `${family.name}${family.code ? ` (${family.code})` : ''}` : undefined}>
      <DataTable
        id="tblHouseholdFamilyMembers"
        embedded
        columns={columns}
        data={members}
        getRowId={(row) => String(row.id)}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Members"
        emptyDescription="This family has no active members in the parish register."
      />
    </Modal>
  )
  //#endregion
}
