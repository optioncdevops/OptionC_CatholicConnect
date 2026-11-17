import { useCallback, useMemo, useRef, useState } from 'react'
import { Pencil, Plus, Send, Trash2 } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRegisterFamily } from '../../hooks/usePublicRegistration'
import type { FamilyRegistrationFormValues, PersonDraft, PersonFormValues, RegistrationForm } from '../../types/PublicRegistration.types'
import { emptyFamilyRegistration, toFamilyRegistrationInput } from '../../utils/publicRegistrationUtils'
import { REGISTRATION_FIELD_LIMITS, familyPeopleError, familyRegistrationSchema } from '../../validators/PublicRegistration.validator'
import type { PersonFieldOptions } from './PersonFields'
import { PersonDialog } from './PersonDialog'

export interface FamilyRegistrationFormProps {
  registrationKey: string
  form: RegistrationForm
  options: PersonFieldOptions
  pageTitle: string
  /** Called after the parish has the registration. */
  onSent: () => void
}

/**
 * The family registration (legacy "Family Registration" stepper): the family name, contacts and addresses, and its members added in the Add Member dialog (at
 * least one, at most one head). Everything is sent once; nothing is kept on the server until it is sent.
 */
export function FamilyRegistrationForm({ registrationKey, form, options, pageTitle, onSent }: FamilyRegistrationFormProps) {
  //#region Hooks
  const send = useRegisterFamily()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [drafts, setDrafts] = useState<PersonDraft[]>([])
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<PersonDraft | null>(null)
  const draftKey = useRef(1)
  //#endregion

  //#region Form
  const stateRequired = useCallback((countryId: string) => form.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [form.countries])
  const schema = useMemo(() => familyRegistrationSchema(stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<FamilyRegistrationFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFamilyRegistration(form.parish),
  })
  const [countryId, stateId, mailingCountryId, mailingStateId, isMailingSameAsPhysical] = useWatch({ control, name: ['countryId', 'stateId', 'mailingCountryId', 'mailingStateId', 'isMailingSameAsPhysical'] })
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => form.states.filter((item) => idToText(item.countryId) === countryId), [form.states, countryId])
  const mailingHasStates = stateRequired(mailingCountryId)
  const mailingCountryStates = useMemo(() => form.states.filter((item) => idToText(item.countryId) === mailingCountryId), [form.states, mailingCountryId])
  const countryOptions = useMemo(() => form.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [form.countries])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it (the country changed).
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId), stateId !== '', clearState)
  useClearStaleValue(!mailingHasStates || !mailingCountryStates.some((item) => idToText(item.stateId) === mailingStateId), mailingStateId !== '', clearMailingState)
  //#endregion

  //#region Handlers
  const savePerson = (values: PersonFormValues) => {
    if (editing) setDrafts((current) => current.map((draft) => (draft.key === editing.key ? { ...draft, values } : draft)))
    else setDrafts((current) => [...current, { key: draftKey.current++, values }])
  }

  const closeDialog = () => { setDialogOpen(false); setEditing(null) }

  const onValid = async (values: FamilyRegistrationFormValues) => {
    setFormError(undefined)
    const peopleError = familyPeopleError(drafts.length)
    if (peopleError) {
      setFormError(peopleError)
      notify.error(pageTitle, peopleError)
      return
    }
    try {
      notify.result(pageTitle, await send.mutateAsync(toFamilyRegistrationInput(registrationKey, values, drafts.map((draft) => draft.values))))
      onSent()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyRegistrationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Columns
  const relationshipName = useCallback((id: string) => options.relationships.find((item) => item.value === id)?.label ?? '-', [options.relationships])
  const columns = useMemo<ColumnDef<PersonDraft>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => `${row.values.firstName} ${row.values.lastName}`.trim() },
    { id: 'relationship', header: 'Relationship', accessorFn: (row) => relationshipName(row.values.relationshipTypeId) },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.values.dateOfBirth) },
    { id: 'head', header: 'Head', enableSorting: false, cell: ({ row }) => (row.original.values.isHead ? <Badge tone="gold">Head</Badge> : '-') },
    actionsColumn<PersonDraft>((row) => [
      { key: 'edit', id: 'menuItemEditRegistrationPerson', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
      { key: 'remove', id: 'menuItemRemoveRegistrationPerson', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setDrafts((current) => current.filter((draft) => draft.key !== row.key)) } },
    ]),
  ], [relationshipName])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Form id="formFamilyRegistration" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtFamilyRequiredNote" placement="inline" />
        <FormSection id="sectionFamily" title="Family">
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtFamilyName" name="name" label="Family Name" required autoFocus placeholder="Enter family name" maxLength={REGISTRATION_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtHomePhone" name="homePhone" label="Home Phone" type="tel" required placeholder="Enter home phone" maxLength={REGISTRATION_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtFamilyEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={REGISTRATION_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionPhysicalAddress" title="Physical Address">
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={REGISTRATION_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={REGISTRATION_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={REGISTRATION_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={REGISTRATION_FIELD_LIMITS.zip} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionMailingAddress" title="Mailing Address">
          <Stack gap={4}>
            <FormCheckbox control={control} id="chkMailingSameAsPhysical" name="isMailingSameAsPhysical" label="Mailing Address Is The Same As The Physical Address" />
            <Show when={!isMailingSameAsPhysical}>
              <FormGrid cols={1}>
                <FormTextField control={control} id="txtMailingAddressLine1" name="mailingAddressLine1" label="Mailing Address Line 1" required placeholder="Enter mailing address line 1" maxLength={REGISTRATION_FIELD_LIMITS.address} />
                <FormTextField control={control} id="txtMailingAddressLine2" name="mailingAddressLine2" label="Mailing Address Line 2" placeholder="Enter mailing address line 2" maxLength={REGISTRATION_FIELD_LIMITS.address} />
                <FormTextField control={control} id="txtMailingCity" name="mailingCity" label="Mailing City" required placeholder="Enter mailing city" maxLength={REGISTRATION_FIELD_LIMITS.city} />
                <FormSelect control={control} id="ddlMailingCountry" name="mailingCountryId" label="Mailing Country" required clearable={false} placeholder="Select mailing country" options={countryOptions} />
                <Show when={mailingHasStates}>
                  <FormSelect control={control} id="ddlMailingState" name="mailingStateId" label="Mailing State" required clearable={false} placeholder="Select mailing state" options={mailingCountryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
                </Show>
                <FormTextField control={control} id="txtMailingZipCode" name="mailingZipCode" label="Mailing Zip Code" required placeholder="Enter mailing zip code" maxLength={REGISTRATION_FIELD_LIMITS.zip} />
              </FormGrid>
            </Show>
          </Stack>
        </FormSection>
        <FormSection id="sectionMembers" title="Members">
          <SecondaryCard
            title="Members"
            actions={<Button size="sm" id="btnAddRegistrationPerson" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setDialogOpen(true) }}>Add Member</Button>}
          >
            <DataTable level="tertiary"
              id="tblRegistrationPeople"
              columns={columns}
              data={drafts}
              getRowId={(row) => String(row.key)}
              searchable={false}
              columnMenu={false}
              emptyTitle="No Members Added"
              emptyDescription="Add every member of the family, with the head of the family."
            />
          </SecondaryCard>
        </FormSection>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Send} />} id="btnSendFamilyRegistration" type="submit" variant="primary" loading={isSubmitting}>Send Registration</Button>
        </FormActions>
      </Form>
      <Show when={dialogOpen}>
        <PersonDialog
          open={dialogOpen}
          initial={editing?.values}
          headTaken={drafts.some((draft) => draft.values.isHead && draft.key !== editing?.key)}
          options={options}
          pageTitle={pageTitle}
          onSave={savePerson}
          onClose={closeDialog}
        />
      </Show>
    </Stack>
  )
  //#endregion
}
