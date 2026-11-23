import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useFormation, useFormationStages, useMemberPresences } from '../hooks/useMembers'
import type { FormationSummary } from '../types/Member.types'
import { MEMBER_KIND_OPTIONS, MEMBER_PATHS, memberListName, statusText, toFormationQuery, toLookupOptions, toPresenceOptions } from '../utils/memberUtils'

const PAGE_TITLE = 'Formation'

/**
 * Formation: the members in formation in every diocese of the scope (status In Formation, or Active and neither perpetually professed nor ordained), with Member,
 * Kind, Diocese, Current Stage, Since and the profession dates, paged, sorted and searched on the server, with the Diocese and Stage filters and View (Member
 * Details, whose Formation tab edits the stages).
 */
export default function FormationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const presences = useMemberPresences()
  const stages = useFormationStages()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [stageId, setStageId] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useFormation(toFormationQuery(state, presenceId, stageId))
  //#endregion

  //#region Handlers
  const handlePresenceChange = (value: string | null) => {
    setPresenceId(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleStageChange = (value: string | null) => {
    setStageId(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FormationSummary>[]>(() => [
    { id: 'member', header: 'Member', accessorFn: (row) => memberListName(row) },
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(MEMBER_KIND_OPTIONS, row.memberKind) },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'stage', header: 'Current Stage', accessorFn: (row) => row.formationStageName ?? '-' },
    { id: 'stageSince', header: 'Since', accessorFn: (row) => formatDate(row.stageSince) },
    { id: 'firstProfessionDate', header: 'First Profession', accessorFn: (row) => formatDate(row.firstProfessionDate) },
    { id: 'perpetualProfessionDate', header: 'Perpetual Profession', accessorFn: (row) => formatDate(row.perpetualProfessionDate) },
    actionsColumn<FormationSummary>((row) => [
      { key: 'view', id: 'menuItemViewFormationMember', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(MEMBER_PATHS.details, { state: { id: row.id } }) } },
    ]),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <FilterBar>
        <Select id="filterFormationDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={handlePresenceChange} loading={presences.isFetching} />
        <Select id="filterFormationStage" label="Stage" placeholder="All" clearable searchable={false} options={toLookupOptions(stages.data ?? [])} value={stageId} onChange={handleStageChange} loading={stages.isFetching} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblFormation"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by first or last name..."
        exportFileName="formation"
        emptyTitle="No Members In Formation"
        emptyDescription="Try a different search or stage."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
