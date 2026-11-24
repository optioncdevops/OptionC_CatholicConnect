import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCongregationFormation, useCongregationFormationStages } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationFormationSummary } from '../../types/Congregation.types'
import { MEMBER_KIND_OPTIONS, statusText, toFormationQuery, toLookupOptions } from '../../utils/congregationUtils'

/**
 * The Formation tab: the members of the congregation in the diocese who are in formation (status In Formation, or Active and neither perpetually professed nor ordained; religious
 * seminarians included, pastors not), with the current stage (the latest formation row of the person) and its start, paged, sorted and searched on the server, with a Stage filter
 * (the stages of the menu's type) and View (Member Details). Read only: the stages are changed on the person form.
 */
export function CongregationFormationTab({ kind, presence }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const stages = useCongregationFormationStages(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [stage, setStage] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationFormation(kind, toFormationQuery(presence.id, state, stage))
  //#endregion

  //#region Handlers
  const handleStageChange = (value: string | null) => {
    setStage(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationFormationSummary>[]>(() => [
    { id: 'name', header: 'Member', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(MEMBER_KIND_OPTIONS, row.memberKind) },
    { id: 'stage', header: 'Current Stage', accessorFn: (row) => row.formationStageName ?? '-' },
    { id: 'since', header: 'Since', accessorFn: (row) => formatDate(row.stageSince) },
    { id: 'firstProfessionDate', header: 'First Profession', accessorFn: (row) => formatDate(row.firstProfessionDate) },
    { id: 'perpetualProfessionDate', header: 'Perpetual Profession', accessorFn: (row) => formatDate(row.perpetualProfessionDate) },
    actionsColumn<CongregationFormationSummary>((row) => [
      { key: 'view', id: `menuItemView${kind.label}FormationMember`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(kind.memberPath, { state: { id: row.id } }) } },
    ]),
  ], [kind, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}FormationStage`} label="Stage" placeholder="All" clearable searchable={false} options={toLookupOptions(stages.data ?? [])} value={stage} onChange={handleStageChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Formation`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by first or last name..."
        exportFileName={`${kind.exportFileName}-formation`}
        emptyTitle="No Members In Formation"
        emptyDescription="Try a different search or stage, or set a member's status to In Formation."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
