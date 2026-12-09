import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { useFormState, useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type RowActionItem } from '@app/components/dataTable'
import { FormGrid, FormSection, Select } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAudiencePlaces } from '../../hooks/useJobs'
import type { AudiencePlace, JobFormValues } from '../../types/Job.types'
import { arrayErrorMessage, audienceKindName, audiencePlaceKey, audiencePlaceOptions, audiencePlacePlaceholder, toAudiencePlaceQuery } from '../../utils/jobUtils'
import { AUDIENCE_HINTS, AUDIENCE_KIND, AUDIENCE_KIND_OPTIONS, AUDIENCE_LIMITS } from '../../validators/Job.validator'

export interface JobAudiencePickerProps {
  control: Control<JobFormValues>
  setValue: UseFormSetValue<JobFormValues>
  pageTitle: string
  /** The form is being saved: the picker waits. */
  busy: boolean
}

/** The first kind the picker offers. */
const FIRST_KIND = String(AUDIENCE_KIND.diocese)

/**
 * The chosen places of a Diocese or Organization Poster: pick a kind (Diocese, Deanery, Parish), optionally narrow deaneries and parishes to a diocese, search
 * the places on the server by name and add one; the chosen places are listed with Remove. Up to `AUDIENCE_LIMITS.placesMax` places.
 */
export function JobAudiencePicker({ control, setValue, pageTitle, busy }: JobAudiencePickerProps) {
  //#region Hooks
  const places = useWatch({ control, name: 'audiencePlaces' })
  const { errors } = useFormState({ control, name: 'audiencePlaces' })
  //#endregion

  //#region States
  const [kind, setKind] = useState(FIRST_KIND)
  const [diocese, setDiocese] = useState<AudiencePlace | null>(null)
  const [dioceseSearch, setDioceseSearch] = useState('')
  const [placeSearch, setPlaceSearch] = useState('')
  const [chosen, setChosen] = useState('')
  const debouncedDiocese = useDebounce(dioceseSearch, appConfig.searchDebounceMs)
  const debouncedPlace = useDebounce(placeSearch, appConfig.searchDebounceMs)
  const placeKind = toPositiveInt(kind) ?? AUDIENCE_KIND.diocese
  const byDiocese = placeKind !== AUDIENCE_KIND.diocese
  const dioceses = useAudiencePlaces(toAudiencePlaceQuery(AUDIENCE_KIND.diocese, debouncedDiocese), byDiocese)
  const found = useAudiencePlaces(toAudiencePlaceQuery(placeKind, debouncedPlace, byDiocese ? diocese?.placeId : undefined), true)
  //#endregion

  //#region Functions
  // The chosen diocese stays an option while another search is shown, so the select keeps its text.
  const dioceseRows = useMemo(() => {
    const rows = dioceses.data?.items ?? []
    return diocese && !rows.some((row) => audiencePlaceKey(row) === audiencePlaceKey(diocese)) ? [diocese, ...rows] : rows
  }, [dioceses.data, diocese])
  const dioceseOptions = useMemo(() => audiencePlaceOptions(dioceseRows, []), [dioceseRows])
  const placeOptions = useMemo(() => audiencePlaceOptions(found.data?.items ?? [], places), [found.data, places])
  const kindLabel = audienceKindName(placeKind)
  const full = places.length >= AUDIENCE_LIMITS.placesMax
  const loadError = found.error ?? dioceses.error
  //#endregion

  //#region Handlers
  const changeKind = (value: string | null) => {
    setKind(value ?? FIRST_KIND)
    setChosen('')
    setPlaceSearch('')
  }

  const changeDiocese = (value: string | null) => {
    setDiocese(dioceseRows.find((row) => audiencePlaceKey(row) === value) ?? null)
    setChosen('')
  }

  const addPlace = () => {
    const place = found.data?.items.find((row) => audiencePlaceKey(row) === chosen)
    if (!place || places.some((row) => audiencePlaceKey(row) === chosen)) return
    setValue('audiencePlaces', [...places, { ...place }], { shouldDirty: true, shouldValidate: true })
    setChosen('')
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AudiencePlace>[]>(() => {
    const removePlace = (place: AudiencePlace) => {
      setValue('audiencePlaces', places.filter((row) => audiencePlaceKey(row) !== audiencePlaceKey(place)), { shouldDirty: true, shouldValidate: true })
    }
    const rowActions = (place: AudiencePlace): RowActionItem[] => [
      { key: 'remove', id: 'menuItemRemoveAudiencePlace', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger', disabled: busy, onSelect: () => { removePlace(place) } },
    ]
    return [
      { id: 'kind', header: 'Kind', accessorFn: (row) => audienceKindName(row.placeKind), cell: ({ row }) => <Badge tone="primary">{audienceKindName(row.original.placeKind)}</Badge> },
      { id: 'name', header: 'Name', accessorKey: 'name' },
      { id: 'parentName', header: 'Belongs To', accessorFn: (row) => row.parentName ?? '' },
      actionsColumn<AudiencePlace>(rowActions, (row) => row.name),
    ]
  }, [places, busy, setValue])
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionJobAudiencePlaces" title="Chosen Places" description={AUDIENCE_HINTS.places} level="tertiary">
      <Show when={loadError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
      </Show>
      <FormGrid cols={3}>
        <Select id="ddlJobAudienceKind" label="Kind" placeholder="Select kind" options={AUDIENCE_KIND_OPTIONS} value={kind} onChange={changeKind} searchable={false} clearable={false} disabled={busy} />
        <Show when={byDiocese}>
          <Select id="ddlJobAudienceDiocese" label="In Diocese" placeholder="Select in diocese" options={dioceseOptions} value={diocese ? audiencePlaceKey(diocese) : ''} onChange={changeDiocese}
            onSearch={setDioceseSearch} loading={dioceses.isFetching} disabled={busy} />
        </Show>
        <Select id="ddlJobAudiencePlace" label={kindLabel} placeholder={audiencePlacePlaceholder(placeKind)} options={placeOptions} value={chosen} onChange={(value) => { setChosen(value ?? '') }}
          onSearch={setPlaceSearch} loading={found.isFetching} disabled={busy || full} />
      </FormGrid>
      <Row gap={2}>
        <Button id="btnAddJobAudiencePlace" variant="outline" startIcon={<Icon as={Plus} />} disabled={busy || full || chosen === ''} onClick={addPlace}>Add Place</Button>
      </Row>
      <DataTable
        id="tblJobAudiencePlaces"
        level="tertiary"
        columns={columns}
        data={places}
        getRowId={audiencePlaceKey}
        searchable={false}
        hidePrint
        columnMenu={false}
        emptyTitle="No Places Chosen"
        emptyDescription="Add a diocese, deanery or parish, or choose Everyone."
      />
      <Show when={arrayErrorMessage(errors.audiencePlaces)}>
        <Text id="txtJobAudiencePlacesError" tone="danger">{arrayErrorMessage(errors.audiencePlaces)}</Text>
      </Show>
    </FormSection>
  )
  //#endregion
}
