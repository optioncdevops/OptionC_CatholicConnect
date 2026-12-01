import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { ContactFormState } from '../types/Contact.types'
import { ContactsTable } from './partials/ContactsTable'

const PAGE_TITLE = 'Contact Directory'

/**
 * Contact Directory: the contacts of the signed-in user's organisation (an organisation list, not tied to an event), paged, searched and sorted (favourites first) on the
 * server. Add Contact, Edit, Delete and the favourite toggle show only with Write; a Read Only role opens a contact as View.
 */
export default function ContactListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/contact-directory')
  //#endregion

  //#region Handlers
  const addContact = () => {
    const formState: ContactFormState = {}
    void navigate('/add-contact', { state: formState })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddContact" startIcon={<Icon as={Plus} />} onClick={addContact}>Add Contact</Button>
          </Show>
        }
      />
      <ContactsTable canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
