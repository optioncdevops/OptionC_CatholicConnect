import { useCallback, useMemo, useState } from 'react'
import { Search, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import {
  useCreateFamilyFormation, useFamilyFormationCandidates, useFamilyFormationOptions, useFamilyFormationParishes, useFindFamilyFormationPartner,
} from '../../hooks/useFamilyFormations'
import type { FamilyFormationFormValues, FamilyFormationOptions, FamilyFormationPartner } from '../../types/FamilyFormation.types'
import { FAMILY_FORMATION_PARTNER_PLACES, emptyFamilyFormation, familyFormationPartnerLabel, familyFormationPersonLabel, toFamilyFormationInput } from '../../utils/familyFormationUtils'
import { FAMILY_FORMATION_LIMITS, familyFormationLookupErrors, familyFormationSchema } from '../../validators/FamilyFormation.validator'

interface NewFamilyFormationFormProps {
  options: FamilyFormationOptions
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the first member (of this parish), the second member (of this parish, or of another parish found by its Member Reference and
 * date of birth), their relationships, the head and the parish of the new family, and the new family's name, phone, e-mail, address, proposed date and
 * remarks. A refused save stays in the form with the API's message.
 */
function NewFamilyFormationForm({ options, pageTitle, onClose }: NewFamilyFormationFormProps) {
  //#region Hooks
  const create = useCreateFamilyFormation()
  const find = useFindFamilyFormationPartner()
  const myParishId = useSession((state) => state.user?.parishId) ?? 0
  const myParishName = useSession((state) => state.user?.parishName) ?? 'This Parish'
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [firstSearch, setFirstSearch] = useState('')
  const [secondSearch, setSecondSearch] = useState('')
  const [parishSearch, setParishSearch] = useState('')
  const [partner, setPartner] = useState<{ found: FamilyFormationPartner; key: string }>()
  const firstQuery = useDebounce(firstSearch, appConfig.searchDebounceMs)
  const secondQuery = useDebounce(secondSearch, appConfig.searchDebounceMs)
  const parishQuery = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const firstCandidates = useFamilyFormationCandidates({ pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(firstQuery) })
  const secondCandidates = useFamilyFormationCandidates({ pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(secondQuery) })
  const known = useMemo(() => [...(firstCandidates.data?.items ?? []), ...(secondCandidates.data?.items ?? [])], [firstCandidates.data, secondCandidates.data])
  const familyOf = useCallback((memberId: string) => known.find((member) => idToText(member.id) === memberId)?.familyId, [known])
  const relationshipOptions = useMemo(() => options.relationships.map((item) => ({ value: idToText(item.id), label: item.isHeadEligible ? `${item.name} (Can Head A Family)` : item.name })), [options.relationships])
  const isHeadEligible = useCallback((relationshipId: string) => options.relationships.some((item) => idToText(item.id) === relationshipId && item.isHeadEligible), [options.relationships])
  const stateRequired = useCallback((countryId: string) => options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [options.countries])
  const countryOptions = useMemo(() => options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [options.countries])
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, getValues, setError, formState: { isSubmitting } } = useForm<FamilyFormationFormValues>({
    resolver: (values, context, resolverOptions) => zodResolver(familyFormationSchema({
      familyOf,
      partnerFound: partner !== undefined && partner.key === `${values.partnerParishId}|${values.partnerCode.trim()}|${values.partnerDateOfBirth}`,
      isHeadEligible,
      stateRequired,
    }))(values, context, resolverOptions),
    defaultValues: emptyFamilyFormation(options),
  })
  const [firstMemberId, secondMemberId, partnerPlace, partnerParishId, partnerCode, partnerDateOfBirth, countryId, stateId] =
    useWatch({ control, name: ['firstMemberId', 'secondMemberId', 'partnerPlace', 'partnerParishId', 'partnerCode', 'partnerDateOfBirth', 'countryId', 'stateId'] })
  const other = partnerPlace === 'other'
  const parishes = useFamilyFormationParishes({ pageNumber: 1, pageSize: FAMILY_FORMATION_LIMITS.pickerPageSize, search: emptyToUndefined(parishQuery) }, other)
  const lookupKey = `${partnerParishId}|${partnerCode.trim()}|${partnerDateOfBirth}`
  const found = partner !== undefined && partner.key === lookupKey ? partner.found : undefined

  const firstOptions = useMemo(() => (firstCandidates.data?.items ?? []).map((member) => ({ value: idToText(member.id), label: familyFormationPersonLabel(member) })), [firstCandidates.data])
  const secondOptions = useMemo(() => (secondCandidates.data?.items ?? []).map((member) => ({ value: idToText(member.id), label: familyFormationPersonLabel(member) })), [secondCandidates.data])
  const parishOptions = useMemo(() => (parishes.data?.items ?? []).map((parish) => ({ value: idToText(parish.id), label: parish.city ? `${parish.name}, ${parish.city} (${parish.dioceseName})` : `${parish.name} (${parish.dioceseName})` })), [parishes.data])
  const firstName = known.find((member) => idToText(member.id) === firstMemberId)?.fullName ?? 'First Member'
  const secondName = other ? found?.fullName ?? 'Second Member' : known.find((member) => idToText(member.id) === secondMemberId)?.fullName ?? 'Second Member'
  const headOptions = [{ value: 'first', label: firstName }, { value: 'second', label: secondName }]
  const destinationOptions = [{ value: 'mine', label: myParishName }, { value: 'partner', label: found?.parishName ?? 'The Second Member\'s Parish' }]
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => options.states.filter((item) => idToText(item.countryId) === countryId), [options.states, countryId])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed).
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId), stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const findPartner = () => {
    const values = getValues()
    const parishId = toPositiveInt(values.partnerParishId)
    const missing = familyFormationLookupErrors(values)
    if (parishId === undefined || missing.length > 0) {
      missing.forEach((item) => { setError(item.field, { type: 'required', message: item.message }) })
      return
    }
    const key = `${values.partnerParishId}|${values.partnerCode.trim()}|${values.partnerDateOfBirth}`
    find.mutate({ parishId, memberCode: values.partnerCode.trim(), dateOfBirth: values.partnerDateOfBirth }, {
      onSuccess: (result) => { if (result.data) setPartner({ found: result.data, key }) },
      onError: (e) => { setPartner(undefined); notify.failure(pageTitle, e) },
    })
  }

  const onValid = async (values: FamilyFormationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await create.mutateAsync(toFamilyFormationInput(values, myParishId, found)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyFormationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formNewFamilyFormation" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionFormationMembers" title="Members">
        <FormGrid>
          <FormSelect control={control} id="ddlFormationFirstMember" name="firstMemberId" label="First Member" required clearable={false} placeholder="Select first member"
            options={firstOptions} loading={firstCandidates.isFetching} onSearch={setFirstSearch} hint="An active member of this parish aged 18 or above." />
          <FormRadioGroup control={control} id="rdoFormationPartnerPlace" name="partnerPlace" legend="Second Member Belongs To" inline options={[...FAMILY_FORMATION_PARTNER_PLACES]} />
        </FormGrid>
        <Show when={!other}>
          <FormGrid>
            <FormSelect control={control} id="ddlFormationSecondMember" name="secondMemberId" label="Second Member" required clearable={false} placeholder="Select second member"
              options={secondOptions} loading={secondCandidates.isFetching} onSearch={setSecondSearch} hint="A member of another family of this parish (F15)." />
          </FormGrid>
        </Show>
        <Show when={other}>
          <FormGrid>
            <FormSelect control={control} id="ddlFormationPartnerParish" name="partnerParishId" label="Parish Of The Second Member" required clearable={false} placeholder="Select parish"
              options={parishOptions} loading={parishes.isFetching} onSearch={setParishSearch} />
            <FormTextField control={control} id="txtFormationPartnerCode" name="partnerCode" label="Member Reference" required placeholder="Enter member reference" maxLength={FAMILY_FORMATION_LIMITS.memberCode} />
            <FormTextField control={control} id="dtpFormationPartnerDateOfBirth" name="partnerDateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" />
          </FormGrid>
          <Stack gap={3}>
            <FormActions variant="inline">
              <Button id="btnFindFormationPartner" variant="outline" startIcon={<Icon as={Search} />} onClick={findPartner} loading={find.isPending}>Find Member</Button>
            </FormActions>
            <Show when={found}>
              <Alert tone="success" title="Member Found">{found ? familyFormationPartnerLabel(found) : ''}</Alert>
            </Show>
          </Stack>
        </Show>
      </FormSection>

      <FormSection id="sectionFormationRoles" title="The New Family">
        <FormGrid>
          <FormSelect control={control} id="ddlFormationFirstRelationship" name="firstRelationshipTypeId" label={`Relationship Of ${firstName}`} required clearable={false} placeholder="Select relationship" options={relationshipOptions} />
          <FormSelect control={control} id="ddlFormationSecondRelationship" name="secondRelationshipTypeId" label={`Relationship Of ${secondName}`} required clearable={false} placeholder="Select relationship" options={relationshipOptions} />
          <FormRadioGroup control={control} id="rdoFormationHead" name="head" legend="Head Of Family" inline options={headOptions} />
          <Show when={other}>
            <FormRadioGroup control={control} id="rdoFormationDestination" name="destination" legend="Parish Of The New Family" inline options={destinationOptions} />
          </Show>
          <FormTextField control={control} id="txtFormationFamilyName" name="familyName" label="Family Name" required placeholder="Enter family name" maxLength={FAMILY_FORMATION_LIMITS.name} />
          <FormTextField control={control} id="txtFormationHomePhone" name="homePhone" label="Home Phone" type="tel" required inputFormat="phone" placeholder="Enter home phone" />
          <FormTextField control={control} id="txtFormationEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={FAMILY_FORMATION_LIMITS.email} autoComplete="off" />
          <FormTextField control={control} id="dtpFormationProposedOn" name="proposedOn" label="Proposed Effective Date" type="date" placeholder="Select proposed effective date" hint="For information only; the family is formed when the parish of the new family approves." />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionFormationAddress" title="Address Of The New Family">
        <FormGrid>
          <FormAddressLines control={control} id="txtaFormationAddress" name1="addressLine1" name2="addressLine2" label="Street Address" required maxLength={FAMILY_FORMATION_LIMITS.address} />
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
 * "New Family Formation": parish staff ask to form a new family from two adult members of different families (no member consent, F23). The new family
 * belongs to the parish of one of them (F24); the other parish approves first when needed, then the parish of the new family approves and it is created.
 */
export function NewFamilyFormationDialog({ open, pageTitle, onClose }: NewFamilyFormationDialogProps) {
  //#region Hooks
  const options = useFamilyFormationOptions(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNewFamilyFormation" open={open} onClose={onClose} title="New Family Formation" description="Two adult members of different families form a new family; their own records are kept." size="2xl">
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
