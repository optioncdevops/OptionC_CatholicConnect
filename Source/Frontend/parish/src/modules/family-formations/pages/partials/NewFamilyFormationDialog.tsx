import { useCallback, useMemo, useState } from 'react'
import { Plus, Send, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { FilterAction, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import {
  useCreateFamilyFormation, useFamilyFormationCandidates, useFamilyFormationOptions, useFamilyFormationParishes, useFamilyFormationPartnerCandidates,
} from '../../hooks/useFamilyFormations'
import type { FamilyFormationFormValues, FamilyFormationMemberFormRow, FamilyFormationOptions } from '../../types/FamilyFormation.types'
import { emptyFamilyFormation, familyFormationPersonLabel, hasFamilyFormationPartner, toFamilyFormationInput } from '../../utils/familyFormationUtils'
import { FAMILY_FORMATION_LIMITS, FAMILY_FORMATION_MESSAGES, familyFormationPickErrors, familyFormationSchema } from '../../validators/FamilyFormation.validator'

/** A grid row: the added member and its place in the field array. */
type MemberGridRow = FamilyFormationMemberFormRow & { key: string; index: number }

interface NewFamilyFormationFormProps {
  options: FamilyFormationOptions
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: an optional other parish, the members (one to 20, any age, of this parish or the other parish, each with the relationship in
 * the new family, added one at a time from a searchable picker), the head (an adult member) and the parish of the new family, and the new family's name,
 * phone, e-mail, address, proposed date and remarks. A refused save stays in the form with the API's message.
 */
function NewFamilyFormationForm({ options, pageTitle, onClose }: NewFamilyFormationFormProps) {
  //#region Hooks
  const create = useCreateFamilyFormation()
  const myParishId = useSession((state) => state.user?.parishId) ?? 0
  const myParishName = useSession((state) => state.user?.parishName) ?? 'This Parish'
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [memberSearch, setMemberSearch] = useState('')
  const [parishSearch, setParishSearch] = useState('')
  const memberQuery = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const parishQuery = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const relationshipOptions = useMemo(() => options.relationships.map((item) => ({ value: idToText(item.id), label: item.isHeadEligible ? `${item.name} (Can Head A Family)` : item.name })), [options.relationships])
  const isHeadEligible = useCallback((relationshipId: string) => options.relationships.some((item) => idToText(item.id) === relationshipId && item.isHeadEligible), [options.relationships])
  const stateRequired = useCallback((countryId: string) => options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [options.countries])
  const countryOptions = useMemo(() => options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [options.countries])
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, getValues, setError, clearErrors, formState: { isSubmitting, errors } } = useForm<FamilyFormationFormValues>({
    resolver: zodResolver(familyFormationSchema({ isHeadEligible, stateRequired })),
    defaultValues: emptyFamilyFormation(options),
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'members', keyName: 'key' })
  const [partnerParishId, pickPlace, countryId, stateId] = useWatch({ control, name: ['partnerParishId', 'pickPlace', 'countryId', 'stateId'] })
  const place = partnerParishId === '' ? 'mine' : pickPlace
  const pickerQuery = { pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(memberQuery) }
  const myCandidates = useFamilyFormationCandidates(pickerQuery, place === 'mine')
  const partnerCandidates = useFamilyFormationPartnerCandidates({ ...pickerQuery, parishId: toPositiveInt(partnerParishId) ?? 0 }, place === 'partner')
  const candidates = place === 'mine' ? myCandidates : partnerCandidates
  const parishes = useFamilyFormationParishes({ pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(parishQuery) })

  const memberOptions = useMemo(() => (candidates.data?.items ?? []).map((member) => ({ value: idToText(member.id), label: familyFormationPersonLabel(member) })), [candidates.data])
  const parishOptions = useMemo(() => (parishes.data?.items ?? []).map((parish) => ({ value: idToText(parish.id), label: parish.city ? `${parish.name}, ${parish.city} (${parish.dioceseName})` : `${parish.name} (${parish.dioceseName})` })), [parishes.data])
  const partnerParishName = parishes.data?.items.find((parish) => idToText(parish.id) === partnerParishId)?.name
    ?? fields.find((row) => row.place === 'partner' && row.parishId === partnerParishId)?.parishName ?? 'Other Parish'
  const placeOptions = [{ value: 'mine', label: myParishName }, { value: 'partner', label: partnerParishName }]
  const withPartner = hasFamilyFormationPartner({ members: fields })
  const headOptions = useMemo(() => fields.filter((row) => row.isAdult).map((row) => ({ value: row.memberId, label: row.fullName })), [fields])
  const destinationOptions = [{ value: 'mine', label: myParishName }, { value: 'partner', label: fields.find((row) => row.place === 'partner')?.parishName ?? partnerParishName }]
  const membersError = errors.members?.message ?? errors.members?.root?.message
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => options.states.filter((item) => idToText(item.countryId) === countryId), [options.states, countryId])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed).
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId), stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const addMember = () => {
    const values = getValues()
    const problems = familyFormationPickErrors(values, values.members)
    const picked = (candidates.data?.items ?? []).find((member) => idToText(member.id) === values.pickMemberId)
    if (problems.length > 0 || picked === undefined) {
      const shown = problems.length > 0 ? problems : [{ field: 'pickMemberId' as const, message: FAMILY_FORMATION_MESSAGES.memberRequired }]
      shown.forEach((item) => { setError(item.field, { type: 'manual', message: item.message }) })
      return
    }
    append({
      memberId: idToText(picked.id),
      relationshipTypeId: values.pickRelationshipTypeId,
      relationshipName: options.relationships.find((item) => idToText(item.id) === values.pickRelationshipTypeId)?.name ?? '-',
      fullName: picked.fullName,
      label: familyFormationPersonLabel(picked),
      place,
      parishId: place === 'mine' ? '' : partnerParishId,
      parishName: place === 'mine' ? myParishName : partnerParishName,
      isAdult: picked.isAdult,
    })
    clearErrors(['pickMemberId', 'pickRelationshipTypeId', 'members'])
    setValue('pickMemberId', '')
    setValue('pickRelationshipTypeId', '')
    if (values.headMemberId === '' && picked.isAdult) setValue('headMemberId', idToText(picked.id))
  }

  const removeMember = useCallback((row: MemberGridRow) => {
    remove(row.index)
    if (getValues('headMemberId') === row.memberId) setValue('headMemberId', '')
  }, [getValues, remove, setValue])

  const onValid = async (values: FamilyFormationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await create.mutateAsync(toFamilyFormationInput(values, myParishId)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (invalid: FieldErrors<FamilyFormationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Columns
  const rows = useMemo<MemberGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<MemberGridRow>[]>(() => [
    { id: 'label', header: 'Member', accessorKey: 'label', enableSorting: false },
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName', enableSorting: false },
    { id: 'relationshipName', header: 'Relationship In The New Family', accessorKey: 'relationshipName', enableSorting: false },
    actionsColumn<MemberGridRow>((row) => [
      { key: 'remove', id: 'menuItemRemoveFormationMember', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { removeMember(row) } },
    ], (row) => row.fullName),
  ], [removeMember])
  //#endregion

  //#region Render
  return (
    <Form id="formNewFamilyFormation" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionFormationMembers" title="Members">
        <FormGrid cols={4} compact>
          <FormSelect control={control} id="ddlFormationPartnerParish" name="partnerParishId" label="Other Parish" placeholder="Select parish" options={parishOptions}
            loading={parishes.isFetching} onSearch={setParishSearch} hint="Only when a member belongs to another parish; a new family can take members from this parish and one other parish." />
          <Show when={partnerParishId !== ''}>
            <FormRadioGroup fieldAligned control={control} id="rdoFormationPickPlace" name="pickPlace" legend="Member Of" inline options={placeOptions} />
          </Show>
          <FormSelect control={control} id="ddlFormationMember" name="pickMemberId" label="Member" placeholder="Select member" options={memberOptions}
            loading={candidates.isFetching} onSearch={setMemberSearch} hint="An active member of any age; only a member aged 18 or above can head the new family." />
          <FormSelect control={control} id="ddlFormationMemberRelationship" name="pickRelationshipTypeId" label="Relationship In The New Family" placeholder="Select relationship" options={relationshipOptions} />
          <Stack justify="end">
            <FilterAction flush>
              <Button id="btnAddFormationMember" variant="outline" startIcon={<Icon as={Plus} />} onClick={addMember} disabled={fields.length >= FAMILY_FORMATION_LIMITS.membersMax}>Add Member</Button>
            </FilterAction>
          </Stack>
        </FormGrid>
        <Show when={rows.length > 0} fallback={<Text size="sm" tone="muted">No members added yet. Add one or more members to the new family.</Text>}>
          <DataTable id="tblFormationMembers" embedded columns={columns} data={rows} getRowId={(row) => row.key} searchable={false} columnMenu={false}
            emptyTitle="No Members Added" emptyDescription="Add one or more members to the new family." />
        </Show>
        <Show when={membersError}>
          <Alert tone="danger" title={pageTitle}>{membersError}</Alert>
        </Show>
      </FormSection>

      <FormSection id="sectionFormationRoles" title="The New Family">
        <FormGrid cols={4} compact>
          <FormSelect control={control} id="ddlFormationHead" name="headMemberId" label="Head Of Family" required clearable={false} placeholder="Select head of family" options={headOptions}
            hint="An added member aged 18 or above whose relationship can head a family." />
          <Show when={withPartner}>
            <FormRadioGroup fieldAligned control={control} id="rdoFormationDestination" name="destination" legend="Parish Of The New Family" inline options={destinationOptions} />
          </Show>
          <FormTextField control={control} id="txtFormationFamilyName" name="familyName" label="Family Name" required placeholder="Enter family name" maxLength={FAMILY_FORMATION_LIMITS.name} />
          <FormTextField control={control} id="txtFormationHomePhone" name="homePhone" label="Home Phone" type="tel" required inputFormat="phone" placeholder="Enter home phone" />
          <FormTextField control={control} id="txtFormationEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={FAMILY_FORMATION_LIMITS.email} autoComplete="off" />
          <FormTextField control={control} id="dtpFormationProposedOn" name="proposedOn" label="Proposed Effective Date" type="date" placeholder="Select proposed effective date" hint="For information only; the family is formed when the parish of the new family approves." />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionFormationAddress" title="Address Of The New Family">
        <FormGrid cols={4} compact>
          <FormTextField control={control} id="txtaFormationAddressLine1" name="addressLine1" label="Street Address Line 1" required placeholder="Enter address line 1" maxLength={FAMILY_FORMATION_LIMITS.address} />
          <FormTextField control={control} id="txtaFormationAddressLine2" name="addressLine2" label="Street Address Line 2" placeholder="Enter address line 2" maxLength={FAMILY_FORMATION_LIMITS.address} />
          <FormTextField control={control} id="txtFormationCity" name="city" label="City" required placeholder="Enter city" maxLength={FAMILY_FORMATION_LIMITS.city} />
          <FormSelect control={control} id="ddlFormationCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
          <Show when={hasStates}>
            <FormSelect control={control} id="ddlFormationState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
          </Show>
          <FormTextField control={control} id="txtFormationZipCode" name="zipCode" label="Zip Code" required inputFormat="zip" placeholder="Enter zip code" />
        </FormGrid>
        <FormTextarea control={control} id="txtaFormationRemarks" name="remarks" label="Reason Or Remarks" placeholder="Enter reason or remarks" rows={3} maxLength={FAMILY_FORMATION_LIMITS.remarks} />
      </FormSection>

      <FormRequiredNote id="txtFormationRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSubmitFamilyFormation" type="submit" variant="primary" loading={isSubmitting}>Request</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyFormation" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface NewFamilyFormationDialogProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * "New Family Formation": parish staff ask to form a new family from one or more members of any age, of this parish and at most one other parish, headed
 * by an adult (no member consent, F23; script 895). The new family belongs to this parish or the other parish (F24); the other parish approves first when
 * needed, then the parish of the new family approves and it is created.
 */
export function NewFamilyFormationDialog({ open, pageTitle, onClose }: NewFamilyFormationDialogProps) {
  //#region Hooks
  const options = useFamilyFormationOptions(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNewFamilyFormation" open={open} onClose={onClose} title="New Family Formation" description="One or more members form a new family; their own records are kept." size="2xl">
      <Show when={options.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
      </Show>
      {open && options.data !== undefined && <NewFamilyFormationForm options={options.data} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
