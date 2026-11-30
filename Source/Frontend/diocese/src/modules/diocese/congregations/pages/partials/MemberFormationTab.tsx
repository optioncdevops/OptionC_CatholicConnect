import { useMemo } from 'react'
import { Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCongregationMemberFormation } from '../../hooks/useCongregationDetails'
import type { CongregationFormationStage, CongregationMemberTabProps } from '../../types/Congregation.types'
import { personFormTarget } from '../../utils/congregationUtils'

const PAGE_TITLE = 'Member Details'

/**
 * The Formation tab of the Member Details page: every formation row of the person in date order (read only). Edit opens the person's own form (Religious Men, Seminarians,
 * Religious Women or Pastors), where the stages are changed; that page checks its own right.
 */
export function MemberFormationTab({ kind, member }: CongregationMemberTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useCongregationMemberFormation(kind, member.id)
  //#endregion

  //#region Functions
  const target = personFormTarget(member)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationFormationStage>[]>(() => [
    { id: 'stage', header: 'Stage', accessorKey: 'formationStageName', enableSorting: false },
    { id: 'institution', header: 'Institution', accessorKey: 'institution', enableSorting: false },
    { id: 'headOfInstitution', header: 'Head Of Institution', accessorKey: 'headOfInstitution', enableSorting: false },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom), enableSorting: false },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    { id: 'place', header: 'Place', accessorFn: (row) => row.place ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PrimaryCard
        id={`card${kind.label}MemberFormation`}
        title="Formation"
        actions={target ? (
          <Button id={`btnEdit${kind.label}MemberFormation`} size="sm" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(target.path, { state: { id: target.id } }) }}>Edit</Button>
        ) : undefined}
      >
        <DataTable level="tertiary"
          id={`tbl${kind.label}MemberFormation`}
          columns={columns}
          data={data?.stages ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Formation Recorded"
          emptyDescription="Add the formation stages on the person's form."
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
