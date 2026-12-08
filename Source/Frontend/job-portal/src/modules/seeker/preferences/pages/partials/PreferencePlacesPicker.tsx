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
import { usePreferencePlaces } from '../../hooks/usePreferences'
import type { PreferencePlace, PreferencesFormValues } from '../../types/Preference.types'
import { arrayErrorMessage, placeKey, placeKindName, placeOptions, placePlaceholder, toPlaceQuery } from '../../utils/preferenceUtils'
import { PLACE_KIND, PLACE_KIND_OPTIONS, PREFERENCE_HINTS, PREFERENCE_LIMITS } from '../../validators/Preference.validator'

export interface PreferencePlacesPickerProps {
  control: Control<PreferencesFormValues>
  setValue: UseFormSetValue<PreferencesFormValues>
  pageTitle: string
  /** The form is being saved: the picker waits. */
  busy: boolean
}

/** The first kind the picker offers. */
const FIRST_KIND = String(PLACE_KIND.diocese)

/**
 * Places I Would Work: pick a kind (Diocese, Deanery, Parish), optionally narrow deaneries and parishes to a diocese, search the live places on the server by
 * name and add one; the chosen places are listed with Remove. Up to `PREFERENCE_LIMITS.placesMax` places.
 */
export function PreferencePlacesPicker({ control, setValue, pageTitle, busy }: PreferencePlacesPickerProps) {
  //#region Hooks
  const places = useWatch({ control, name: 'places' })
  const { errors } = useFormState({ control, name: 'places' })
  //#endregion

  //#region States
  const [kind, setKind] = useState(FIRST_KIND)
  const [diocese, setDiocese] = useState<PreferencePlace | null>(null)
  const [dioceseSearch, setDioceseSearch] = useState('')
  const [placeSearch, setPlaceSearch] = useState('')
  const [chosen, setChosen] = useState('')
  const debouncedDiocese = useDebounce(dioceseSearch, appConfig.searchDebounceMs)
  const debouncedPlace = useDebounce(placeSearch, appConfig.searchDebounceMs)
  const placeKind = toPositiveInt(kind) ?? PLACE_KIND.diocese
  const byDiocese = placeKind !== PLACE_KIND.diocese
  const dioceses = usePreferencePlaces(toPlaceQuery(PLACE_KIND.diocese, debouncedDiocese), byDiocese)
  const found = usePreferencePlaces(toPlaceQuery(placeKind, debouncedPlace, byDiocese ? diocese?.id : undefined), true)
  //#endregion

  //#region Functions
  // The chosen diocese stays an option while another search is shown, so the select keeps its text.
  const dioceseRows = useMemo(() => {
    const rows = dioceses.data?.items ?? []
    return diocese && !rows.some((row) => placeKey(row) === placeKey(diocese)) ? [diocese, ...rows] : rows
  }, [dioceses.data, diocese])
  const dioceseOptions = useMemo(() => placeOptions(dioceseRows, []), [dioceseRows])
  const foundOptions = useMemo(() => placeOptions(found.data?.items ?? [], places), [found.data, places])
  const full = places.length >= PREFERENCE_LIMITS.placesMax
  const loadError = found.error ?? dioceses.error
  const listError = arrayErrorMessage(errors.places)
  //#endregion

  //#region Handlers
  const changeKind = (value: string | null) => {
    setKind(value ?? FIRST_KIND)
    setChosen('')
    setPlaceSearch('')
  }

  const changeDiocese = (value: string | null) => {
    setDiocese(dioceseRows.find((row) => placeKey(row) === value) ?? null)
    setChosen('')
  }

  const addPlace = () => {
    const place = found.data?.items.find((row) => placeKey(row) === chosen)
    if (!place || places.some((row) => placeKey(row) === chosen)) return
    setValue('places', [...places, { ...place }], { shouldDirty: true, shouldValidate: true })
    setChosen('')
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PreferencePlace>[]>(() => {
    const removePlace = (place: PreferencePlace) => {
      setValue('places', places.filter((row) => placeKey(row) !== placeKey(place)), { shouldDirty: true, shouldValidate: true })
    }
    const rowActions = (place: PreferencePlace): RowActionItem[] => [
      { key: 'remove', id: 'menuItemRemovePreferencePlace', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger', disabled: busy, onSelect: () => { removePlace(place) } },
    ]
    return [
      { id: 'kind', header: 'Kind', accessorFn: (row) => placeKindName(row.kind), cell: ({ row }) => <Badge tone="primary">{placeKindName(row.original.kind)}</Badge> },
      { id: 'name', header: 'Name', accessorKey: 'name' },
      { id: 'parentName', header: 'Belongs To', accessorFn: (row) => row.parentName ?? '' },
      actionsColumn<PreferencePlace>(rowActions, (row) => row.name),
    ]
  }, [places, busy, setValue])
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionPreferencePlaces" title="Places I Would Work" description={PREFERENCE_HINTS.places}>
      <Show when={loadError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
      </Show>
      <FormGrid cols={3}>
        <Select id="ddlPreferencePlaceKind" label="Kind" placeholder="Select kind" options={PLACE_KIND_OPTIONS} value={kind} onChange={changeKind} searchable={false} clearable={false} disabled={busy} />
        <Show when={byDiocese}>
          <Select id="ddlPreferencePlaceDiocese" label="In Diocese" placeholder="Select in diocese" options={dioceseOptions} value={diocese ? placeKey(diocese) : ''} onChange={changeDiocese}
            onSearch={setDioceseSearch} loading={dioceses.isFetching} disabled={busy} />
        </Show>
        <Select id="ddlPreferencePlace" label={placeKindName(placeKind)} placeholder={placePlaceholder(placeKind)} options={foundOptions} value={chosen} onChange={(value) => { setChosen(value ?? '') }}
          onSearch={setPlaceSearch} loading={found.isFetching} disabled={busy || full} />
      </FormGrid>
      <Row gap={2}>
        <Button id="btnAddPreferencePlace" variant="outline" startIcon={<Icon as={Plus} />} disabled={busy || full || chosen === ''} onClick={addPlace}>Add Place</Button>
      </Row>
      <DataTable
        id="tblPreferencePlaces"
        level="secondary"
        columns={columns}
        data={places}
        getRowId={placeKey}
        searchable={false}
        hidePrint
        columnMenu={false}
        emptyTitle="No Places Chosen"
        emptyDescription="Add a diocese, deanery or parish where you would like to work."
      />
      <Show when={listError}>
        <Text id="txtPreferencePlacesError" tone="danger">{listError}</Text>
      </Show>
    </FormSection>
  )
  //#endregion
}
