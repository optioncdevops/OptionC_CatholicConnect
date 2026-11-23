import { Fact, Grid, Stack } from '@app/components/layout'
import { PrimaryCard, SecondaryCard } from '@app/components/ui'
import type { PublicEventContact } from '../../types/PublicEvent.types'
import { contactNameText, contactRoleText } from '../../utils/publicEventUtils'

export interface EventContactsCardProps {
  /** The people in charge of the event, in the order the API sent them. */
  contacts: readonly PublicEventContact[]
}

/** Who To Contact: the people in charge of the event, one full-width row each with the name, role, phone and e-mail side by side, so a participant knows who to ask. */
export function EventContactsCard({ contacts }: EventContactsCardProps) {
  //#region Render
  return (
    <PrimaryCard title="Who To Contact" description="Ask these people if you have a question about this event.">
      <Stack gap={3}>
        {contacts.map((contact, index) => (
          <SecondaryCard key={`${contact.email}-${String(index)}`} id={`cardEventContact${String(index)}`}>
            <Grid cols={4}>
              <Fact id={`txtEventContact${String(index)}Name`} label="Name" value={contactNameText(contact)} />
              <Fact id={`txtEventContact${String(index)}Role`} label="Role" value={contactRoleText(contact) || '-'} />
              <Fact id={`txtEventContact${String(index)}Phone`} label="Phone Number" value={contact.phone} />
              <Fact id={`txtEventContact${String(index)}Email`} label="Email" value={contact.email} />
            </Grid>
          </SecondaryCard>
        ))}
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
