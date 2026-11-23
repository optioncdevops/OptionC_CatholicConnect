import { useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useContactEventPicks, useCreateContact, useUpdateContact } from '../../hooks/useContacts'
import type { ContactDetail, ContactFormValues, ContactLookup } from '../../types/Contact.types'
import { CONTACT_LIST_PATH, emptyContact, toCategoryOptions, toContactEventOptions, toContactEventPickQuery, toFormValues, toInput, withCurrentEventOption } from '../../utils/contactUtils'
import { CONTACT_FIELD_LIMITS, contactSchema } from '../../validators/Contact.validator'

export interface ContactFormProps {
  /** The contact to edit; `null` for an add. */
  contact: ContactDetail | null
  /** The categories of the parish for the Category select. */
  categories: ContactLookup[]
  /** False for a Read Only role: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The contact form, one for an add and an edit: the event the contact is in charge of (required, shown to the participants on that event's public page), first and last name, category, company, job title, e-mail, phone and notes. A saved contact returns to the
 * list. The API checks every rule again (a category of the parish, an e-mail already used by another contact of the parish).
 */
export function ContactForm({ contact, categories, canChange, pageTitle }: ContactFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateContact()
  const update = useUpdateContact()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [eventText, setEventText] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ContactFormValues>({
    resolver: zodResolver(contactSchema),
    defaultValues: contact ? toFormValues(contact) : emptyContact(),
  })
  //#endregion

  //#region Functions
  const categoryOptions = useMemo(() => toCategoryOptions(categories), [categories])
  const eventSearch = useDebounce(eventText, appConfig.searchDebounceMs)
  const eventPicks = useContactEventPicks(toContactEventPickQuery(eventSearch))
  const eventOptions = withCurrentEventOption(toContactEventOptions(eventPicks.data), contact?.eventId ?? null, contact?.eventName ?? '')
  const goToList = () => { void navigate(CONTACT_LIST_PATH) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: ContactFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, contact ? await update.mutateAsync({ id: contact.id, input: toInput(values) }) : await create.mutateAsync(toInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ContactFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formContact" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtContactRequiredNote" />
      <FormSection id="sectionContact" title="Contact">
        <FormGrid cols={4}>
          <FormSelect control={control} id="ddlContactEvent" name="eventId" label="Event" required placeholder="Select event" options={eventOptions} loading={eventPicks.isFetching} onSearch={setEventText} disabled={!canChange} />
          <FormTextField control={control} id="txtContactFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={CONTACT_FIELD_LIMITS.name} disabled={!canChange} />
          <FormTextField control={control} id="txtContactLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={CONTACT_FIELD_LIMITS.name} disabled={!canChange} />
          <FormNativeSelect control={control} id="ddlContactCategory" name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions} disabled={!canChange} />
          <FormTextField control={control} id="txtContactCompany" name="company" label="Company Or Individual Name" required placeholder="Enter company or individual name" maxLength={CONTACT_FIELD_LIMITS.company} disabled={!canChange} />
          <FormTextField control={control} id="txtContactJobTitle" name="jobTitle" label="Job Title" required placeholder="Enter job title" maxLength={CONTACT_FIELD_LIMITS.jobTitle} disabled={!canChange} />
          <FormTextField control={control} id="txtContactEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={CONTACT_FIELD_LIMITS.email} disabled={!canChange} />
          <FormTextField control={control} id="txtContactPhone" name="phone" label="Phone Number" type="tel" required placeholder="Enter phone number, for example (555) 123-4567" hint="10 to 15 digits. Spaces, hyphens, dots, parentheses and a leading plus are allowed." maxLength={CONTACT_FIELD_LIMITS.phone} disabled={!canChange} />
          <FormSpan>
            <FormTextarea control={control} id="txtaContactNotes" name="notes" label="Notes" placeholder="Enter notes" maxLength={CONTACT_FIELD_LIMITS.notes} showCount disabled={!canChange} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveContact" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelContact" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardContact" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
