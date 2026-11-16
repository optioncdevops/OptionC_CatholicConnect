import { useState } from 'react'
import { Plus } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { ContactFormState } from '../types/Contact.types'
import { ContactsTable } from './partials/ContactsTable'
import { ParishUsersTable } from './partials/ParishUsersTable'

const PAGE_TITLE = 'Contact Directory'

/** The two tabs of the page. */
type ContactTab = 'contacts' | 'users'

const TABS: TabItem<ContactTab>[] = [
  { key: 'contacts', id: 'tabContacts', label: 'Contacts' },
  { key: 'users', id: 'tabParishUsers', label: 'Parish Users' },
]

/**
 * Contact Directory: the contacts of the signed-in user's parish (an organisation list, not tied to an event) on the Contacts tab and the active users of
 * the parish, read only, on the Parish Users tab. Both are paged, searched and sorted (favourites first) on the server. Add Contact, Edit, Delete and the
 * favourite toggle show only with Write; a Read Only role opens a contact as View.
 */
export default function ContactListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/contact-directory')
  //#endregion

  //#region States
  const [tab, setTab] = useState<ContactTab>('contacts')
  //#endregion

  //#region Handlers
  const addContact = () => {
    const formState: ContactFormState = {}
    void navigate('/add-contact', { state: formState })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite && tab === 'contacts'}>
            <Button id="btnAddContact" startIcon={<Icon as={Plus} />} onClick={addContact}>Add Contact</Button>
          </Show>
        }
      />
      <Tabs id="tabsContactDirectory" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'contacts'}>
        <ContactsTable canChange={access.canWrite} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={tab === 'users'}>
        <ParishUsersTable canChange={access.canWrite} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
