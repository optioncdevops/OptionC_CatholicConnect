import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useContactForm } from '../hooks/useContacts'
import { CONTACT_LIST_PATH, toContactFormState } from '../utils/contactUtils'
import { ContactForm } from './partials/ContactForm'
import { useRouteIdentity } from '@modules/event-context'

/** The title of the page and of every toast: Add Contact for a new contact, Edit Contact for one that can be changed, else View Contact. */
const pageTitleOf = (isNew: boolean, canChange: boolean): string => (isNew ? 'Add Contact' : canChange ? 'Edit Contact' : 'View Contact')

/**
 * Add (`/add-contact`) and edit (`/edit-contact`) a contact of the parish; the contact id travels in the router state (rule F-22), an add has none. A
 * Read Only role cannot add (the page returns to the list) and sees an existing contact without Save (the list opens it as View).
 */
export default function ContactFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/contact-directory')
  const formState = toContactFormState(useRouteIdentity())
  const form = useContactForm(formState.id ?? 0)
  //#endregion

  //#region Render
  const PAGE_TITLE = pageTitleOf(formState.id === undefined, access.canWrite)
  if (formState.id === undefined && !access.canWrite) return <Navigate to={CONTACT_LIST_PATH} replace />
  if (form.isLoading) return <PageSpinner />
  if (form.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
  if (!form.data) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <ContactForm key={form.data.contact?.id ?? 0} contact={form.data.contact} categories={form.data.categories} canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
