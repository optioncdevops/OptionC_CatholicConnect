import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateDirectoryContact, useDirectoryContact, useDirectoryContactOptions, useUpdateDirectoryContact } from '../hooks/useCommunityDirectory'
import type { DirectoryContactFormValues } from '../types/CommunityDirectory.types'
import {
  COMMUNITY_DIRECTORY_PAGE_TITLE,
  COMMUNITY_DIRECTORY_PATH,
  DIRECTORY_CONTACTS_PAGE_TITLE,
  DIRECTORY_CONTACTS_PATH,
  DIRECTORY_CONTACT_FORM_TITLE,
  EDIT_DIRECTORY_CONTACT_PATH,
  contactIdFromState,
  contactPersonOptions,
  emptyDirectoryContact,
  toDirectoryContactFormValues,
  toDirectoryContactInput,
  toDirectoryContactUpdateInput,
} from '../utils/communityDirectoryUtils'
import { DIRECTORY_CONTACT_FIELD_LIMITS, directoryContactSchema } from '../validators/DirectoryContact.validator'

/**
 * Add (`/add-directory-contact`) and edit (`/edit-directory-contact`, the id in `location.state`) a "Who to contact for..." topic of the parish (script 868):
 * the topic, the contact, the phone and e-mail, the priest or staff member a Message icon writes to (optional) and the display order. Only a Read/Write role
 * on the Community Directory reaches it; any other role is sent back to the list. Cancel and a saved form return to the list.
 */
export default function DirectoryContactFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(COMMUNITY_DIRECTORY_PATH)
  const isEdit = location.pathname === EDIT_DIRECTORY_CONTACT_PATH
  const id = isEdit ? contactIdFromState(location.state) : undefined
  const existing = useDirectoryContact(id)
  const people = useDirectoryContactOptions()
  const create = useCreateDirectoryContact()
  const update = useUpdateDirectoryContact()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toDirectoryContactFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DirectoryContactFormValues>({
    resolver: zodResolver(directoryContactSchema),
    defaultValues: emptyDirectoryContact(),
    values,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(DIRECTORY_CONTACTS_PATH) }
  const personOptions = contactPersonOptions(people.data ?? [])
  //#endregion

  //#region Handlers
  const handleValid = async (v: DirectoryContactFormValues) => {
    setFormError(undefined)
    try {
      notify.result(DIRECTORY_CONTACTS_PAGE_TITLE, id === undefined ? await create.mutateAsync(toDirectoryContactInput(v)) : await update.mutateAsync(toDirectoryContactUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DirectoryContactFormValues>) => {
    notify.error(DIRECTORY_CONTACT_FORM_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (!access.canWrite || (isEdit && id === undefined)) return <Navigate to={DIRECTORY_CONTACTS_PATH} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={DIRECTORY_CONTACT_FORM_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={DIRECTORY_CONTACT_FORM_TITLE} breadcrumbs={[{ label: COMMUNITY_DIRECTORY_PAGE_TITLE, to: COMMUNITY_DIRECTORY_PATH }, { label: DIRECTORY_CONTACTS_PAGE_TITLE, to: DIRECTORY_CONTACTS_PATH }, { label: DIRECTORY_CONTACT_FORM_TITLE }]} />
      <Show when={people.error}>
        <Alert tone="danger" title={DIRECTORY_CONTACT_FORM_TITLE}>{errorMessage(people.error)}</Alert>
      </Show>
      <Form id="formDirectoryContact" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={DIRECTORY_CONTACT_FORM_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionContactTopic" title="Topic And Contact">
          <FormGrid>
            <FormTextField control={control} id="txtContactTopic" name="topic" label="Topic" required autoFocus placeholder="Enter topic" hint="For example: Baptism, weddings, funerals." maxLength={DIRECTORY_CONTACT_FIELD_LIMITS.topic} />
            <FormTextField control={control} id="txtContactName" name="contactName" label="Contact Name" required placeholder="Enter contact name" maxLength={DIRECTORY_CONTACT_FIELD_LIMITS.contactName} />
            <FormTextField control={control} id="txtContactPhone" name="phone" label="Phone" placeholder="Enter phone or extension" maxLength={DIRECTORY_CONTACT_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtContactEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={DIRECTORY_CONTACT_FIELD_LIMITS.email} />
            <FormSelect control={control} id="ddlContactMessageTo" name="messageUserId" label="Message To" placeholder="Select message to" options={personOptions} hint="A priest or staff member of the parish who can sign in; the topic then shows a Message icon." />
            <FormTextField control={control} id="txtContactSortOrder" name="sortOrder" label="Display Order" required inputMode="numeric" placeholder="Enter display order" maxLength={DIRECTORY_CONTACT_FIELD_LIMITS.sortOrderDigits} hint="Lower numbers are shown first." />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveDirectoryContact" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelDirectoryContact" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
