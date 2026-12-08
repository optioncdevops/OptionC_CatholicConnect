import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type RowActionItem } from '@app/components/dataTable'
import { FormGrid, FormSection, Select } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useAudienceGroups, useAudiencePlaces } from '../../hooks/useJobs'
import type { AudienceGroup, AudienceGroupKind, AudiencePlace, JobFormValues } from '../../types/Job.types'
import { audienceGroupKey, audienceGroupOptions, audiencePlaceKey, audiencePlaceOptions, toAudienceGroupQuery, toAudiencePlaceQuery } from '../../utils/jobUtils'
import { AUDIENCE_HINTS, AUDIENCE_KIND, AUDIENCE_LIMITS } from '../../validators/Job.validator'

export interface JobAudienceGroupPickerProps {
  control: Control<JobFormValues>
  setValue: UseFormSetValue<JobFormValues>
  /** The kind whose groups are picked (a kind with choices of `GetJobAudience`'s `groupKinds`: ministry body, congregation). */
  kind: AudienceGroupKind
  /** The poster may choose any diocese (Diocese or Organization Poster): the Diocese filter is offered; a Parish Poster gets the groups of its own diocese. */
  anyPlace: boolean
  pageTitle: string
  /** The form is being saved: the picker waits. */
  busy: boolean
}

/**
 * The chosen groups of one kind with choices (JP8 D8-6, D8-16): optionally narrow to a diocese (Diocese or Organization Poster, the dioceses read from
 * `GetAudiencePlaces` kind 1), search the groups on the server by name (`GetAudienceGroups`, debounced) and add one; the chosen groups of the kind are listed with
 * Remove. Up to `AUDIENCE_LIMITS.groupsMax` groups in all kinds. A stored group the server no longer offers stays listed so it can be removed.
 */
export function JobAudienceGroupPicker({ control, setValue, kind, anyPlace, pageTitle, busy }: JobAudienceGroupPickerProps) {
  //#region Hooks
  const groups = useWatch({ control, name: 'audienceGroups' })
  //#endregion

  //#region States
  const [diocese, setDiocese] = useState<AudiencePlace | null>(null)
  const [dioceseSearch, setDioceseSearch] = useState('')
  const [groupSearch, setGroupSearch] = useState('')
  const [chosen, setChosen] = useState('')
  const debouncedDiocese = useDebounce(dioceseSearch, appConfig.searchDebounceMs)
  const debouncedGroup = useDebounce(groupSearch, appConfig.searchDebounceMs)
  const dioceses = useAudiencePlaces(toAudiencePlaceQuery(AUDIENCE_KIND.diocese, debouncedDiocese), anyPlace)
  const found = useAudienceGroups(toAudienceGroupQuery(kind.groupKind, debouncedGroup, diocese?.placeId), true)
  //#endregion

  //#region Functions
  // The chosen diocese stays an option while another search is shown, so the select keeps its text.
  const dioceseRows = useMemo(() => {
    const rows = dioceses.data?.items ?? []
    return diocese && !rows.some((row) => audiencePlaceKey(row) === audiencePlaceKey(diocese)) ? [diocese, ...rows] : rows
  }, [dioceses.data, diocese])
  const dioceseOptions = useMemo(() => audiencePlaceOptions(dioceseRows, []), [dioceseRows])
  const groupOptions = useMemo(() => audienceGroupOptions(found.data?.items ?? [], groups), [found.data, groups])
  const kindGroups = useMemo(() => groups.filter((group) => group.groupKind === kind.groupKind), [groups, kind.groupKind])
  const full = groups.length >= AUDIENCE_LIMITS.groupsMax
  const loadError = found.error ?? dioceses.error
  //#endregion

  //#region Handlers
  const changeDiocese = (value: string | null) => {
    setDiocese(dioceseRows.find((row) => audiencePlaceKey(row) === value) ?? null)
    setChosen('')
  }

  const addGroup = () => {
    const group = found.data?.items.find((row) => audienceGroupKey(row) === chosen)
    if (!group || groups.some((row) => audienceGroupKey(row) === chosen)) return
    setValue('audienceGroups', [...groups, { ...group }], { shouldDirty: true, shouldValidate: true })
    setChosen('')
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AudienceGroup>[]>(() => {
    const removeGroup = (group: AudienceGroup) => {
      setValue('audienceGroups', groups.filter((row) => audienceGroupKey(row) !== audienceGroupKey(group)), { shouldDirty: true, shouldValidate: true })
    }
    const rowActions = (group: AudienceGroup): RowActionItem[] => [
      { key: 'remove', id: `menuItemRemoveAudienceGroup${audienceGroupKey(group)}`, label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger', disabled: busy, onSelect: () => { removeGroup(group) } },
    ]
    return [
      { id: 'name', header: 'Name', accessorKey: 'name' },
      { id: 'parentName', header: 'Details', accessorFn: (row) => row.parentName ?? '' },
      actionsColumn<AudienceGroup>(rowActions, (row) => row.name),
    ]
  }, [groups, busy, setValue])
  //#endregion

  //#region Render
  const idKind = String(kind.groupKind)
  return (
    <FormSection id={`sectionJobAudienceGroupKind${idKind}`} title={kind.name} description={AUDIENCE_HINTS.groupsMax} level="tertiary">
      <Show when={loadError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
      </Show>
      <FormGrid cols={2}>
        <Show when={anyPlace}>
          <Select id={`filterJobAudienceGroupDiocese${idKind}`} label="Diocese" placeholder="Select diocese" options={dioceseOptions} value={diocese ? audiencePlaceKey(diocese) : ''} onChange={changeDiocese}
            onSearch={setDioceseSearch} loading={dioceses.isFetching} disabled={busy} />
        </Show>
        <Select id={`ddlJobAudienceGroup${idKind}`} label={kind.name} placeholder="Select group" options={groupOptions} value={chosen} onChange={(value) => { setChosen(value ?? '') }}
          onSearch={setGroupSearch} loading={found.isFetching} disabled={busy || full} />
      </FormGrid>
      <Row gap={2}>
        <Button id={`btnAddJobAudienceGroup${idKind}`} variant="outline" startIcon={<Icon as={Plus} />} disabled={busy || full || chosen === ''} onClick={addGroup}>Add Group</Button>
      </Row>
      <DataTable
        id={`tblJobAudienceGroups${idKind}`}
        level="tertiary"
        columns={columns}
        data={kindGroups}
        getRowId={audienceGroupKey}
        searchable={false}
        hidePrint
        columnMenu={false}
        emptyTitle="No Groups Chosen"
        emptyDescription="Search for a group and add it."
      />
    </FormSection>
  )
  //#endregion
}
