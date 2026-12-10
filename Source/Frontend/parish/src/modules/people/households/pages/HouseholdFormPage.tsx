import { useCallback, useMemo, useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField, Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useCreateHousehold, useHousehold, useHouseholdFamilyChoices, useHouseholdHeadCandidates, useHouseholdOptions, useUpdateHousehold } from '../hooks/useHouseholds'
import type { HouseholdFamilyChoice, HouseholdFormValues } from '../types/Household.types'
import { emptyHousehold, householdIdFromState, toHouseholdFormValues, toHouseholdInput, toHouseholdUpdateInput } from '../utils/householdUtils'
import { HOUSEHOLD_FAMILY_SEARCH_PAGE_SIZE, HOUSEHOLD_FIELD_LIMITS, householdFamiliesError, householdSchema } from '../validators/Household.validator'

const PAGE_TITLE = 'Household Details'

/**
 * Add (`/add-household`) and edit (`/edit-household`, the id in `location.state`) a household of the signed-in user's parish. On an add the families are
 * picked one by one from the live, active families of the parish that are in no household (searched on the server) and the Head of Household is chosen
 * among the eligible members of those families (owner decision F17); the reference is generated. On an edit only the name and the household's own address
 * change (the families and the head change on the details page); an inactive household cannot be edited (F18). Cancel and a saved form return.
 */
export default function HouseholdFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/households')
  const isEdit = location.pathname === '/edit-household'
  const id = isEdit ? householdIdFromState(location.state) : undefined
  const existing = useHousehold(id)
  const options = useHouseholdOptions()
  const create = useCreateHousehold()
  const update = useUpdateHousehold()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [families, setFamilies] = useState<HouseholdFamilyChoice[]>([])
  const [pick, setPick] = useState('')
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => householdSchema(stateRequired, !isEdit), [stateRequired, isEdit])
  const stored = useMemo(() => (isEdit ? (existing.data ? toHouseholdFormValues(existing.data.household) : undefined) : (options.data ? emptyHousehold(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<HouseholdFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyHousehold(),
    values: stored,
  })
  const [countryId, stateId, headMemberId] = useWatch({ control, name: ['countryId', 'stateId', 'headMemberId'] })

  const allStates = options.data?.states
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  const countryOptions = useMemo(() => (countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [countries])

  // The families picker: a server search among the free families, without the families already chosen.
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const choices = useHouseholdFamilyChoices(isEdit ? undefined : { pageNumber: 1, pageSize: HOUSEHOLD_FAMILY_SEARCH_PAGE_SIZE, search: emptyToUndefined(search) })
  const chosenIds = useMemo(() => families.map((family) => family.id), [families])
  const familyOptions = useMemo(() => (choices.data?.items ?? []).filter((family) => !chosenIds.includes(family.id)).map((family) => ({ value: idToText(family.id), label: `${family.name} (${family.code})` })), [choices.data, chosenIds])

  // The Head of Household: the eligible members of the chosen families (F17).
  const candidates = useHouseholdHeadCandidates({ familyIds: isEdit ? [] : chosenIds })
  const headOptions = useMemo(() => (candidates.data ?? []).map((member) => ({ value: idToText(member.id), label: `${member.fullName} (${member.familyName}, ${member.relationshipName})` })), [candidates.data])
  const inactive = existing.data?.household.isActive === false
  //#endregion

  //#region Functions
  const goBack = () => { void navigate(isEdit && id !== undefined ? '/household-details' : '/households', { state: isEdit ? { id } : undefined }) }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearHead = useCallback(() => { setValue('headMemberId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  // A chosen head is cleared when the family was taken out of the list (the member is no longer a candidate).
  const headIsStale = !isEdit && (chosenIds.length === 0 || (candidates.data !== undefined && !candidates.data.some((member) => idToText(member.id) === headMemberId)))
  useClearStaleValue(headIsStale, headMemberId !== '', clearHead)
  //#endregion

  //#region Handlers
  const addFamily = () => {
    const family = choices.data?.items.find((item) => idToText(item.id) === pick)
    if (!family) return
    setFamilies((current) => [...current, family])
    setPick('')
  }

  const handleValid = async (values: HouseholdFormValues) => {
    setFormError(undefined)
    const familiesError = isEdit ? undefined : householdFamiliesError(chosenIds)
    if (familiesError !== undefined) {
      setFormError(familiesError)
      notify.error(PAGE_TITLE, familiesError)
      return
    }
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toHouseholdInput(values, chosenIds)) : await update.mutateAsync(toHouseholdUpdateInput(id, values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<HouseholdFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Columns
  const familyColumns = useMemo<ColumnDef<HouseholdFamilyChoice>[]>(() => [
    { id: 'code', header: 'Family Ref', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '-' },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', meta: { align: 'right' } },
    actionsColumn<HouseholdFamilyChoice>((row) => [
      { key: 'remove', id: 'menuItemRemoveChosenFamily', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setFamilies((current) => current.filter((family) => family.id !== row.id)) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/households" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const canSave = access.canWrite && !inactive

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={isEdit ? `Household Reference: ${existing.data?.household.code ?? '-'}` : 'The reference is generated when the household is saved.'} />
      <Show when={inactive}>
        <Alert tone="warning" title={PAGE_TITLE}>This household is inactive. Activate it on the details page before making changes.</Alert>
      </Show>
      <Form id="formHousehold" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canSave}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionHouseholdInformation" title="Household Information">
          <FormGrid>
            <FormTextField control={control} id="txtHouseholdName" name="name" label="Household Name" required autoFocus placeholder="Enter household name" maxLength={HOUSEHOLD_FIELD_LIMITS.name} />
          </FormGrid>
        </FormSection>

        <Show when={!isEdit}>
          <FormSection id="sectionHouseholdFamilies" title="Families">
            <SecondaryCard title="Families">
              <Stack gap={4}>
                <Row gap={2} align="end">
                  <Select
                    id="ddlPickFamily"
                    label="Family"
                    placeholder="Select family"
                    hint="Search by reference, name or head; only active families that belong to no household are listed."
                    value={pick}
                    options={familyOptions}
                    onChange={(value) => { setPick(value ?? '') }}
                    onSearch={setSearchText}
                    disabled={families.length >= HOUSEHOLD_FIELD_LIMITS.newHouseholdMaxFamilies}
                  />
                  <Button size="sm" id="btnAddHouseholdFamily" startIcon={<Icon as={Plus} />} disabled={pick === ''} onClick={addFamily}>Add Family</Button>
                </Row>
                <DataTable level="tertiary"
                  id="tblChosenFamilies"
                  columns={familyColumns}
                  data={families}
                  getRowId={(row) => String(row.id)}
                  searchable={false}
                  columnMenu={false}
                  emptyTitle="No Families Added"
                  emptyDescription="Add at least one family that lives in the household."
                />
              </Stack>
            </SecondaryCard>
          </FormSection>
          <FormSection id="sectionHeadOfHousehold" title="Head Of Household">
            <FormGrid>
              <FormSelect control={control} id="ddlHeadOfHousehold" name="headMemberId" label="Head Of Household" required clearable={false} placeholder={families.length === 0 ? 'Add a family first' : 'Select head of household'} options={headOptions} loading={candidates.isFetching} disabled={families.length === 0} hint="An active member, 18 or older, whose relationship allows being a head (for example Father, Mother or Legal Guardian)." />
            </FormGrid>
          </FormSection>
        </Show>

        <FormSection id="sectionHouseholdAddress" title="Household Address">
          <FormGrid>
            <FormAddressLines control={control} id="txtaHouseholdAddress" name1="addressLine1" name2="addressLine2" label="Street Address" required maxLength={HOUSEHOLD_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtHouseholdCity" name="city" label="City" required placeholder="Enter city" maxLength={HOUSEHOLD_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlHouseholdCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlHouseholdState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtHouseholdZipCode" name="zipCode" label="Zip Code" required inputFormat="zip" placeholder="Enter zip code" />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={canSave}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveHousehold" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelHousehold" variant="outline" onClick={goBack} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
