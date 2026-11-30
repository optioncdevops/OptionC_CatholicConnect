import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useBulkUpdateFamilies, useFamilyList, useFamilyOptions } from '../hooks/useFamilies'
import type { FamilyBulkFormValues, FamilyRow } from '../types/Family.types'
import { emptyFamilyBulk, familyStatusTone, toFamilyBulkInput, toFamilyQuery } from '../utils/familyUtils'
import { FAMILY_FIELD_LIMITS, familyBulkSchema } from '../validators/Family.validator'

const PAGE_TITLE = 'Bulk Edit Families'

/** The status values of the bulk edit: empty keeps the stored value. */
const STATUS_OPTIONS = [{ value: '1', label: 'Active' }, { value: '0', label: 'Inactive' }]

/**
 * Bulk Edit Families (`/bulk-edit-families`): choose families in the grid (across pages) and fill only the fields to change; every empty field
 * keeps the stored value. Copying the physical address makes it the mailing address of every chosen family. Cancel and a saved form return to
 * the list.
 */
export default function BulkEditFamiliesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/families')
  const options = useFamilyOptions()
  const bulkUpdate = useBulkUpdateFamilies()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [formError, setFormError] = useState<string>()
  const [pending, setPending] = useState<FamilyBulkFormValues | null>(null)
  const { data, isLoading, isFetching, error } = useFamilyList(toFamilyQuery(state))
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => familyBulkSchema(), [])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<FamilyBulkFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFamilyBulk(),
  })
  const [familyIds, mailingCountryId, mailingStateId, copyPhysicalToMailing] = useWatch({ control, name: ['familyIds', 'mailingCountryId', 'mailingStateId', 'copyPhysicalToMailing'] })

  const allStates = options.data?.states
  const mailingHasStates = stateRequired(mailingCountryId)
  const mailingCountryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === mailingCountryId), [allStates, mailingCountryId])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/families') }
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen mailing state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const mailingStateIsStale = allStates !== undefined && (!mailingHasStates || !mailingCountryStates.some((item) => idToText(item.stateId) === mailingStateId))
  useClearStaleValue(mailingStateIsStale, mailingStateId !== '', clearMailingState)
  //#endregion

  //#region Handlers
  /** Merges the selection of the shown page into the chosen families: the page's rows are replaced, the rows chosen on other pages stay. */
  const handleSelection = (rows: FamilyRow[]) => {
    const pageIds = new Set((data?.items ?? []).map((row) => row.id))
    const kept = familyIds.filter((familyId) => !pageIds.has(familyId))
    setValue('familyIds', [...kept, ...rows.map((row) => row.id)], { shouldDirty: true })
  }

  /** A valid form is not sent at once: the person confirms the change of the chosen families first (a bulk change is wide; a status change hides families). */
  const handleValid = (values: FamilyBulkFormValues) => {
    setFormError(undefined)
    setPending(values)
  }

  const confirmSave = async () => {
    if (pending === null) return
    try {
      notify.result(PAGE_TITLE, await bulkUpdate.mutateAsync(toFamilyBulkInput(pending)))
      goToList()
    } catch (e) {
      setPending(null)
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FamilyBulkFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'headName', header: 'Head', accessorFn: (row) => (row.headName === '' ? '-' : row.headName) },
    { id: 'homePhone', header: 'Home Phone', accessorKey: 'homePhone', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={familyStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblBulkFamilies"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        selectable
        onSelectionChange={handleSelection}
        columnMenu={false}
        emptyTitle="No Families Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Text id="txtSelectedFamilies" tone="muted">{`${String(familyIds.length)} Families Selected`}</Text>
      <Form id="formBulkEditFamilies" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormSection id="sectionBulkFields" title="Fields To Change">
          <Stack gap={4}>
            <FormGrid>
              <FormTextField control={control} id="txtBulkHomePhone" name="homePhone" label="Home Phone" type="tel" placeholder="Enter home phone" maxLength={FAMILY_FIELD_LIMITS.phone} />
              <FormSelect control={control} id="ddlBulkMissionParish" name="missionParishId" label="Mission Parish" placeholder="Select mission parish" options={options.data.missionParishes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
              <FormSelect control={control} id="ddlBulkStatus" name="isActive" label="Status" placeholder="Select status" options={STATUS_OPTIONS} />
            </FormGrid>
            <FormCheckbox control={control} id="chkCopyPhysicalToMailing" name="copyPhysicalToMailing" label="Copy The Physical Address To The Mailing Address" hint="The mailing fields below are then ignored." />
            <Show when={!copyPhysicalToMailing}>
              <FormGrid>
                <FormTextField control={control} id="txtBulkMailingCity" name="mailingCity" label="Mailing City" placeholder="Enter mailing city" maxLength={FAMILY_FIELD_LIMITS.city} />
                <FormSelect control={control} id="ddlBulkMailingCountry" name="mailingCountryId" label="Mailing Country" placeholder="Select mailing country" options={(countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
                <Show when={mailingHasStates}>
                  <FormSelect control={control} id="ddlBulkMailingState" name="mailingStateId" label="Mailing State" placeholder="Select mailing state" options={mailingCountryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
                </Show>
                <FormTextField control={control} id="txtBulkMailingZipCode" name="mailingZipCode" label="Mailing Zip Code" placeholder="Enter mailing zip code" maxLength={FAMILY_FIELD_LIMITS.zip} />
              </FormGrid>
            </Show>
          </Stack>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveBulkEdit" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelBulkEdit" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <ConfirmDialog
        id="dlgBulkEditFamilies"
        open={pending !== null}
        title="Update Families"
        message={pending ? `${String(pending.familyIds.length)} Families Will Be Updated.${pending.isActive === '0' ? ' They Will Be Made Inactive.' : ''}` : ''}
        confirmLabel="Update"
        tone={pending?.isActive === '0' ? 'warning' : 'primary'}
        loading={bulkUpdate.isPending}
        onConfirm={() => { void confirmSave() }}
        onCancel={() => { setPending(null) }}
      />
    </Stack>
  )
  //#endregion
}
