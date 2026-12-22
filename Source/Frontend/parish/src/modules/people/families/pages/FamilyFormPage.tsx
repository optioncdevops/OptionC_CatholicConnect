import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Pencil, Plus, Save, Trash2, UserCheck, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useCreateFamily, useFamily, useFamilyHouseholds, useFamilyOptions, useUpdateFamily } from '../hooks/useFamilies'
import type { FamilyAddressValues, FamilyFormValues, FamilyMemberDraft, FamilyMemberFormValues, FamilyMemberRow } from '../types/Family.types'
import { emptyFamily, familyHouseholdLabel, householdAddressValues, familyIdFromState, familyStatusTone, toFamilyFormValues, toFamilyInput, toFamilyUpdateInput } from '../utils/familyUtils'
import { FAMILY_FIELD_LIMITS, FAMILY_MESSAGES, familySchema } from '../validators/Family.validator'
import { ChangeFamilyHeadDialog } from './partials/ChangeFamilyHeadDialog'
import { FamilyMemberDialog } from './partials/FamilyMemberDialog'

const PAGE_TITLE = 'Family Details'

/**
 * Add (`/add-family`) and edit (`/edit-family`, the id in `location.state`) a family of the signed-in user's parish. On an add the members are
 * collected in the dialog and sent with the family (at least one; at most one head); the Id fields are typed only when the parish does not
 * generate codes and never change afterwards; Create As Household (script 885) makes the new family a household of its own, unticked it joins an active
 * household chosen from the list, whose address then fills the physical address (script 952). On an edit the members are managed on the member form and the head is changed with the Change
 * Head Of Family dialog (an eligible member, the effective date and the reason; phase 16 step A). Cancel and a saved form return to the list.
 */
export default function FamilyFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/families')
  const isEdit = location.pathname === '/edit-family'
  const id = isEdit ? familyIdFromState(location.state) : undefined
  const existing = useFamily(id)
  const options = useFamilyOptions()
  const create = useCreateFamily()
  const update = useUpdateFamily()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [drafts, setDrafts] = useState<FamilyMemberDraft[]>([])
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editingDraft, setEditingDraft] = useState<FamilyMemberDraft | null>(null)
  const [headDialogOpen, setHeadDialogOpen] = useState(false)
  const [householdSearch, setHouseholdSearch] = useState('')
  const draftKey = useRef(1)
  const filledHouseholdId = useRef('')
  //#endregion

  //#region Form
  const setting = options.data?.setting
  const codeShown = !isEdit && setting !== undefined && !setting.isAutoCode
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => familySchema(codeShown, stateRequired, !isEdit), [codeShown, stateRequired, isEdit])
  const stored = useMemo(() => (isEdit ? (existing.data ? toFamilyFormValues(existing.data.family) : undefined) : (setting ? emptyFamily(setting) : undefined)), [isEdit, existing.data, setting])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<FamilyFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFamily(),
    values: stored,
  })
  const [countryId, stateId, mailingCountryId, mailingStateId, isMailingSameAsPhysical, createAsHousehold, householdId] = useWatch({ control, name: ['countryId', 'stateId', 'mailingCountryId', 'mailingStateId', 'isMailingSameAsPhysical', 'createAsHousehold', 'householdId'] })
  const householdPickerShown = !isEdit && !createAsHousehold
  const debouncedHouseholdSearch = useDebounce(householdSearch, appConfig.searchDebounceMs)
  const households = useFamilyHouseholds({ pageNumber: 1, pageSize: FAMILY_FIELD_LIMITS.householdPageSize, search: emptyToUndefined(debouncedHouseholdSearch) }, householdPickerShown)
  const householdOptions = useMemo(() => (households.data?.items ?? []).map((household) => ({ value: idToText(household.id), label: familyHouseholdLabel(household) })), [households.data])

  const allStates = options.data?.states
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  const mailingHasStates = stateRequired(mailingCountryId)
  const mailingCountryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === mailingCountryId), [allStates, mailingCountryId])
  const countryOptions = useMemo(() => (countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [countries])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/families') }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  const relationshipName = useCallback((relationshipTypeId: string) => options.data?.relationshipTypes.find((item) => idToText(item.id) === relationshipTypeId)?.name ?? '-', [options.data])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed); nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  const mailingStateIsStale = allStates !== undefined && (!mailingHasStates || !mailingCountryStates.some((item) => idToText(item.stateId) === mailingStateId))
  useClearStaleValue(mailingStateIsStale, mailingStateId !== '', clearMailingState)
  // Add Family: choosing a household fills the physical address with the household's (once per choice, so the address can still be edited afterwards).
  useEffect(() => {
    if (isEdit || householdId === '' || householdId === filledHouseholdId.current) return
    const household = households.data?.items.find((item) => idToText(item.id) === householdId)
    if (!household) return
    filledHouseholdId.current = householdId
    const address = householdAddressValues(household)
    for (const name of Object.keys(address) as (keyof FamilyAddressValues)[]) setValue(name, address[name], { shouldDirty: true })
  }, [isEdit, householdId, households.data, setValue])
  //#endregion

  //#region Handlers
  const saveDraft = (values: FamilyMemberFormValues) => {
    if (editingDraft) {
      setDrafts((current) => current.map((draft) => (draft.key === editingDraft.key ? { ...draft, values } : draft)))
    } else {
      setDrafts((current) => [...current, { key: draftKey.current++, values }])
    }
  }

  const closeDialog = () => { setDialogOpen(false); setEditingDraft(null) }

  const handleValid = async (values: FamilyFormValues) => {
    setFormError(undefined)
    if (!isEdit && drafts.length === 0) {
      setFormError(FAMILY_MESSAGES.noMember)
      notify.error(PAGE_TITLE, FAMILY_MESSAGES.noMember)
      return
    }
    if (!isEdit && drafts.length > FAMILY_FIELD_LIMITS.newFamilyMaxMembers) {
      setFormError(FAMILY_MESSAGES.tooManyMembers)
      notify.error(PAGE_TITLE, FAMILY_MESSAGES.tooManyMembers)
      return
    }
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toFamilyInput(values, drafts.map((draft) => draft.values))) : await update.mutateAsync(toFamilyUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FamilyFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Columns
  const draftColumns = useMemo<ColumnDef<FamilyMemberDraft>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => `${row.values.firstName} ${row.values.lastName}`.trim() },
    { id: 'relationship', header: 'Relationship', accessorFn: (row) => relationshipName(row.values.relationshipTypeId) },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.values.dateOfBirth) },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.values.mobile },
    { id: 'flags', header: 'Access', enableSorting: false, cell: ({ row }) => (
      <Stack gap={1}>
        <Show when={row.original.values.isHead}><Badge tone="gold">Head</Badge></Show>
        <Show when={row.original.values.hasPortalAccess}><Badge tone="info">Sign-In</Badge></Show>
        <Show when={!row.original.values.isHead && !row.original.values.hasPortalAccess}>-</Show>
      </Stack>
    ) },
    actionsColumn<FamilyMemberDraft>((row) => [
      { key: 'edit', id: 'menuItemEditDraftMember', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditingDraft(row); setDialogOpen(true) } },
      { key: 'remove', id: 'menuItemRemoveDraftMember', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setDrafts((current) => current.filter((draft) => draft.key !== row.key)) } },
    ]),
  ], [relationshipName])

  const memberColumns = useMemo<ColumnDef<FamilyMemberRow>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile' },
    { id: 'status', header: 'Status', enableSorting: false, cell: ({ row }) => (
      <Stack gap={1}>
        <Badge tone={row.original.isArchived ? 'warning' : familyStatusTone(row.original.isActive)} dot>{row.original.isArchived ? 'Disabled' : row.original.isActive ? 'Active' : 'Inactive'}</Badge>
        <Show when={row.original.isHead}><Badge tone="gold">Head</Badge></Show>
      </Stack>
    ) },
    actionsColumn<FamilyMemberRow>((row) => [
      { key: 'open', id: access.canWrite ? 'menuItemEditFamilyMember' : 'menuItemViewFamilyMember', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-member', { state: { id: row.id } }) } },
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/families" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formFamily" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid cols={4} compact>
            <Show when={codeShown || isEdit}>
              <FormTextField control={control} id="txtFamilyCode" name="code" label="Code" required={codeShown} disabled={isEdit} placeholder="Enter code" maxLength={FAMILY_FIELD_LIMITS.code} hint={isEdit ? 'The code cannot be changed.' : undefined} />
            </Show>
            <FormTextField control={control} id="txtFamilyName" name="name" label="Family Name" required autoFocus placeholder="Enter family name" maxLength={FAMILY_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtHomePhone" name="homePhone" label="Home Phone" type="tel" required inputFormat="phone" placeholder="Enter home phone" />
            <FormTextField control={control} id="txtFamilyEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={FAMILY_FIELD_LIMITS.email} autoComplete="off" />
            <Show when={isEdit}>
              <FormSwitch fieldAligned control={control} id="chkFamilyActive" name="isActive" label="Active" description="An inactive family deactivates its members and their sign-in access." />
            </Show>
            <Show when={!isEdit}>
              <FormSpan>
                <FormCheckbox control={control} id="chkCreateAsHousehold" name="createAsHousehold" label="Create As Household" hint="The new family also becomes a household of its own. Untick to add the family to an existing household." />
              </FormSpan>
              <Show when={householdPickerShown}>
                <FormSelect control={control} id="ddlHousehold" name="householdId" label="Household" required placeholder="Select household" options={householdOptions} loading={households.isFetching} loadError={households.error ? errorMessage(households.error) : undefined} onSearch={setHouseholdSearch} hint="Type to search the active households by name or id. The household's address fills the physical address." />
              </Show>
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionPhysicalAddress" title="Physical Address">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtaAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={FAMILY_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtaAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={FAMILY_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={FAMILY_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required inputFormat="zip" placeholder="Enter zip code" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMailingAddress" title="Mailing Address">
          <Stack gap={4}>
            <FormCheckbox control={control} id="chkMailingSameAsPhysical" name="isMailingSameAsPhysical" label="Mailing Address Is The Same As The Physical Address" />
            <Show when={!isMailingSameAsPhysical}>
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="txtaMailingAddressLine1" name="mailingAddressLine1" label="Mailing Address Line 1" required placeholder="Enter address line 1" maxLength={FAMILY_FIELD_LIMITS.address} />
                <FormTextField control={control} id="txtaMailingAddressLine2" name="mailingAddressLine2" label="Mailing Address Line 2" placeholder="Enter address line 2" maxLength={FAMILY_FIELD_LIMITS.address} />
                <FormTextField control={control} id="txtMailingCity" name="mailingCity" label="Mailing City" required placeholder="Enter mailing city" maxLength={FAMILY_FIELD_LIMITS.city} />
                <FormSelect control={control} id="ddlMailingCountry" name="mailingCountryId" label="Mailing Country" required clearable={false} placeholder="Select mailing country" options={countryOptions} />
                <Show when={mailingHasStates}>
                  <FormSelect control={control} id="ddlMailingState" name="mailingStateId" label="Mailing State" required clearable={false} placeholder="Select mailing state" options={mailingCountryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
                </Show>
                <FormTextField control={control} id="txtMailingZipCode" name="mailingZipCode" label="Mailing Zip Code" required inputFormat="zip" placeholder="Enter mailing zip code" />
              </FormGrid>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionMembers" title="Members">
          <Show when={!isEdit}>
            <Stack gap={3}>
              <Row justify="end">
                <Button size="sm" id="btnAddFamilyMember" startIcon={<Icon as={Plus} />} disabled={drafts.length >= FAMILY_FIELD_LIMITS.newFamilyMaxMembers} onClick={() => { setEditingDraft(null); setDialogOpen(true) }}>Add Member</Button>
              </Row>
              <DataTable
                embedded
                id="tblDraftMembers"
                columns={draftColumns}
                data={drafts}
                getRowId={(row) => String(row.key)}
                searchable={false}
                columnMenu={false}
                emptyTitle="No Members Added"
                emptyDescription="Add at least one member to the new family."
              />
            </Stack>
          </Show>
          <Show when={isEdit}>
            <Stack gap={3}>
              <Show when={access.canWrite}>
                <Row justify="end">
                  <Button size="sm" variant="outline" id="btnChangeFamilyHead" startIcon={<Icon as={UserCheck} />} onClick={() => { setHeadDialogOpen(true) }}>Change Head Of Family</Button>
                </Row>
              </Show>
              <DataTable
                embedded
                id="tblFamilyMembers"
                columns={memberColumns}
                data={existing.data?.members ?? []}
                getRowId={(row) => String(row.id)}
                searchable={false}
                columnMenu={false}
                emptyTitle="No Members Found"
                emptyDescription="The members of the family are managed on the member form."
              />
            </Stack>
          </Show>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveFamily" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelFamily" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={dialogOpen}>
        <FamilyMemberDialog
          open={dialogOpen}
          initial={editingDraft?.values}
          codeRequired={setting !== undefined && !setting.isAutoCode}
          headTaken={drafts.some((draft) => draft.values.isHead && draft.key !== editingDraft?.key)}
          usedLoginEmails={drafts.filter((draft) => draft.values.hasPortalAccess && draft.key !== editingDraft?.key).map((draft) => draft.values.loginEmail.toLowerCase())}
          options={options.data}
          pageTitle={PAGE_TITLE}
          onSave={saveDraft}
          onClose={closeDialog}
        />
      </Show>
      <ChangeFamilyHeadDialog familyId={headDialogOpen ? id : undefined} familyName={existing.data?.family.name ?? ''} pageTitle={PAGE_TITLE} onClose={() => { setHeadDialogOpen(false) }} />
    </Stack>
  )
  //#endregion
}
