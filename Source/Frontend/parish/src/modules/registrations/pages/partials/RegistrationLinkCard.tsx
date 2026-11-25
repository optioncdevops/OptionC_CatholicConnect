import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, SecondaryCard, Skeleton } from '@app/components/ui'
import { useRegistrationLink } from '../../hooks/useRegistrations'
import { registrationLinkUrl } from '../../utils/registrationUtils'

export interface RegistrationLinkCardProps {
  pageTitle: string
}

/**
 * The public registration link of the parish (legacy General Settings link with the encrypted parish id; now the parish's random key, P36): the address to share
 * with the families, and whether the registration switch of General Settings is on.
 */
export function RegistrationLinkCard({ pageTitle }: RegistrationLinkCardProps) {
  const link = useRegistrationLink()
  return (
    <SecondaryCard title="Registration Link" description="Share this address with the families who want to register with the parish." actions={link.data ? <Badge tone={link.data.isOpen ? 'success' : 'neutral'}>{link.data.isOpen ? 'Open' : 'Closed'}</Badge> : undefined}>
      <Stack gap={3}>
        <Show when={link.isLoading}>
          <Skeleton />
        </Show>
        <Show when={link.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(link.error)}</Alert>
        </Show>
        <Show when={link.data}>
          <InputField id="txtRegistrationLink" label="Registration Link" value={link.data ? registrationLinkUrl(window.location.origin, link.data.registrationKey) : ''} readOnly onChange={() => undefined} helperText="Select the address and copy it. Registration is accepted only while the registration switch of General Settings is on." />
        </Show>
      </Stack>
    </SecondaryCard>
  )
}
